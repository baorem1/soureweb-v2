import 'package:material_ui/material_ui.dart';

import '../../data/services/course_api_service.dart';
import 'course_learning_page.dart';

class OwnedCoursesPage extends StatefulWidget {
  const OwnedCoursesPage({
    required this.accessToken,
    this.apiService,
    super.key,
  });

  final String accessToken;
  final CourseApiService? apiService;

  @override
  State<OwnedCoursesPage> createState() => _OwnedCoursesPageState();
}

class _OwnedCoursesPageState extends State<OwnedCoursesPage> {
  late final CourseApiService _apiService;
  late final bool _ownsApiService;
  late Future<List<Map<String, dynamic>>> _coursesFuture;

  @override
  void initState() {
    super.initState();
    _apiService = widget.apiService ?? CourseApiService();
    _ownsApiService = widget.apiService == null;
    _reload();
  }

  @override
  void dispose() {
    if (_ownsApiService) _apiService.close();
    super.dispose();
  }

  void _reload() {
    _coursesFuture = _apiService.getOwnedCourses(
      accessToken: widget.accessToken,
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Khóa học của tôi')),
      body: FutureBuilder<List<Map<String, dynamic>>>(
        future: _coursesFuture,
        builder: (context, snapshot) {
          if (snapshot.connectionState != ConnectionState.done) {
            return const Center(child: CircularProgressIndicator());
          }
          if (snapshot.hasError) {
            final error = snapshot.error;
            final message = error is CourseApiException
                ? error.message
                : 'Không tải được khóa học của bạn.';
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Text(message, textAlign: TextAlign.center),
                    const SizedBox(height: 12),
                    FilledButton(
                      onPressed: () => setState(_reload),
                      child: const Text('Thử lại'),
                    ),
                  ],
                ),
              ),
            );
          }
          final courses = snapshot.data!;
          if (courses.isEmpty) {
            return const Center(
              child: Padding(
                padding: EdgeInsets.all(24),
                child: Text(
                  'Bạn chưa sở hữu khóa học nào.',
                  textAlign: TextAlign.center,
                ),
              ),
            );
          }
          return RefreshIndicator(
            onRefresh: () async => setState(_reload),
            child: ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: courses.length,
              separatorBuilder: (_, _) => const SizedBox(height: 10),
              itemBuilder: (context, index) {
                final course = courses[index];
                final progress = course['progressPercent'] as int;
                return Card(
                  child: ListTile(
                    leading: const CircleAvatar(
                      child: Icon(Icons.play_lesson_rounded),
                    ),
                    title: Text(course['title'] as String),
                    subtitle: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const SizedBox(height: 8),
                        LinearProgressIndicator(
                          value: progress / 100,
                          minHeight: 7,
                          borderRadius: BorderRadius.circular(8),
                        ),
                        const SizedBox(height: 6),
                        Text('$progress% hoàn thành'),
                      ],
                    ),
                    trailing: const Icon(Icons.chevron_right_rounded),
                    onTap: () {
                      Navigator.of(context).push(
                        MaterialPageRoute<void>(
                          builder: (_) => CourseLearningPage(
                            courseId: course['id'] as int,
                            courseTitle: course['title'] as String,
                            accessToken: widget.accessToken,
                            apiService: _apiService,
                          ),
                        ),
                      );
                    },
                  ),
                );
              },
            ),
          );
        },
      ),
    );
  }
}
