package link.nexus.app.ui

import android.widget.Toast
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.compose.ui.graphics.Color
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.google.mlkit.vision.codescanner.GmsBarcodeScanning
import link.nexus.app.ConnectionViewModel
import link.nexus.app.net.LinkState
import link.nexus.app.net.LinkType

@Composable
fun ScreenScaffold(title: String, content: @Composable ColumnScope.() -> Unit) {
    Column(Modifier.fillMaxSize().verticalScroll(rememberScrollState()).padding(16.dp), verticalArrangement = Arrangement.spacedBy(14.dp)) {
        Label(title.uppercase(), size = 22, mono = true, weight = FontWeight.Bold)
        content()
        Spacer(Modifier.height(24.dp))
    }
}

private fun quality(ms: Long?): String = when {
    ms == null -> "Measuring…"
    ms < 30 -> "Excellent"
    ms < 80 -> "Good"
    ms < 200 -> "Fair"
    else -> "Poor"
}

@Composable
fun ConnectionStatusPanel(state: LinkState, onDisconnect: (() -> Unit)? = null) {
    val p = LocalPalette.current
    NexusPanel(Modifier.fillMaxWidth(), title = "Connection") {
        when (state) {
            is LinkState.Connected -> {
                Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(10.dp)) {
                    StatusDot(p.ok, pulse = true); Label("Connected to ${state.hostName}", weight = FontWeight.SemiBold)
                }
                KeyValue("Connection type", if (state.type == LinkType.USB) "USB (adb reverse)" else "Wi-Fi / LAN")
                KeyValue("Latency", state.latencyMs?.let { "$it ms" } ?: "—")
                KeyValue("Quality", quality(state.latencyMs))
                if (onDisconnect != null) GhostButton("Disconnect", onClick = onDisconnect)
            }
            is LinkState.Connecting -> Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(10.dp)) {
                StatusDot(p.accent, pulse = true); Label("${state.detail} (${state.host})")
            }
            is LinkState.Failed -> Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) {
                StatusDot(p.bad); Label(state.message, color = p.bad, size = 13)
            }
            LinkState.Disconnected -> Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(10.dp)) {
                StatusDot(p.textDim); Label("Not connected", dim = true)
            }
        }
    }
}

@Composable
fun HomeScreen(vm: ConnectionViewModel, onOpen: (Dest) -> Unit) {
    val state by vm.linkState.collectAsStateWithLifecycle()
    ScreenScaffold("NEXUS LINK") {
        ConnectionStatusPanel(state, onDisconnect = vm::disconnect)
        NexusPanel(Modifier.fillMaxWidth(), title = "Modules") {
            Dest.entries.filter { it.phase != null || it == Dest.CONNECT }.forEach { d ->
                Row(Modifier.fillMaxWidth().clickable { onOpen(d) }.padding(vertical = 8.dp),
                    horizontalArrangement = Arrangement.SpaceBetween, verticalAlignment = Alignment.CenterVertically) {
                    Label(d.label, size = 15)
                    Label(d.phase?.let { "In development · $it" } ?: "Available", dim = true, size = 12, mono = true)
                }
            }
        }
        NexusPanel(Modifier.fillMaxWidth(), title = "System monitoring") {
            Label("Live CPU / GPU / RAM sensors will appear here once the Windows sensor service ships (Phase 3). No placeholder numbers are shown.", dim = true, size = 13)
        }
    }
}

@Composable
fun PlaceholderScreen(dest: Dest) {
    ScreenScaffold(dest.label) {
        NexusPanel(Modifier.fillMaxWidth(), title = "In development — ${dest.phase}") {
            Label(dest.description, dim = true)
            Label("This module is not implemented yet and has no active controls.", dim = true, size = 13)
        }
    }
}

@Composable
fun ConnectScreen(vm: ConnectionViewModel) {
    val ctx = LocalContext.current
    val state by vm.linkState.collectAsStateWithLifecycle()
    val hosts by vm.hosts.collectAsStateWithLifecycle()
    val auto by vm.autoReconnect.collectAsStateWithLifecycle()
    val message by vm.message.collectAsStateWithLifecycle()
    var host by remember { mutableStateOf("") }
    var port by remember { mutableStateOf("47800") }
    var pin by remember { mutableStateOf("") }
    var usb by remember { mutableStateOf(false) }
    var link by remember { mutableStateOf("") }

    LaunchedEffect(message) { message?.let { Toast.makeText(ctx, it, Toast.LENGTH_LONG).show(); vm.showMessage(null) } }

    ScreenScaffold("Connection") {
        ConnectionStatusPanel(state, onDisconnect = vm::disconnect)

        NexusPanel(Modifier.fillMaxWidth(), title = "Pair with a PC") {
            Label("On the PC, open NEXUS LINK → Connections. Scan the QR code, or enter the address and PIN.", dim = true, size = 13)
            NexusButton("Scan QR code", Modifier.fillMaxWidth()) {
                GmsBarcodeScanning.getClient(ctx).startScan()
                    .addOnSuccessListener { b -> b.rawValue?.let(vm::pairWithLink) }
                    .addOnCanceledListener { }
                    .addOnFailureListener { vm.showMessage("QR scanner unavailable (${it.message}). Paste the link or use the PIN below.") }
            }
            Field("Pairing link (nexus://…)", link, onChange = { link = it })
            GhostButton("Pair with link", Modifier.fillMaxWidth()) { vm.pairWithLink(link) }
            HorizontalDivider(color = LocalPalette.current.border)
            Row(verticalAlignment = Alignment.CenterVertically) {
                Switch(usb, { usb = it; if (it) host = "127.0.0.1" })
                Spacer(Modifier.width(10.dp)); Label("USB (adb reverse tcp:47800 tcp:47800)", size = 13)
            }
            Field("PC address", host, enabled = !usb, keyboard = KeyboardType.Uri, onChange = { host = it })
            Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) {
                Field("Port", port, Modifier.weight(1f), KeyboardType.Number) { port = it.filter(Char::isDigit).take(5) }
                Field("PIN", pin, Modifier.weight(1f), KeyboardType.NumberPassword) { pin = it.filter(Char::isDigit).take(6) }
            }
            NexusButton("Pair with PIN", Modifier.fillMaxWidth()) {
                vm.pairWithPin(if (usb) "127.0.0.1" else host, port.toIntOrNull() ?: 47800, pin)
            }
        }

        NexusPanel(Modifier.fillMaxWidth(), title = "Paired PCs") {
            if (hosts.isEmpty()) Label("None yet.", dim = true)
            hosts.forEach { h ->
                Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                    Label(h.name, weight = FontWeight.SemiBold)
                    Label("${h.host}:${h.port} · cert ${h.fingerprint.take(12)}…", dim = true, size = 12, mono = true)
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        NexusButton("Connect") { vm.connect(h) }
                        GhostButton("Forget") { vm.forget(h) }
                    }
                }
            }
            Row(verticalAlignment = Alignment.CenterVertically) {
                Switch(auto, vm::setAutoReconnect); Spacer(Modifier.width(10.dp)); Label("Reconnect automatically", size = 13)
            }
        }

        NexusPanel(Modifier.fillMaxWidth(), title = "Help") {
            Label("Wi-Fi: phone and PC must be on the same network. If it cannot connect, allow NEXUS LINK (TCP 47800) in Windows Firewall.", dim = true, size = 13)
            Label("USB: enable Developer options → USB debugging, plug in, accept the prompt, then run  adb reverse tcp:47800 tcp:47800  on the PC.", dim = true, size = 13)
            Label("Bluetooth: not implemented yet.", dim = true, size = 13)
        }
    }
}

@Composable
private fun Field(label: String, value: String, modifier: Modifier = Modifier, keyboard: KeyboardType = KeyboardType.Text,
                  enabled: Boolean = true, onChange: (String) -> Unit) {
    OutlinedTextField(value, onChange, modifier.fillMaxWidth(), enabled = enabled, singleLine = true, label = { Text(label) },
        keyboardOptions = KeyboardOptions(keyboardType = keyboard))
}

@Composable
fun SettingsScreen(vm: ConnectionViewModel) {
    val theme by vm.themeIndex.collectAsStateWithLifecycle()
    val anim by vm.animations.collectAsStateWithLifecycle()
    ScreenScaffold("Settings") {
        NexusPanel(Modifier.fillMaxWidth(), title = "Theme") {
            NexusPalettes.forEachIndexed { i, pal ->
                Row(Modifier.fillMaxWidth().clip(androidx.compose.foundation.shape.RoundedCornerShape(8.dp)).clickable { vm.setTheme(i) }.padding(vertical = 8.dp),
                    verticalAlignment = Alignment.CenterVertically) {
                    Box(Modifier.size(22.dp).background(pal.accent, CircleShape))
                    Spacer(Modifier.width(12.dp)); Label(pal.name)
                    Spacer(Modifier.weight(1f)); if (i == theme) Label("ACTIVE", size = 11, mono = true, color = LocalPalette.current.accent)
                }
            }
        }
        NexusPanel(Modifier.fillMaxWidth(), title = "Effects") {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Switch(anim, vm::setAnimations); Spacer(Modifier.width(10.dp)); Label("Animations and glow pulses")
            }
        }
        NexusPanel(Modifier.fillMaxWidth(), title = "About") {
            KeyValue("Version", "0.1.0 (Phase 1)")
            Label("Light / AMOLED / glass themes, custom fonts and colors arrive with the dashboard in Phase 3.", dim = true, size = 12)
        }
    }
}
