import 'package:shared_preferences/shared_preferences.dart';

class AuthSessionStore {
  static const _accessTokenKey = 'auth_access_token';
  static const _fullNameKey = 'auth_full_name';

  Future<String?> getAccessToken() async {
    final preferences = await SharedPreferences.getInstance();
    final token = preferences.getString(_accessTokenKey);
    return token == null || token.isEmpty ? null : token;
  }

  Future<String?> getFullName() async {
    final preferences = await SharedPreferences.getInstance();
    final fullName = preferences.getString(_fullNameKey);
    return fullName == null || fullName.isEmpty ? null : fullName;
  }

  Future<void> save({
    required String accessToken,
    required String fullName,
  }) async {
    final preferences = await SharedPreferences.getInstance();
    await preferences.setString(_accessTokenKey, accessToken);
    await preferences.setString(_fullNameKey, fullName);
  }

  Future<void> clear() async {
    final preferences = await SharedPreferences.getInstance();
    await preferences.remove(_accessTokenKey);
    await preferences.remove(_fullNameKey);
  }
}
