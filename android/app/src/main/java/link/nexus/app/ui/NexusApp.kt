package link.nexus.app.ui

import androidx.compose.animation.AnimatedContent
import androidx.compose.animation.core.tween
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.slideInVertically
import androidx.compose.animation.togetherWith
import androidx.compose.foundation.layout.*
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.*
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.platform.LocalConfiguration
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import link.nexus.app.ConnectionViewModel

/** phase == null → implemented in the current build. Everything else renders an honest "in development" screen. */
enum class Dest(val label: String, val icon: ImageVector, val phase: String?, val description: String) {
    HOME("Home", Icons.Default.Home, null, ""),
    DASHBOARD("PC Monitor", Icons.Default.Info, "Phase 3", "Circular CPU/GPU gauges, graphs and hardware stats from the Windows sensor service."),
    KEYBOARD("Keyboard", Icons.Default.Edit, "Phase 2", "Full-screen PC keyboard with volume control, sent to Windows via SendInput."),
    TOUCHPAD("Touchpad", Icons.Default.Place, "Phase 2", "Touchpad, gestures, media and custom remote buttons."),
    SCREEN("Second Screen", Icons.Default.Menu, "Phase 5", "Extended desktop. Needs a signed IddCx virtual display driver on Windows."),
    CONNECT("Connect", Icons.Default.Share, null, ""),
    SETTINGS("Settings", Icons.Default.Settings, null, ""),
}

@Composable
fun NexusApp(vm: ConnectionViewModel) {
    val theme by vm.themeIndex.collectAsStateWithLifecycle()
    val anim by vm.animations.collectAsStateWithLifecycle()
    NexusTheme(theme, anim) {
        var dest by remember { mutableStateOf(Dest.HOME) }
        val wide = LocalConfiguration.current.screenWidthDp >= 600
        val p = LocalPalette.current
        Surface(Modifier.fillMaxSize(), color = p.bg) {
            Row(Modifier.fillMaxSize().safeDrawingPadding()) {
                if (wide) NavigationRail(containerColor = p.panel) {
                    Dest.entries.forEach { d ->
                        NavigationRailItem(dest == d, { dest = d }, { Icon(d.icon, d.label) }, label = { Text(d.label) },
                            colors = NavigationRailItemDefaults.colors(selectedIconColor = androidx.compose.ui.graphics.Color(0xFF111111), indicatorColor = p.accent))
                    }
                }
                Scaffold(Modifier.weight(1f), containerColor = p.bg, contentWindowInsets = WindowInsets(0),
                    bottomBar = {
                        if (!wide) NavigationBar(containerColor = p.panel) {
                            Dest.entries.forEach { d ->
                                NavigationBarItem(dest == d, { dest = d }, { Icon(d.icon, d.label) },
                                    label = { Text(d.label, maxLines = 1, style = MaterialTheme.typography.labelSmall) }, alwaysShowLabel = false,
                                    colors = NavigationBarItemDefaults.colors(selectedIconColor = androidx.compose.ui.graphics.Color(0xFF111111), indicatorColor = p.accent))
                            }
                        }
                    }) { pad ->
                    Box(Modifier.padding(pad)) {
                        AnimatedContent(dest, label = "screen", transitionSpec = {
                            if (anim) (fadeIn(tween(250)) + slideInVertically(tween(250)) { it / 24 }) togetherWith fadeOut(tween(120))
                            else fadeIn(tween(0)) togetherWith fadeOut(tween(0))
                        }) { d ->
                            when (d) {
                                Dest.HOME -> HomeScreen(vm) { dest = it }
                                Dest.CONNECT -> ConnectScreen(vm)
                                Dest.SETTINGS -> SettingsScreen(vm)
                                else -> PlaceholderScreen(d)
                            }
                        }
                    }
                }
            }
        }
    }
}
