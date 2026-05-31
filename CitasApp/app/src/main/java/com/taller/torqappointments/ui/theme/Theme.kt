package com.taller.torqappointments.ui.theme

import android.app.Activity
import android.os.Build
import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.runtime.SideEffect
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.toArgb
import androidx.compose.ui.platform.LocalView
import androidx.core.view.WindowCompat

private val DarkColorScheme = darkColorScheme(
    primary = PrimaryCharcoal,
    onPrimary = TextOnPrimary,
    primaryContainer = PrimaryDarkGray,
    onPrimaryContainer = TextOnDark,
    secondary = OrangeAccent,
    onSecondary = TextOnPrimary,
    secondaryContainer = OrangeLight,
    background = BackgroundDark,
    onBackground = TextOnDark,
    surface = SurfaceDark,
    onSurface = TextOnDark,
    surfaceVariant = CardDark,
    onSurfaceVariant = TextOnDark,
    error = StatusCancelled,
)

private val LightColorScheme = lightColorScheme(
    primary = PrimaryBlack,
    onPrimary = TextOnPrimary,
    primaryContainer = PrimarySurface,
    onPrimaryContainer = PrimaryBlack,
    secondary = OrangeAccent,
    onSecondary = TextOnPrimary,
    secondaryContainer = Color(0xFFFFE0B2),
    background = BackgroundLight,
    onBackground = TextPrimary,
    surface = SurfaceLight,
    onSurface = TextPrimary,
    surfaceVariant = Color(0xFFF0F0F5),
    onSurfaceVariant = TextSecondary,
    error = StatusCancelled,
)

@Composable
fun TorqAppointmentsTheme(
    darkTheme: Boolean = isSystemInDarkTheme(),
    content: @Composable () -> Unit
) {
    val colorScheme = if (darkTheme) DarkColorScheme else LightColorScheme

    val view = LocalView.current
    if (!view.isInEditMode) {
        SideEffect {
            val window = (view.context as Activity).window
            window.statusBarColor = colorScheme.primary.toArgb()
            WindowCompat.getInsetsController(window, view).isAppearanceLightStatusBars = false
        }
    }

    MaterialTheme(
        colorScheme = colorScheme,
        typography = AppTypography,
        content = content
    )
}
