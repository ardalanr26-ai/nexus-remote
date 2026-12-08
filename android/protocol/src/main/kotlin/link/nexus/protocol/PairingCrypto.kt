package link.nexus.protocol

import java.security.MessageDigest
import java.security.SecureRandom
import java.util.Base64
import javax.crypto.Mac
import javax.crypto.spec.SecretKeySpec

object PairingCrypto {
    const val PAIR_LABEL = "nexus-pair-v1"
    const val AUTH_LABEL = "nexus-auth-v1"
    private val rng = SecureRandom()

    fun proof(key: ByteArray, label: String, serverNonce: String, clientNonce: String,
              fingerprint: String, deviceId: String): String {
        val mac = Mac.getInstance("HmacSHA256")
        mac.init(SecretKeySpec(key, "HmacSHA256"))
        val msg = listOf(label, serverNonce, clientNonce, fingerprint, deviceId).joinToString("|")
        return mac.doFinal(msg.toByteArray(Charsets.UTF_8)).joinToString("") { "%02x".format(it) }
    }

    fun randomBase64Url(bytes: Int): String = encode(ByteArray(bytes).also(rng::nextBytes))
    fun encode(data: ByteArray): String = Base64.getUrlEncoder().withoutPadding().encodeToString(data)
    fun decode(s: String): ByteArray = Base64.getUrlDecoder().decode(s)

    /** SHA-256 of the DER certificate, lowercase hex. */
    fun fingerprint(certDer: ByteArray): String =
        MessageDigest.getInstance("SHA-256").digest(certDer).joinToString("") { "%02x".format(it) }
}
