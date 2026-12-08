package link.nexus.protocol

import java.net.URLDecoder

/** nexus://pair?host=..&port=..&secret=..&fp=..&name=.. */
data class PairingUri(val host: String, val port: Int, val secret: String, val fingerprint: String, val name: String) {
    companion object {
        fun parse(text: String): PairingUri? {
            val t = text.trim()
            if (!t.startsWith("nexus://pair?")) return null
            val q = t.substringAfter('?').split('&').mapNotNull {
                val i = it.indexOf('='); if (i < 0) null else it.substring(0, i) to URLDecoder.decode(it.substring(i + 1), "UTF-8")
            }.toMap()
            val port = q["port"]?.toIntOrNull()?.takeIf { it in 1..65535 } ?: return null
            val fp = q["fp"]?.lowercase()?.takeIf { it.matches(Regex("[0-9a-f]{64}")) } ?: return null
            val secret = q["secret"]?.takeIf { it.isNotEmpty() } ?: return null
            val host = q["host"]?.takeIf { it.isNotEmpty() } ?: return null
            return PairingUri(host, port, secret, fp, q["name"] ?: host)
        }
    }
}
