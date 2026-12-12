import 'mobile_course.dart';

class CourseChapter {
  const CourseChapter({required this.title, required this.lessonTitles});

  final String title;
  final List<String> lessonTitles;

  factory CourseChapter.fromJson(Map<String, dynamic> json) {
    final lessonTitles = json['lessonTitles'];
    if (lessonTitles is! List<dynamic> ||
        lessonTitles.any((title) => title is! String)) {
      throw const FormatException('Course chapter lessons are invalid.');
    }
    return CourseChapter(
      title: _readString(json, 'title'),
      lessonTitles: lessonTitles.cast<String>(),
    );
  }
}

class CourseDetail {
  const CourseDetail({
    required this.course,
    required this.description,
    required this.chapters,
  });

  final MobileCourse course;
  final String description;
  final List<CourseChapter> chapters;

  factory CourseDetail.fromJson(Map<String, dynamic> json) {
    final course = json['course'];
    final chapters = json['chapters'];
    if (course is! Map<String, dynamic> || chapters is! List<dynamic>) {
      throw const FormatException('Course detail is invalid.');
    }
    return CourseDetail(
      course: MobileCourse.fromJson(course),
      description: _readString(json, 'description'),
      chapters: chapters
          .map(
            (chapter) => CourseChapter.fromJson(
              _readObject(chapter),
            ),
          )
          .toList(growable: false),
    );
  }
}

Map<String, dynamic> _readObject(Object? value) {
  if (value is Map<String, dynamic>) return value;
  throw const FormatException('Course chapter is invalid.');
}

String _readString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('Course detail field "$key" is invalid.');
}
