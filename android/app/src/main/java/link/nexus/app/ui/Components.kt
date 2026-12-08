package link.nexus.app.ui

import androidx.compose.animation.core.*
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Text
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.alpha
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

/** Metallic panel: vertical steel gradient, hairline border and an accent rim light on the top edge. */
@Composable
fun NexusPanel(modifier: Modifier = Modifier, title: String? = null, content: @Composable ColumnScope.() -> Unit) {
    val p = LocalPalette.current
    val shape = RoundedCornerShape(14.dp)
    Column(
        modifier
            .clip(shape)
            .background(Brush.verticalGradient(listOf(p.panelHi, p.panel)), shape)
            .border(BorderStroke(1.dp, p.border), shape)
            .drawBehind {
                drawLine(Brush.horizontalGradient(listOf(Color.Transparent, p.accent.copy(alpha = 0.8f), Color.Transparent)),
                    Offset(size.width * 0.1f, 0f), Offset(size.width * 0.9f, 0f), strokeWidth = 2f)
            }
            .padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(10.dp),
    ) {
        if (title != null) Text(title.uppercase(), color = p.accent, fontSize = 11.sp, fontWeight = FontWeight.SemiBold,
            fontFamily = FontFamily.Monospace, letterSpacing = 1.5.sp)
        content()
    }
}

@Composable
fun StatusDot(color: Color, pulse: Boolean = false, size: Int = 10) {
    val anim = LocalAnimations.current
    val alpha by if (pulse && anim) rememberInfiniteTransition(label = "pulse").animateFloat(
        0.35f, 1f, infiniteRepeatable(tween(900), RepeatMode.Reverse), label = "a"
    ) else remember { mutableStateOf(1f) }
    Box(Modifier.size(size.dp).alpha(alpha)
        .drawBehind { drawCircle(color.copy(alpha = 0.35f), radius = this.size.minDimension) }
        .background(color, CircleShape))
}

@Composable
fun NexusButton(text: String, modifier: Modifier = Modifier, enabled: Boolean = true, onClick: () -> Unit) {
    val p = LocalPalette.current
    val shape = RoundedCornerShape(10.dp)
    Box(
        modifier
            .alpha(if (enabled) 1f else 0.35f)
            .background(Brush.verticalGradient(listOf(p.accent, p.accent.copy(alpha = 0.78f))), shape)
            .clickable(enabled = enabled, onClick = onClick)
            .padding(horizontal = 18.dp, vertical = 11.dp),
        contentAlignment = Alignment.Center,
    ) { Text(text, color = Color(0xFF111111), fontWeight = FontWeight.SemiBold, fontSize = 14.sp) }
}

@Composable
fun GhostButton(text: String, modifier: Modifier = Modifier, onClick: () -> Unit) {
    val p = LocalPalette.current
    val shape = RoundedCornerShape(10.dp)
    Box(modifier.border(1.dp, p.border, shape).clickable(onClick = onClick).padding(horizontal = 16.dp, vertical = 10.dp),
        contentAlignment = Alignment.Center) { Text(text, color = p.text, fontSize = 13.sp) }
}

@Composable
fun Label(text: String, dim: Boolean = false, size: Int = 14, mono: Boolean = false, color: Color? = null, weight: FontWeight? = null) {
    val p = LocalPalette.current
    Text(text, color = color ?: if (dim) p.textDim else p.text, fontSize = size.sp, fontWeight = weight,
        fontFamily = if (mono) FontFamily.Monospace else null)
}

@Composable
fun KeyValue(k: String, v: String) {
    Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
        Label(k, dim = true, size = 13); Spacer(Modifier.width(12.dp)); Label(v, size = 13, mono = true)
    }
}
