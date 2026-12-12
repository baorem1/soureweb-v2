import 'package:material_ui/material_ui.dart';
import 'package:shared_preferences/shared_preferences.dart';

class ThemeController {
  ThemeController._();

  static final notMode = ValueNotifier<ThemeMode>(ThemeMode.light);

  static Future<void> load() async {
    final preferences = await SharedPreferences.getInstance();
    notMode.value = (preferences.getBool('dark_mode') ?? false)
        ? ThemeMode.dark
        : ThemeMode.light;
  }

  static Future<void> setDark(bool isDark) async {
    final preferences = await SharedPreferences.getInstance();
    await preferences.setBool('dark_mode', isDark);
    notMode.value = isDark ? ThemeMode.dark : ThemeMode.light;
  }
}
