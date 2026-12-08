package link.nexus.app.ui

import androidx.compose.animation.animateColorAsState
import androidx.compose.animation.core.FiniteAnimationSpec
import androidx.compose.animation.core.snap
import androidx.compose.animation.core.tween
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.runtime.*
import androidx.compose.ui.graphics.Color

/** Central theme tokens. The Windows app mirrors these names/values (see windows/Nexus.App/App.xaml). */
data class NexusPalette(
    val name: String,
    val accent: Color,
    val bg: Color = Color(0xFF0E1013),
    val panel: Color = Color(0xFF171A1F),
    val panelHi: Color = Color(0xFF1F2329),
    val border: Color = Color(0xFF2B3038),
    val text: Color = Color(0xFFE8EAED),
    val textDim: Color = Color(0xFF8B929C),
    val ok: Color = Color(0xFF3DDC84),
    val bad: Color = Color(0xFFFF4D4D),
)

val NexusPalettes = listOf(
    NexusPalette("Industrial Orange", Color(0xFFFF8A1F)),
    NexusPalette("Cyber Blue", Color(0xFF2EB8FF)),
    NexusPalette("Crimson Red", Color(0xFFFF3B47)),
    NexusPalette("Emerald Green", Color(0xFF2EE59D)),
    NexusPalette("Neon Purple", Color(0xFFB45CFF)),
)

val LocalPalette = staticCompositionLocalOf { NexusPalettes[0] }
val LocalAnimations = staticCompositionLocalOf { true }

@Composable
fun NexusTheme(paletteIndex: Int, animations: Boolean, content: @Composable () -> Unit) {
    val target = NexusPalettes[paletteIndex.coerceIn(NexusPalettes.indices)]
    val spec: FiniteAnimationSpec<Color> = if (animations) tween<Color>(450) else snap()
    val accent by animateColorAsState(target.accent, spec, label = "accent")
    val palette = target.copy(accent = accent)
    val scheme = darkColorScheme(
        primary = palette.accent, onPrimary = Color(0xFF111111),
        background = palette.bg, onBackground = palette.text,
        surface = palette.panel, onSurface = palette.text,
        surfaceVariant = palette.panelHi, onSurfaceVariant = palette.textDim,
        outline = palette.border, error = palette.bad,
    )
    CompositionLocalProvider(LocalPalette provides palette, LocalAnimations provides animations) {
        MaterialTheme(colorScheme = scheme, content = content)
    }
}
