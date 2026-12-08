package link.nexus.protocol

import kotlinx.serialization.json.*
import java.io.File
import kotlin.test.*

class ProtocolTest {
    private val vectors = Json.parseToJsonElement(File("../../protocol/test-vectors.json").readText()).jsonObject
    private fun v(k: String) = vectors[k]!!.jsonPrimitive.content
    private fun e(k: String) = vectors["expected"]!!.jsonObject[k]!!.jsonPrimitive.content

       @Test fun proofsMatchCrossLanguageVectors() {
        val sn = v("serverNonce"); val cn = v("clientNonce"); val fp = v("fingerprint"); val id = v("deviceId")
        assertEquals(e("pairProofSecret"), PairingCrypto.proof(PairingCrypto.decode(v("pairSecretBase64Url")), PairingCrypto.PAIR_LABEL, sn, cn, fp, id))
        assertEquals(e("pairProofPin"), PairingCrypto.proof(v("pin").toByteArray(), PairingCrypto.PAIR_LABEL, sn, cn, fp, id))
        assertEquals(e("authProof"), PairingCrypto.proof(PairingCrypto.decode(v("token")), PairingCrypto.AUTH_LABEL, sn, cn, fp, id))
    }

    @Test fun envelopeRoundtrip() {
        val env = Envelope(MessageTypes.PING, buildJsonObject { put("t", 42) })
        val back = Envelope.parse(env.serialize())
        assertEquals("ping", back?.type)
        assertEquals(42L, back?.payload?.long("t"))
    }

    @Test fun envelopeRejectsGarbage() {
        listOf("not json", "{}", """{"v":2,"type":"ping"}""", "[1]", " ".repeat(Envelope.MAX_FRAME_CHARS + 1))
            .forEach { assertNull(Envelope.parse(it), it.take(20)) }
    }

    @Test fun parsesPairingUri() {
        val fp = "ab".repeat(32)
        val u = PairingUri.parse("nexus://pair?host=192.168.1.5&port=47800&secret=abc&fp=$fp&name=My+PC")
        assertEquals("192.168.1.5", u?.host); assertEquals(47800, u?.port); assertEquals("My PC", u?.name)
    }

    @Test fun rejectsBadPairingUri() {
        assertNull(PairingUri.parse("http://example.com"))
        assertNull(PairingUri.parse("nexus://pair?host=a&port=99999&secret=x&fp=${"ab".repeat(32)}"))
        assertNull(PairingUri.parse("nexus://pair?host=a&port=1&secret=x&fp=short"))
    }
}
