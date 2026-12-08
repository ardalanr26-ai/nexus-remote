package link.nexus.app.net

import android.util.Log
import kotlinx.coroutines.*
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.serialization.json.buildJsonObject
import kotlinx.serialization.json.put
import link.nexus.app.data.PairedHost
import link.nexus.protocol.*
import okhttp3.*
import java.security.cert.CertificateException
import java.security.cert.X509Certificate
import java.util.concurrent.TimeUnit
import javax.net.ssl.SSLContext
import javax.net.ssl.X509TrustManager

enum class LinkType { WIFI, USB }

sealed interface LinkState {
    data object Disconnected : LinkState
    data class Connecting(val host: String, val detail: String) : LinkState
    data class Connected(val hostName: String, val type: LinkType, val latencyMs: Long?) : LinkState
    data class Failed(val message: String) : LinkState
}

sealed interface Credentials {
    /** First-time pairing. method = "secret" (QR) or "pin". expectedFingerprint is non-null for QR. */
    data class Pair(val method: String, val secretOrPin: String, val expectedFingerprint: String?) : Credentials
    data class Token(val host: PairedHost) : Credentials
}

/** Accepts the server certificate only if its SHA-256 matches the pinned value; records what it saw
 *  so the fingerprint can be bound into the pairing proof (trust-on-first-use + channel binding). */
internal class PinningTrustManager(private val expected: String?) : X509TrustManager {
    @Volatile var observed: String? = null
    override fun checkClientTrusted(chain: Array<X509Certificate>, authType: String) { throw CertificateException("client auth unsupported") }
    override fun checkServerTrusted(chain: Array<X509Certificate>, authType: String) {
        val fp = PairingCrypto.fingerprint(chain[0].encoded)
        observed = fp
        if (expected != null && !fp.equals(expected, ignoreCase = true)) throw CertificateException("Certificate does not match the paired PC. Re-pair if the PC was reinstalled.")
    }
    override fun getAcceptedIssuers(): Array<X509Certificate> = emptyArray()
}

class NexusClient(
    private val deviceId: String,
    private val deviceName: String,
    private val scope: CoroutineScope,
    private val onPaired: (PairedHost) -> Unit,
    private val onTokenUsed: (PairedHost) -> Unit,
) {
    private val _state = MutableStateFlow<LinkState>(LinkState.Disconnected)
    val state: StateFlow<LinkState> = _state

    private var socket: WebSocket? = null
    private var generation = 0
    private var pingJob: Job? = null
    private var reconnectJob: Job? = null

    /** Opens a session. When [autoReconnect] is true and a token session drops, retries with backoff. */
    @Synchronized
    fun connect(host: String, port: Int, credentials: Credentials, autoReconnect: Boolean) {
        teardown()
        val gen = ++generation
        attempt(host, port, credentials, autoReconnect, gen)
    }

    @Synchronized
    fun disconnect() {
        socket?.send(Envelope(MessageTypes.BYE, buildJsonObject { put("reason", "user") }).serialize())
        teardown(); generation++
        _state.value = LinkState.Disconnected
    }

    private fun teardown() {
        pingJob?.cancel(); reconnectJob?.cancel()
        socket?.close(1000, "bye"); socket = null
    }

    private fun attempt(host: String, port: Int, creds: Credentials, autoReconnect: Boolean, gen: Int) {
        _state.value = LinkState.Connecting(host, if (creds is Credentials.Pair) "Pairing…" else "Connecting…")
        val expected = when (creds) { is Credentials.Pair -> creds.expectedFingerprint; is Credentials.Token -> creds.host.fingerprint }
        val tm = PinningTrustManager(expected)
        val ssl = SSLContext.getInstance("TLS").apply { init(null, arrayOf(tm), null) }
        val client = OkHttpClient.Builder()
            .sslSocketFactory(ssl.socketFactory, tm)
            .hostnameVerifier { _, _ -> true } // identity is established by certificate pinning, not hostname
            .connectTimeout(8, TimeUnit.SECONDS)
            .pingInterval(20, TimeUnit.SECONDS)
            .build()
        val type = if (host == "127.0.0.1" || host == "localhost") LinkType.USB else LinkType.WIFI
        val request = Request.Builder().url("https://$host:$port/ws").build()
        var serverName = host
        var established = false
        var activeCreds = creds

        socket = client.newWebSocket(request, object : WebSocketListener() {
            private fun current() = gen == generation

            override fun onMessage(webSocket: WebSocket, text: String) {
                if (!current()) return
                val env = Envelope.parse(text) ?: return
                when (env.type) {
                    MessageTypes.CHALLENGE -> {
                        val serverNonce = env.payload.string("serverNonce") ?: return fail(webSocket, "Bad challenge")
                        serverName = env.payload.string("serverName") ?: host
                        val fp = tm.observed ?: return fail(webSocket, "No certificate observed")
                        val clientNonce = PairingCrypto.randomBase64Url(16)
                        val c = activeCreds
                        val msg = when (c) {
                            is Credentials.Pair -> {
                                val key = if (c.method == "pin") c.secretOrPin.toByteArray() else PairingCrypto.decode(c.secretOrPin)
                                Envelope(MessageTypes.PAIR_REQUEST, buildJsonObject {
                                    put("deviceId", deviceId); put("deviceName", deviceName); put("clientNonce", clientNonce); put("method", c.method)
                                    put("proof", PairingCrypto.proof(key, PairingCrypto.PAIR_LABEL, serverNonce, clientNonce, fp, deviceId))
                                })
                            }
                            is Credentials.Token -> Envelope(MessageTypes.AUTH, buildJsonObject {
                                put("deviceId", c.host.deviceId); put("clientNonce", clientNonce)
                                put("proof", PairingCrypto.proof(PairingCrypto.decode(c.host.token), PairingCrypto.AUTH_LABEL, serverNonce, clientNonce, fp, c.host.deviceId))
                            })
                        }
                        webSocket.send(msg.serialize())
                    }
                    MessageTypes.PAIR_OK -> {
                        val token = env.payload.string("token") ?: return fail(webSocket, "Bad pair_ok")
                        val ph = PairedHost(deviceId, serverName, host, port, tm.observed!!, token, System.currentTimeMillis())
                        onPaired(ph)
                        activeCreds = Credentials.Token(ph) // later reconnects use the token
                        markConnected(webSocket, serverName, type)
                        established = true
                    }
                    MessageTypes.AUTH_OK -> {
                        (activeCreds as? Credentials.Token)?.let { onTokenUsed(it.host.copy(lastConnected = System.currentTimeMillis())) }
                        markConnected(webSocket, serverName, type); established = true
                    }
                    MessageTypes.PONG -> {
                        val t = env.payload.long("t") ?: return
                        val rtt = System.nanoTime() / 1_000_000 - t
                        (_state.value as? LinkState.Connected)?.let { _state.value = it.copy(latencyMs = rtt.coerceAtLeast(0)) }
                    }
                    MessageTypes.ERROR -> { fail(webSocket, env.payload.string("message") ?: "Server error"); established = false }
                    MessageTypes.BYE -> webSocket.close(1000, "bye")
                }
            }

            override fun onClosed(webSocket: WebSocket, code: Int, reason: String) = handleEnd(null)
            override fun onFailure(webSocket: WebSocket, t: Throwable, response: Response?) = handleEnd(t)

            private fun handleEnd(t: Throwable?) {
                if (!current()) return
                pingJob?.cancel()
                val wasEstablished = established
                established = false
                if (_state.value is LinkState.Failed && !wasEstablished) return // keep the specific error already shown
                val retry = autoReconnect && activeCreds is Credentials.Token && (wasEstablished || t != null)
                if (retry) scheduleReconnect(host, port, activeCreds, autoReconnect, gen, t?.message)
                else _state.value = if (t != null) LinkState.Failed(friendly(t)) else LinkState.Disconnected
            }
        })
    }

    private fun markConnected(ws: WebSocket, name: String, type: LinkType) {
        _state.value = LinkState.Connected(name, type, null)
        pingJob?.cancel()
        pingJob = scope.launch {
            while (isActive) {
                ws.send(Envelope(MessageTypes.PING, buildJsonObject { put("t", System.nanoTime() / 1_000_000) }).serialize())
                delay(2000)
            }
        }
    }

    private fun fail(ws: WebSocket, msg: String) { _state.value = LinkState.Failed(msg); ws.close(1000, "failed") }

    private fun scheduleReconnect(host: String, port: Int, creds: Credentials, auto: Boolean, gen: Int, why: String?) {
        reconnectJob?.cancel()
        reconnectJob = scope.launch {
            var delayMs = 1000L
            while (isActive && gen == generation) {
                _state.value = LinkState.Connecting(host, "Connection lost${why?.let { " ($it)" } ?: ""} — retrying in ${delayMs / 1000}s")
                delay(delayMs)
                if (gen != generation) return@launch
                synchronized(this@NexusClient) { if (gen == generation) attempt(host, port, creds, auto, gen) }
                // wait to see whether this attempt establishes a session
                delay(9000)
                if (_state.value is LinkState.Connected) return@launch
                delayMs = (delayMs * 2).coerceAtMost(30_000)
            }
        }
    }

    private fun friendly(t: Throwable): String {
        Log.w("NexusClient", "connection failed", t)
        return when {
            t is javax.net.ssl.SSLHandshakeException || t.cause is CertificateException -> t.cause?.message ?: "Certificate rejected."
            t is java.net.ConnectException || t is java.net.SocketTimeoutException ->
                "Could not reach the PC. Check that NEXUS LINK is running, both devices share a network (or run adb reverse for USB), and Windows Firewall allows TCP 47800."
            else -> t.message ?: t.javaClass.simpleName
        }
    }
}
