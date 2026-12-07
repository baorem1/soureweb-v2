import 'package:material_ui/material_ui.dart';

abstract final class AppTheme {
  static const brandBlue = Color(0xFF1757B8);

  static final light = ThemeData(
    useMaterial3: true,
    colorScheme: ColorScheme.fromSeed(seedColor: brandBlue),
    scaffoldBackgroundColor: const Color(0xFFF4F7FC),
    fontFamily: 'Roboto',
  );
}
