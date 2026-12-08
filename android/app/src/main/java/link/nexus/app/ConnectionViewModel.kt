package link.nexus.app

import android.app.Application
import android.os.Build
import androidx.lifecycle.AndroidViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import link.nexus.app.data.PairedHost
import link.nexus.app.data.Prefs
import link.nexus.app.data.SecureStore
import link.nexus.app.net.*
import link.nexus.protocol.PairingUri
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.cancel

class ConnectionViewModel(app: Application) : AndroidViewModel(app) {
    private val secure = SecureStore(app)
    val prefs = Prefs(app)
    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.Default)

    private val _hosts = MutableStateFlow(secure.hosts())
    val hosts: StateFlow<List<PairedHost>> = _hosts
    private val _themeIndex = MutableStateFlow(prefs.themeIndex)
    val themeIndex: StateFlow<Int> = _themeIndex
    private val _animations = MutableStateFlow(prefs.animations)
    val animations: StateFlow<Boolean> = _animations
    private val _autoReconnect = MutableStateFlow(prefs.autoReconnect)
    val autoReconnect: StateFlow<Boolean> = _autoReconnect
    private val _message = MutableStateFlow<String?>(null)
    val message: StateFlow<String?> = _message

    private val client = NexusClient(
        deviceId = secure.deviceId,
        deviceName = "${Build.MANUFACTURER} ${Build.MODEL}".trim(),
        scope = scope,
        onPaired = { secure.save(it); _hosts.value = secure.hosts() },
        onTokenUsed = { secure.save(it); _hosts.value = secure.hosts() },
    )
    val linkState: StateFlow<LinkState> = client.state

    fun pairWithLink(text: String) {
        val uri = PairingUri.parse(text) ?: run { _message.value = "That is not a valid NEXUS LINK pairing code."; return }
        client.connect(uri.host, uri.port, Credentials.Pair("secret", uri.secret, uri.fingerprint), _autoReconnect.value)
    }

    fun pairWithPin(host: String, port: Int, pin: String) {
        if (pin.length != 6 || !pin.all(Char::isDigit)) { _message.value = "The PIN is 6 digits."; return }
        if (host.isBlank()) { _message.value = "Enter the PC's IP address."; return }
        client.connect(host.trim(), port, Credentials.Pair("pin", pin, null), _autoReconnect.value)
    }

    fun connect(host: PairedHost) = client.connect(host.host, host.port, Credentials.Token(host), _autoReconnect.value)
    fun disconnect() = client.disconnect()
    fun forget(host: PairedHost) { secure.forget(host); _hosts.value = secure.hosts() }
    fun setTheme(i: Int) { prefs.themeIndex = i; _themeIndex.value = i }
    fun setAnimations(on: Boolean) { prefs.animations = on; _animations.value = on }
    fun setAutoReconnect(on: Boolean) { prefs.autoReconnect = on; _autoReconnect.value = on }
    fun showMessage(m: String?) { _message.value = m }

    override fun onCleared() { client.disconnect(); scope.cancel() }
}
