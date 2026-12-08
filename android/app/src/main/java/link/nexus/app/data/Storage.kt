package link.nexus.app.data

import android.content.Context
import android.content.SharedPreferences
import androidx.security.crypto.EncryptedSharedPreferences
import androidx.security.crypto.MasterKey
import kotlinx.serialization.Serializable
import kotlinx.serialization.encodeToString
import kotlinx.serialization.json.Json
import link.nexus.protocol.PairingCrypto
import java.util.UUID

@Serializable
data class PairedHost(
    val deviceId: String,       // our id, as registered on that host
    val name: String,
    val host: String,
    val port: Int,
    val fingerprint: String,    // pinned TLS certificate SHA-256
    val token: String,          // HMAC key issued at pairing; stored encrypted
    val lastConnected: Long = 0,
)

/** Secrets (paired hosts + tokens) live in EncryptedSharedPreferences (Android Keystore-backed). */
class SecureStore(context: Context) {
    private val prefs: SharedPreferences = EncryptedSharedPreferences.create(
        context, "nexus_secure",
        MasterKey.Builder(context).setKeyScheme(MasterKey.KeyScheme.AES256_GCM).build(),
        EncryptedSharedPreferences.PrefKeyEncryptionScheme.AES256_SIV,
        EncryptedSharedPreferences.PrefValueEncryptionScheme.AES256_GCM,
    )
    private val json = Json { ignoreUnknownKeys = true }

    val deviceId: String get() = prefs.getString("deviceId", null) ?: UUID.randomUUID().toString().also {
        prefs.edit().putString("deviceId", it).apply()
    }

    fun hosts(): List<PairedHost> = try {
        json.decodeFromString<List<PairedHost>>(prefs.getString("hosts", "[]")!!)
    } catch (e: Exception) { emptyList() }

    fun save(host: PairedHost) {
        val list = hosts().filterNot { it.host == host.host && it.port == host.port } + host
        prefs.edit().putString("hosts", json.encodeToString(list)).apply()
    }

    fun forget(host: PairedHost) {
        prefs.edit().putString("hosts", json.encodeToString(hosts().filterNot { it.deviceId == host.deviceId && it.host == host.host && it.port == host.port })).apply()
    }
}

class Prefs(context: Context) {
    private val p = context.getSharedPreferences("nexus_prefs", Context.MODE_PRIVATE)
    var themeIndex: Int get() = p.getInt("theme", 0); set(v) = p.edit().putInt("theme", v).apply()
    var animations: Boolean get() = p.getBoolean("anim", true); set(v) = p.edit().putBoolean("anim", v).apply()
    var autoReconnect: Boolean get() = p.getBoolean("autoReconnect", true); set(v) = p.edit().putBoolean("autoReconnect", v).apply()
}
