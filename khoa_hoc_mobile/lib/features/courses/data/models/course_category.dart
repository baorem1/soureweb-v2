class CourseCategory {
  const CourseCategory({
    required this.id,
    required this.name,
    required this.courseCount,
  });

  final int id;
  final String name;
  final int courseCount;

  factory CourseCategory.fromJson(Map<String, dynamic> json) {
    return CourseCategory(
      id: _readInt(json, 'id'),
      name: _readString(json, 'name'),
      courseCount: _readInt(json, 'courseCount'),
    );
  }
}

int _readInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('Course category field "$key" is invalid.');
}

String _readString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('Course category field "$key" is invalid.');
}
