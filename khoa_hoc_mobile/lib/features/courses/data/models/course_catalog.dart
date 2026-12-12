import 'course_category.dart';
import 'mobile_course.dart';

class CourseCatalog {
  const CourseCatalog({
    required this.courses,
    required this.categories,
    required this.page,
    required this.pageSize,
    required this.totalCount,
  });

  final List<MobileCourse> courses;
  final List<CourseCategory> categories;
  final int page;
  final int pageSize;
  final int totalCount;

  factory CourseCatalog.fromJson(Map<String, dynamic> json) {
    final courses = json['courses'];
    final categories = json['categories'];
    if (courses is! List<dynamic> || categories is! List<dynamic>) {
      throw const FormatException('Course catalog lists are invalid.');
    }

    return CourseCatalog(
      courses: courses
          .map((item) => MobileCourse.fromJson(_readObject(item)))
          .toList(growable: false),
      categories: categories
          .map((item) => CourseCategory.fromJson(_readObject(item)))
          .toList(growable: false),
      page: _readInt(json, 'page'),
      pageSize: _readInt(json, 'pageSize'),
      totalCount: _readInt(json, 'totalCount'),
    );
  }
}

Map<String, dynamic> _readObject(Object? value) {
  if (value is Map<String, dynamic>) return value;
  throw const FormatException('Course catalog item is invalid.');
}

int _readInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('Course catalog field "$key" is invalid.');
}
