package link.nexus.protocol

import kotlinx.serialization.json.*

object MessageTypes {
    const val CHALLENGE = "challenge"
    const val PAIR_REQUEST = "pair_request"
    const val PAIR_OK = "pair_ok"
    const val AUTH = "auth"
    const val AUTH_OK = "auth_ok"
    const val PING = "ping"
    const val PONG = "pong"
    const val BYE = "bye"
    const val ERROR = "error"
}

/** One JSON envelope per WebSocket text frame. See protocol/PROTOCOL.md. */
data class Envelope(val type: String, val payload: JsonObject = JsonObject(emptyMap())) {
    fun serialize(): String = buildJsonObject {
        put("v", VERSION)
        put("type", type)
        put("payload", payload)
    }.toString()

    companion object {
        const val VERSION = 1
        const val MAX_FRAME_CHARS = 64 * 1024

        fun parse(json: String): Envelope? {
            if (json.length > MAX_FRAME_CHARS) return null
            return try {
                val o = Json.parseToJsonElement(json) as? JsonObject ?: return null
                if (o["v"]?.jsonPrimitive?.intOrNull != VERSION) return null
                val type = o["type"]?.jsonPrimitive?.contentOrNull?.takeIf { it.isNotEmpty() } ?: return null
                Envelope(type, o["payload"] as? JsonObject ?: JsonObject(emptyMap()))
            } catch (e: Exception) { null }
        }
    }
}

fun JsonObject.string(key: String): String? = (this[key] as? JsonPrimitive)?.contentOrNull
fun JsonObject.long(key: String): Long? = (this[key] as? JsonPrimitive)?.longOrNull
