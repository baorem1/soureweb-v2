import 'package:material_ui/material_ui.dart';

abstract final class AppTheme {
  static const brandBlue = Color(0xFF1757B8);

  static final light = ThemeData(
    useMaterial3: true,
    colorScheme: ColorScheme.fromSeed(seedColor: brandBlue),
    scaffoldBackgroundColor: const Color(0xFFF4F7FC),
    fontFamily: 'Roboto',
  );

  static final dark = ThemeData(
    useMaterial3: true,
    brightness: Brightness.dark,
    colorScheme: ColorScheme.fromSeed(
      seedColor: brandBlue,
      brightness: Brightness.dark,
      surface: const Color(0xFF242526),
      onSurface: const Color(0xFFE4E6EB),
    ),
    scaffoldBackgroundColor: const Color(0xFF18191A),
    canvasColor: const Color(0xFF242526),
    cardColor: const Color(0xFF242526),
    dividerColor: const Color(0xFF3A3B3C),
    appBarTheme: const AppBarTheme(
      backgroundColor: Color(0xFF242526),
      foregroundColor: Color(0xFFE4E6EB),
      elevation: 0,
      surfaceTintColor: Colors.transparent,
    ),
    cardTheme: CardThemeData(
      color: const Color(0xFF242526),
      elevation: 0,
      margin: EdgeInsets.zero,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: const BorderSide(color: Color(0xFF3A3B3C)),
      ),
    ),
    navigationBarTheme: NavigationBarThemeData(
      backgroundColor: const Color(0xFF242526),
      indicatorColor: const Color(0xFF263951),
      labelTextStyle: WidgetStateProperty.resolveWith(
        (states) => TextStyle(
          color: states.contains(WidgetState.selected)
              ? const Color(0xFF70A5FF)
              : const Color(0xFFB0B3B8),
          fontSize: 12,
          fontWeight: FontWeight.w600,
        ),
      ),
      iconTheme: WidgetStateProperty.resolveWith(
        (states) => IconThemeData(
          color: states.contains(WidgetState.selected)
              ? const Color(0xFF70A5FF)
              : const Color(0xFFB0B3B8),
        ),
      ),
    ),
    switchTheme: SwitchThemeData(
      thumbColor: WidgetStateProperty.resolveWith(
        (states) => states.contains(WidgetState.selected)
            ? const Color(0xFF70A5FF)
            : const Color(0xFFB0B3B8),
      ),
      trackColor: WidgetStateProperty.resolveWith(
        (states) => states.contains(WidgetState.selected)
            ? const Color(0xFF2D4A6F)
            : const Color(0xFF3A3B3C),
      ),
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: const Color(0xFF3A3B3C),
      border: OutlineInputBorder(
        borderRadius: BorderRadius.circular(14),
        borderSide: BorderSide.none,
      ),
      enabledBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(14),
        borderSide: BorderSide.none,
      ),
      focusedBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(14),
        borderSide: const BorderSide(color: Color(0xFF70A5FF), width: 1.5),
      ),
      hintStyle: const TextStyle(color: Color(0xFFB0B3B8)),
      labelStyle: const TextStyle(color: Color(0xFFB0B3B8)),
    ),
    fontFamily: 'Roboto',
  );
}
