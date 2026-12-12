class MobileProfile {
  const MobileProfile({
    required this.fullName,
    required this.email,
    required this.phoneNumber,
    required this.avatarUrl,
    required this.birthDate,
    required this.roleName,
    required this.completedLessons,
    required this.ownedCourses,
    required this.level,
    required this.levelName,
    required this.levelProgress,
  });

  final String fullName;
  final String email;
  final String? phoneNumber;
  final String? avatarUrl;
  final String? birthDate;
  final String roleName;
  final int completedLessons;
  final int ownedCourses;
  final int level;
  final String levelName;
  final int levelProgress;

  factory MobileProfile.fromJson(Map<String, dynamic> json) {
    return MobileProfile(
      fullName: _readString(json, 'fullName'),
      email: _readString(json, 'email'),
      phoneNumber: _readNullableString(json, 'phoneNumber'),
      avatarUrl: _readNullableString(json, 'avatarUrl'),
      birthDate: _readNullableString(json, 'birthDate'),
      roleName: _readString(json, 'roleName'),
      completedLessons: _readInt(json, 'completedLessons'),
      ownedCourses: _readInt(json, 'ownedCourses'),
      level: _readInt(json, 'level'),
      levelName: _readString(json, 'levelName'),
      levelProgress: _readInt(json, 'levelProgress'),
    );
  }
}

String _readString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('Profile field "$key" is invalid.');
}

String? _readNullableString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null || value is String) return value as String?;
  throw FormatException('Profile field "$key" is invalid.');
}

int _readInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('Profile field "$key" is invalid.');
}
