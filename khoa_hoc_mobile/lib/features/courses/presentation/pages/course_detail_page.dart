import 'package:material_ui/material_ui.dart';

import '../../../../core/network/image_url_resolver.dart';
import '../../data/models/course_detail.dart';
import '../../data/models/mobile_course.dart';
import '../../data/services/course_api_service.dart';
import '../../../orders/data/services/order_api_service.dart';
import '../../../orders/presentation/pages/course_checkout_page.dart';
import 'course_learning_page.dart';

class CourseDetailPage extends StatefulWidget {
  const CourseDetailPage({
    required this.courseId,
    this.apiService,
    this.accessToken,
    this.orderApiService,
    super.key,
  });

  final int courseId;
  final CourseApiService? apiService;
  final String? accessToken;
  final OrderApiService? orderApiService;

  @override
  State<CourseDetailPage> createState() => _CourseDetailPageState();
}

class _CourseDetailPageState extends State<CourseDetailPage> {
  late final CourseApiService _apiService;
  late final bool _ownsApiService;
  late Future<CourseDetail> _courseFuture;

  @override
  void initState() {
    super.initState();
    _apiService = widget.apiService ?? CourseApiService();
    _ownsApiService = widget.apiService == null;
    _courseFuture = _apiService.getCourse(widget.courseId);
  }

  @override
  void dispose() {
    if (_ownsApiService) _apiService.close();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Chi tiết khóa học')),
      body: FutureBuilder<CourseDetail>(
        future: _courseFuture,
        builder: (context, snapshot) {
          if (snapshot.connectionState != ConnectionState.done) {
            return const Center(child: CircularProgressIndicator());
          }
          if (snapshot.hasError) {
            final error = snapshot.error;
            final message = error is CourseApiException
                ? error.message
                : 'Không tải được thông tin khóa học.';
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Text(message, textAlign: TextAlign.center),
                    const SizedBox(height: 14),
                    FilledButton(
                      onPressed: () => setState(
                        () => _courseFuture = _apiService.getCourse(
                          widget.courseId,
                        ),
                      ),
                      child: const Text('Thử lại'),
                    ),
                  ],
                ),
              ),
            );
          }

          return _CourseDetailContent(
            detail: snapshot.data!,
            trialLessonId: snapshot.data!.trialLessonId,
            accessToken: widget.accessToken,
            orderApiService: widget.orderApiService,
            courseApiService: _apiService,
          );
        },
      ),
    );
  }
}

class _CourseDetailContent extends StatelessWidget {
  const _CourseDetailContent({
    required this.detail,
    required this.trialLessonId,
    required this.accessToken,
    required this.orderApiService,
    required this.courseApiService,
  });

  final CourseDetail detail;
  final int? trialLessonId;
  final String? accessToken;
  final OrderApiService? orderApiService;
  final CourseApiService courseApiService;

  Future<void> _openCourseAction(
    BuildContext context,
    MobileCourse course,
  ) async {
    final token = accessToken;
    final orderService = orderApiService;
    if (token == null || orderService == null) return;

    Map<String, dynamic> ownedResult;
    try {
      ownedResult = await courseApiService.getLearning(
        courseId: course.id,
        accessToken: token,
      );
    } on CourseApiException catch (error) {
      if (!context.mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.message)));
      return;
    }
    if (!context.mounted) return;

    if (ownedResult['isOwned'] == true) {
      Navigator.of(context).push(
        MaterialPageRoute<void>(
          builder: (_) => CourseLearningPage(
            courseId: course.id,
            courseTitle: course.title,
            accessToken: token,
          ),
        ),
      );
    } else {
      Navigator.of(context).push(
        MaterialPageRoute<void>(
          builder: (_) => CourseCheckoutPage(
            course: course,
            accessToken: token,
            orderApiService: orderService,
          ),
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final course = detail.course;
    final imageUrl = _resolveImageUrl(course.coverImage);
    final lessonCount = detail.chapters.fold<int>(
      0,
      (total, chapter) => total + chapter.lessonTitles.length,
    );

    return Scaffold(
      backgroundColor: const Color(0xFFF7F9FC),
      body: ListView(
        padding: EdgeInsets.zero,
        children: [
          AspectRatio(
            aspectRatio: 16 / 9,
            child: Stack(
              fit: StackFit.expand,
              children: [
                imageUrl == null
                    ? const _CourseDetailFallback()
                    : Image.network(
                        imageUrl,
                        fit: BoxFit.cover,
                        errorBuilder: (_, _, _) =>
                            const _CourseDetailFallback(),
                      ),
                const DecoratedBox(
                  decoration: BoxDecoration(
                    gradient: LinearGradient(
                      begin: Alignment.topCenter,
                      end: Alignment.bottomCenter,
                      colors: [Color(0x33000000), Color(0x99000000)],
                    ),
                  ),
                ),
                Positioned(
                  left: 16,
                  right: 16,
                  bottom: 16,
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Container(
                        padding: const EdgeInsets.symmetric(
                          horizontal: 10,
                          vertical: 6,
                        ),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          borderRadius: BorderRadius.circular(999),
                        ),
                        child: Text(
                          course.categoryName,
                          style: const TextStyle(
                            color: Color(0xFF1757B8),
                            fontSize: 12,
                            fontWeight: FontWeight.w800,
                          ),
                        ),
                      ),
                      const SizedBox(height: 8),
                      Text(
                        course.title,
                        maxLines: 2,
                        overflow: TextOverflow.ellipsis,
                        style: const TextStyle(
                          color: Colors.white,
                          fontSize: 21,
                          fontWeight: FontWeight.w900,
                          height: 1.15,
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ),
          ),
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 16, 16, 110),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Card(
                  margin: EdgeInsets.zero,
                  elevation: 0,
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(18),
                    side: const BorderSide(color: Color(0xFFE2E8F0)),
                  ),
                  child: Padding(
                    padding: const EdgeInsets.all(12),
                    child: Row(
                      children: [
                        Expanded(
                          child: _CourseMeta(
                            icon: Icons.star_rounded,
                            iconColor: const Color(0xFFE7A819),
                            label: course.rating.toStringAsFixed(1),
                            value: '${course.reviewCount} đánh giá',
                          ),
                        ),
                        const SizedBox(width: 8),
                        Expanded(
                          child: _CourseMeta(
                            icon: Icons.menu_book_outlined,
                            iconColor: const Color(0xFF1757B8),
                            label: '$lessonCount bài',
                            value: '${detail.chapters.length} chương',
                          ),
                        ),
                        const SizedBox(width: 8),
                        Expanded(
                          child: _CourseMeta(
                            icon: Icons.schedule_rounded,
                            iconColor: const Color(0xFF168A5B),
                            label: '${course.durationMinutes} phút',
                            value: _levelName(course.level),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 18),
                const Text(
                  'Giới thiệu khóa học',
                  style: TextStyle(
                    color: Color(0xFF172B4D),
                    fontSize: 18,
                    fontWeight: FontWeight.w800,
                  ),
                ),
                const SizedBox(height: 8),
                Text(
                  detail.description.isEmpty
                      ? course.shortDescription
                      : detail.description,
                  style: const TextStyle(
                    color: Color(0xFF475569),
                    height: 1.55,
                  ),
                ),
                const SizedBox(height: 18),
                Row(
                  children: [
                    const Expanded(
                      child: Text(
                        'Nội dung khóa học',
                        style: TextStyle(
                          color: Color(0xFF172B4D),
                          fontSize: 18,
                          fontWeight: FontWeight.w800,
                        ),
                      ),
                    ),
                    Text(
                      '${detail.chapters.length} chương',
                      style: const TextStyle(
                        color: Color(0xFF64748B),
                        fontSize: 12,
                        fontWeight: FontWeight.w700,
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 8),
                if (detail.chapters.isEmpty)
                  const Text(
                    'Chưa có đề cương cho khóa học này.',
                    style: TextStyle(color: Color(0xFF64748B)),
                  )
                else
                  ...detail.chapters.asMap().entries.map(
                    (entry) => Card(
                      margin: const EdgeInsets.only(bottom: 8),
                      elevation: 0,
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(14),
                        side: const BorderSide(color: Color(0xFFE2E8F0)),
                      ),
                      child: ExpansionTile(
                        tilePadding: const EdgeInsets.symmetric(
                          horizontal: 14,
                          vertical: 2,
                        ),
                        shape: const RoundedRectangleBorder(
                          side: BorderSide.none,
                        ),
                        title: Text(
                          '${entry.key + 1}. ${entry.value.title}',
                          style: const TextStyle(
                            color: Color(0xFF172B4D),
                            fontWeight: FontWeight.w700,
                          ),
                        ),
                        subtitle: Text(
                          '${entry.value.lessonTitles.length} bài học',
                          style: const TextStyle(
                            color: Color(0xFF64748B),
                            fontSize: 12,
                          ),
                        ),
                        children: entry.value.lessonTitles
                            .asMap()
                            .entries
                            .map(
                              (lesson) => ListTile(
                                dense: true,
                                leading: const Icon(
                                  Icons.play_circle_outline_rounded,
                                  color: Color(0xFF1757B8),
                                  size: 20,
                                ),
                                title: Text(
                                  lesson.value,
                                  style: const TextStyle(
                                    color: Color(0xFF475569),
                                    fontSize: 13,
                                  ),
                                ),
                              ),
                            )
                            .toList(growable: false),
                      ),
                    ),
                  ),
              ],
            ),
          ),
        ],
      ),
      bottomNavigationBar: accessToken != null && orderApiService != null
          ? SafeArea(
              top: false,
              child: Container(
                padding: const EdgeInsets.fromLTRB(16, 10, 16, 12),
                decoration: const BoxDecoration(
                  color: Colors.white,
                  border: Border(top: BorderSide(color: Color(0xFFE2E8F0))),
                ),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Row(
                      children: [
                        Expanded(
                          child: Column(
                            mainAxisSize: MainAxisSize.min,
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              const Text(
                                'Học phí',
                                style: TextStyle(
                                  color: Color(0xFF64748B),
                                  fontSize: 12,
                                ),
                              ),
                              Text(
                                course.isFree
                                    ? 'Miễn phí'
                                    : _formatPrice(course.price),
                                style: const TextStyle(
                                  color: Color(0xFF1757B8),
                                  fontSize: 17,
                                  fontWeight: FontWeight.w900,
                                ),
                              ),
                            ],
                          ),
                        ),
                        const SizedBox(width: 12),
                        SizedBox(
                          width: 150,
                          child: FilledButton(
                            onPressed: () => _openCourseAction(context, course),
                            style: FilledButton.styleFrom(
                              minimumSize: const Size.fromHeight(48),
                              shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(12),
                              ),
                            ),
                            child: const Text('Bắt đầu học'),
                          ),
                        ),
                      ],
                    ),
                    if (trialLessonId != null) ...[
                      const SizedBox(height: 8),
                      OutlinedButton.icon(
                        onPressed: () => Navigator.of(context).push(
                          MaterialPageRoute<void>(
                            builder: (_) => CourseLearningPage(
                              courseId: course.id,
                              courseTitle: course.title,
                              accessToken: accessToken!,
                            ),
                          ),
                        ),
                        icon: const Icon(Icons.play_circle_outline_rounded),
                        label: const Text('Học thử miễn phí'),
                        style: OutlinedButton.styleFrom(
                          minimumSize: const Size.fromHeight(42),
                        ),
                      ),
                    ],
                  ],
                ),
              ),
            )
          : null,
    );
  }
}

class _CourseDetailFallback extends StatelessWidget {
  const _CourseDetailFallback();

  @override
  Widget build(BuildContext context) {
    return Image.asset(
      'assets/images/course-placeholder.png',
      fit: BoxFit.cover,
    );
  }
}

class _CourseMeta extends StatelessWidget {
  const _CourseMeta({
    required this.icon,
    required this.iconColor,
    required this.label,
    required this.value,
  });

  final IconData icon;
  final Color iconColor;
  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    return Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(icon, color: iconColor, size: 21),
        const SizedBox(height: 5),
        Text(
          label,
          textAlign: TextAlign.center,
          style: const TextStyle(
            color: Color(0xFF172B4D),
            fontSize: 12,
            fontWeight: FontWeight.w800,
          ),
        ),
        const SizedBox(height: 2),
        Text(
          value,
          maxLines: 1,
          overflow: TextOverflow.ellipsis,
          textAlign: TextAlign.center,
          style: const TextStyle(color: Color(0xFF64748B), fontSize: 10),
        ),
      ],
    );
  }
}

String? _resolveImageUrl(String? path) {
  return ImageUrlResolver.resolve(path);
}

String _levelName(int level) => switch (level) {
  0 => 'Cơ bản',
  1 => 'Trung cấp',
  2 => 'Nâng cao',
  _ => 'Mọi cấp độ',
};

String _formatPrice(double price) {
  final amount = price.round().toString();
  final grouped = amount.replaceAllMapped(
    RegExp(r'\B(?=(\d{3})+(?!\d))'),
    (_) => '.',
  );
  return '$grouped đ';
}
