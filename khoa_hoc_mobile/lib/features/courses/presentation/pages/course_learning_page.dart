import 'package:material_ui/material_ui.dart';
import 'package:url_launcher/url_launcher.dart';
import 'package:video_player/video_player.dart';
import 'package:flutter/services.dart';

import '../../../../../core/config/app_config.dart';
import '../../data/services/course_api_service.dart';

class CourseLearningPage extends StatefulWidget {
  const CourseLearningPage({
    required this.courseId,
    required this.courseTitle,
    required this.accessToken,
    this.apiService,
    super.key,
  });

  final int courseId;
  final String courseTitle;
  final String accessToken;
  final CourseApiService? apiService;

  @override
  State<CourseLearningPage> createState() => _CourseLearningPageState();
}

class _LandscapeLessonPlayer extends StatefulWidget {
  const _LandscapeLessonPlayer({
    required this.courseId,
    required this.lessonId,
    required this.accessToken,
    required this.title,
    required this.videoUrl,
  });

  final int courseId;
  final int lessonId;
  final String accessToken;
  final String title;
  final String? videoUrl;

  @override
  State<_LandscapeLessonPlayer> createState() => _LandscapeLessonPlayerState();
}

class _LandscapeLessonPlayerState extends State<_LandscapeLessonPlayer> {
  VideoPlayerController? _controller;
  bool _loading = true;
  String? _error;
  double _volume = 1;
  double _speed = 1;
  bool _timelineDragging = false;
  double _timelineValue = 0;

  @override
  void initState() {
    super.initState();
    _enterLandscape();
  }

  Future<void> _enterLandscape() async {
    await SystemChrome.setPreferredOrientations([
      DeviceOrientation.landscapeLeft,
      DeviceOrientation.landscapeRight,
    ]);
    await SystemChrome.setEnabledSystemUIMode(SystemUiMode.immersiveSticky);
    await _initialize();
  }

  Future<void> _initialize() async {
    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null) {
      setState(() {
        _loading = false;
        _error = 'API mobile chưa được cấu hình.';
      });
      return;
    }

    final videoUrl = widget.videoUrl?.trim();
    final uri =
        videoUrl != null &&
            (videoUrl.startsWith('http://') ||
                videoUrl.startsWith('https://')) &&
            !videoUrl.contains('youtube.com') &&
            !videoUrl.contains('youtu.be')
        ? Uri.parse(videoUrl)
        : baseUri.resolve(
            '/api/mobile/courses/${widget.courseId}/lessons/${widget.lessonId}/video',
          );

    final controller = VideoPlayerController.networkUrl(
      uri,
      httpHeaders: {
        'Authorization': 'Bearer ${widget.accessToken}',
        'Accept': 'video/mp4, video/webm, video/ogg',
      },
    );
    _controller = controller;
    try {
      await controller.initialize();
      await controller.setVolume(_volume);
      await controller.setPlaybackSpeed(_speed);
      controller.addListener(_listener);
      await controller.play();
      if (!mounted) return;
      setState(() => _loading = false);
    } catch (_) {
      if (!mounted) return;
      setState(() {
        _loading = false;
        _error = 'Không phát được video.';
      });
    }
  }

  void _listener() {
    if (!mounted || _timelineDragging) return;
    final duration = _controller?.value.duration;
    if (duration == null || duration.inMilliseconds <= 0) return;
    setState(() {
      _timelineValue =
          (_controller!.value.position.inMilliseconds / duration.inMilliseconds)
              .clamp(0.0, 1.0);
    });
  }

  void _seekBy(int seconds) {
    final controller = _controller;
    if (controller == null) return;
    if (!controller.value.isInitialized ||
        controller.value.duration.inMilliseconds <= 0) {
      return;
    }
    var position = controller.value.position + Duration(seconds: seconds);
    if (position < Duration.zero) position = Duration.zero;
    final duration = controller.value.duration;
    if (duration > Duration.zero && position > duration) position = duration;
    controller.seekTo(position);
  }

  void _seekToRatio(double ratio) {
    final controller = _controller;
    if (controller == null) return;
    if (!controller.value.isInitialized ||
        controller.value.duration.inMilliseconds <= 0) {
      return;
    }
    final duration = controller.value.duration;
    if (duration <= Duration.zero) return;
    controller.seekTo(duration * ratio);
  }

  String _formatDuration(Duration duration) {
    final totalSeconds = duration.inSeconds;
    if (totalSeconds <= 0) return '0:00';
    final minutes = totalSeconds ~/ 60;
    final seconds = (totalSeconds % 60).toString().padLeft(2, '0');
    return '$minutes:$seconds';
  }

  Future<void> _exit() async {
    await SystemChrome.setEnabledSystemUIMode(SystemUiMode.edgeToEdge);
    await SystemChrome.setPreferredOrientations([
      DeviceOrientation.portraitUp,
      DeviceOrientation.portraitDown,
    ]);
    if (!mounted) return;
    Navigator.of(context).pop();
  }

  @override
  void dispose() {
    _controller?.removeListener(_listener);
    _controller?.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final controller = _controller;
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, result) async {
        if (!didPop) await _exit();
      },
      child: Scaffold(
        backgroundColor: Colors.black,
        body: SafeArea(
          child: Stack(
            fit: StackFit.expand,
            children: [
              if (_loading)
                const Center(child: CircularProgressIndicator())
              else if (_error != null)
                Center(
                  child: Text(
                    _error!,
                    style: const TextStyle(color: Colors.white),
                  ),
                )
              else if (controller != null)
                Center(
                  child: AspectRatio(
                    aspectRatio: controller.value.aspectRatio,
                    child: VideoPlayer(controller),
                  ),
                ),
              Positioned(
                left: 8,
                top: 8,
                child: IconButton(
                  tooltip: 'Thoát toàn màn hình',
                  onPressed: _exit,
                  icon: const Icon(
                    Icons.arrow_back_rounded,
                    color: Colors.white,
                  ),
                ),
              ),
              if (controller != null && !_loading)
                Positioned(
                  left: 16,
                  right: 16,
                  bottom: 8,
                  child: Container(
                    padding: const EdgeInsets.symmetric(horizontal: 8),
                    decoration: BoxDecoration(
                      color: Colors.black54,
                      borderRadius: BorderRadius.circular(14),
                    ),
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Row(
                          children: [
                            Text(
                              _formatDuration(controller.value.position),
                              style: const TextStyle(
                                color: Colors.white,
                                fontSize: 12,
                              ),
                            ),
                            Expanded(
                              child: Slider(
                                value: _timelineDragging
                                    ? _timelineValue
                                    : controller
                                              .value
                                              .duration
                                              .inMilliseconds ==
                                          0
                                    ? 0
                                    : (controller
                                                  .value
                                                  .position
                                                  .inMilliseconds /
                                              controller
                                                  .value
                                                  .duration
                                                  .inMilliseconds)
                                          .clamp(0.0, 1.0),
                                onChangeStart: (_) {
                                  setState(() => _timelineDragging = true);
                                },
                                onChanged: (value) {
                                  setState(() => _timelineValue = value);
                                },
                                onChangeEnd: (value) {
                                  _timelineDragging = false;
                                  _seekToRatio(value);
                                },
                                activeColor: const Color(0xFFFFC107),
                              ),
                            ),
                            Text(
                              controller.value.duration.inMilliseconds > 0
                                  ? _formatDuration(controller.value.duration)
                                  : '--:--',
                              style: const TextStyle(
                                color: Colors.white,
                                fontSize: 12,
                              ),
                            ),
                          ],
                        ),
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                          children: [
                            IconButton(
                              onPressed: () => _seekBy(-10),
                              icon: const Icon(
                                Icons.replay_10_rounded,
                                color: Colors.white,
                              ),
                            ),
                            IconButton(
                              onPressed: () {
                                if (controller.value.isPlaying) {
                                  controller.pause();
                                } else {
                                  controller.play();
                                }
                              },
                              icon: Icon(
                                controller.value.isPlaying
                                    ? Icons.pause_circle_filled_rounded
                                    : Icons.play_circle_filled_rounded,
                                color: Colors.white,
                                size: 42,
                              ),
                            ),
                            IconButton(
                              onPressed: () => _seekBy(10),
                              icon: const Icon(
                                Icons.forward_10_rounded,
                                color: Colors.white,
                              ),
                            ),
                            IconButton(
                              onPressed: () {
                                controller.pause();
                                controller.seekTo(Duration.zero);
                              },
                              icon: const Icon(
                                Icons.stop_circle_rounded,
                                color: Colors.white,
                              ),
                            ),
                            const Icon(
                              Icons.volume_up_rounded,
                              color: Colors.white,
                            ),
                            SizedBox(
                              width: 100,
                              child: Slider(
                                value: _volume,
                                min: 0,
                                max: 1,
                                onChanged: (value) {
                                  setState(() => _volume = value);
                                  controller.setVolume(value);
                                },
                              ),
                            ),
                            PopupMenuButton<double>(
                              onSelected: (value) {
                                setState(() => _speed = value);
                                controller.setPlaybackSpeed(value);
                              },
                              icon: Text(
                                '${_speed}x',
                                style: const TextStyle(color: Colors.white),
                              ),
                              itemBuilder: (_) => const [
                                PopupMenuItem(value: 0.5, child: Text('0.5x')),
                                PopupMenuItem(
                                  value: 0.75,
                                  child: Text('0.75x'),
                                ),
                                PopupMenuItem(value: 1.0, child: Text('1x')),
                                PopupMenuItem(
                                  value: 1.25,
                                  child: Text('1.25x'),
                                ),
                                PopupMenuItem(value: 1.5, child: Text('1.5x')),
                                PopupMenuItem(value: 2.0, child: Text('2x')),
                              ],
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                ),
            ],
          ),
        ),
      ),
    );
  }
}

class _CourseLearningPageState extends State<CourseLearningPage> {
  late final CourseApiService _apiService;
  late final bool _ownsApiService;
  late Future<Map<String, dynamic>> _learningFuture;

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
    _learningFuture = _apiService.getLearning(
      courseId: widget.courseId,
      accessToken: widget.accessToken,
    );
  }

  Future<void> _completeLesson(int lessonId) async {
    try {
      await _apiService.completeLesson(
        courseId: widget.courseId,
        lessonId: lessonId,
        accessToken: widget.accessToken,
      );
      if (!mounted) return;
      setState(_reload);
      try {
        final certificate = await _apiService.getCertificate(
          courseId: widget.courseId,
          accessToken: widget.accessToken,
        );
        if (!mounted) return;
        await showDialog<void>(
          context: context,
          builder: (dialogContext) => AlertDialog(
            title: const Text('Chúc mừng!'),
            content: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Icon(
                  Icons.workspace_premium_rounded,
                  size: 56,
                  color: Color(0xFFE7A819),
                ),
                const SizedBox(height: 12),
                const Text(
                  'Bạn đã hoàn thành 100% khóa học và nhận được chứng nhận.',
                ),
                const SizedBox(height: 10),
                Text(
                  'Mã: ${certificate['code']}',
                  style: const TextStyle(fontWeight: FontWeight.w800),
                ),
              ],
            ),
            actions: [
              FilledButton(
                onPressed: () => Navigator.pop(dialogContext),
                child: const Text('Xem sau'),
              ),
            ],
          ),
        );
      } on CourseApiException {
        // Chưa đạt 100%: không có chứng nhận để hiển thị.
      }
    } on CourseApiException catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.message)));
    }
  }

  Future<void> _openLesson(Map<String, dynamic> lesson) async {
    if (lesson['isLocked'] as bool) return;
    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.white,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(20)),
      ),
      builder: (_) => _LessonPlayerSheet(
        courseId: widget.courseId,
        lessonId: lesson['id'] as int,
        accessToken: widget.accessToken,
        title: lesson['title'] as String,
        videoUrl: lesson['videoUrl'] as String?,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text(widget.courseTitle)),
      body: FutureBuilder<Map<String, dynamic>>(
        future: _learningFuture,
        builder: (context, snapshot) {
          if (snapshot.connectionState != ConnectionState.done) {
            return const Center(child: CircularProgressIndicator());
          }
          if (snapshot.hasError) {
            final error = snapshot.error;
            final message = error is CourseApiException
                ? error.message
                : 'Không tải được khóa học.';
            return Center(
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
            );
          }

          final learning = snapshot.data!;
          final chapters = learning['chapters'];
          final progress = learning['progressPercent'] as int;
          return ListView(
            padding: const EdgeInsets.all(16),
            children: [
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        'Tiến độ: $progress%',
                        style: const TextStyle(
                          fontSize: 16,
                          fontWeight: FontWeight.w700,
                        ),
                      ),
                      const SizedBox(height: 10),
                      LinearProgressIndicator(
                        value: progress / 100,
                        minHeight: 8,
                        borderRadius: BorderRadius.circular(8),
                      ),
                    ],
                  ),
                ),
              ),
              if (chapters is List)
                ...chapters.map((chapterValue) {
                  final chapter = chapterValue as Map<String, dynamic>;
                  final lessons = chapter['lessons'] as List<dynamic>;
                  return Card(
                    margin: const EdgeInsets.only(top: 10),
                    child: ExpansionTile(
                      initiallyExpanded: true,
                      title: Text(
                        chapter['title'] as String,
                        style: const TextStyle(fontWeight: FontWeight.w700),
                      ),
                      children: lessons
                          .map((lessonValue) {
                            final lesson = lessonValue as Map<String, dynamic>;
                            final lessonId = lesson['id'] as int;
                            final isCompleted = lesson['isCompleted'] as bool;
                            final isLocked = lesson['isLocked'] as bool;
                            final summary = lesson['summary'] as String?;
                            return ListTile(
                              enabled: !isLocked,
                              onTap: isLocked
                                  ? null
                                  : () => _openLesson(lesson),
                              leading: Icon(
                                isCompleted
                                    ? Icons.check_circle_rounded
                                    : isLocked
                                    ? Icons.lock_outline_rounded
                                    : Icons.play_circle_outline_rounded,
                                color: isCompleted
                                    ? const Color(0xFF168A5B)
                                    : isLocked
                                    ? const Color(0xFF94A3B8)
                                    : const Color(0xFF1757B8),
                              ),
                              title: Text(lesson['title'] as String),
                              subtitle: summary == null || summary.isEmpty
                                  ? null
                                  : Text(
                                      summary,
                                      maxLines: 2,
                                      overflow: TextOverflow.ellipsis,
                                    ),
                              trailing: isLocked
                                  ? null
                                  : TextButton(
                                      onPressed: isCompleted
                                          ? null
                                          : () => _completeLesson(lessonId),
                                      child: Text(
                                        isCompleted ? 'Đã học' : 'Hoàn thành',
                                      ),
                                    ),
                            );
                          })
                          .toList(growable: false),
                    ),
                  );
                }),
            ],
          );
        },
      ),
    );
  }
}

class _LessonPlayerSheet extends StatefulWidget {
  const _LessonPlayerSheet({
    required this.courseId,
    required this.lessonId,
    required this.accessToken,
    required this.title,
    required this.videoUrl,
  });

  final int courseId;
  final int lessonId;
  final String accessToken;
  final String title;
  final String? videoUrl;

  @override
  State<_LessonPlayerSheet> createState() => _LessonPlayerSheetState();
}

class _LessonPlayerSheetState extends State<_LessonPlayerSheet> {
  VideoPlayerController? _controller;
  bool _loading = true;
  String? _error;
  double _volume = 1;
  double _speed = 1;
  bool _timelineDragging = false;
  double _timelineValue = 0;

  @override
  void initState() {
    super.initState();
    _initializePlayer();
  }

  Future<void> _initializePlayer() async {
    final videoUrl = widget.videoUrl?.trim();
    if (videoUrl != null &&
        (videoUrl.startsWith('http://') || videoUrl.startsWith('https://'))) {
      final isYouTube =
          videoUrl.contains('youtube.com') || videoUrl.contains('youtu.be');
      if (isYouTube) {
        setState(() {
          _loading = false;
          _error = 'Đã mở video YouTube trong trình duyệt.';
        });
        await launchUrl(
          Uri.parse(videoUrl),
          mode: LaunchMode.externalApplication,
        );
        return;
      }
    }

    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null) {
      setState(() {
        _loading = false;
        _error = 'API mobile chưa được cấu hình.';
      });
      return;
    }

    late Uri playerUri;
    if (videoUrl != null &&
        (videoUrl.startsWith('/protected-videos/') ||
            videoUrl.startsWith('/uploads/khoahoc/videos/'))) {
      playerUri = baseUri.resolve(
        '/api/mobile/courses/${widget.courseId}/lessons/${widget.lessonId}/video',
      );
    } else if (videoUrl != null &&
        (videoUrl.startsWith('http://') || videoUrl.startsWith('https://')) &&
        (videoUrl.endsWith('.mp4') ||
            videoUrl.endsWith('.webm') ||
            videoUrl.endsWith('.ogv'))) {
      playerUri = Uri.parse(videoUrl);
    } else {
      playerUri = baseUri.resolve(
        '/api/mobile/courses/${widget.courseId}/lessons/${widget.lessonId}/video',
      );
    }

    final controller = VideoPlayerController.networkUrl(
      playerUri,
      httpHeaders: {
        'Authorization': 'Bearer ${widget.accessToken}',
        'Accept': 'video/mp4, video/webm, video/ogg',
      },
    );
    _controller = controller;
    try {
      await controller.initialize();
      await controller.setLooping(false);
      await controller.setVolume(_volume);
      await controller.setPlaybackSpeed(_speed);
      controller.addListener(_playerListener);
      if (!mounted) return;
      setState(() => _loading = false);
    } catch (_) {
      if (!mounted) return;
      setState(() {
        _loading = false;
        _error =
            'Không phát được video. Kiểm tra định dạng hoặc đường dẫn video.';
      });
    }
  }

  void _playerListener() {
    if (!mounted || _timelineDragging) return;
    final duration = _controller?.value.duration;
    if (duration == null || duration.inMilliseconds <= 0) return;
    setState(() {
      _timelineValue =
          (_controller!.value.position.inMilliseconds / duration.inMilliseconds)
              .clamp(0.0, 1.0);
    });
  }

  void _seekBy(int seconds) {
    final controller = _controller;
    if (controller == null) return;
    if (!controller.value.isInitialized ||
        controller.value.duration.inMilliseconds <= 0) {
      return;
    }
    var position = controller.value.position + Duration(seconds: seconds);
    if (position < Duration.zero) position = Duration.zero;
    final duration = controller.value.duration;
    if (duration > Duration.zero && position > duration) position = duration;
    controller.seekTo(position);
  }

  void _stopVideo() {
    final controller = _controller;
    if (controller == null) return;
    controller.pause();
    controller.seekTo(Duration.zero);
  }

  void _seekToRatio(double ratio) {
    final controller = _controller;
    if (controller == null) return;
    if (!controller.value.isInitialized ||
        controller.value.duration.inMilliseconds <= 0) {
      return;
    }
    final duration = controller.value.duration;
    if (duration <= Duration.zero) return;
    controller.seekTo(duration * ratio);
  }

  String _formatDuration(Duration duration) {
    final totalSeconds = duration.inSeconds;
    if (totalSeconds <= 0) return '0:00';
    final minutes = totalSeconds ~/ 60;
    final seconds = (totalSeconds % 60).toString().padLeft(2, '0');
    return '$minutes:$seconds';
  }

  Future<void> _setVolume(double volume) async {
    setState(() => _volume = volume);
    await _controller?.setVolume(volume);
  }

  Future<void> _setSpeed(double speed) async {
    setState(() => _speed = speed);
    await _controller?.setPlaybackSpeed(speed);
  }

  Future<void> _toggleFullscreen() async {
    await Navigator.of(context).push(
      MaterialPageRoute<void>(
        fullscreenDialog: true,
        builder: (_) => _LandscapeLessonPlayer(
          courseId: widget.courseId,
          lessonId: widget.lessonId,
          accessToken: widget.accessToken,
          title: widget.title,
          videoUrl: widget.videoUrl,
        ),
      ),
    );
  }

  @override
  void dispose() {
    _controller?.removeListener(_playerListener);
    _controller?.dispose();
    SystemChrome.setPreferredOrientations([
      DeviceOrientation.portraitUp,
      DeviceOrientation.portraitDown,
    ]);
    SystemChrome.setEnabledSystemUIMode(SystemUiMode.edgeToEdge);
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 16),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(
              widget.title,
              style: const TextStyle(fontSize: 17, fontWeight: FontWeight.w700),
            ),
            const SizedBox(height: 12),
            if (_loading)
              const SizedBox(
                height: 220,
                child: Center(child: CircularProgressIndicator()),
              )
            else if (_error != null)
              SizedBox(
                height: 220,
                child: Center(
                  child: Text(_error!, textAlign: TextAlign.center),
                ),
              )
            else if (_controller != null)
              AspectRatio(
                aspectRatio: _controller!.value.aspectRatio,
                child: VideoPlayer(_controller!),
              ),
            if (_controller != null && !_loading)
              Padding(
                padding: const EdgeInsets.only(top: 8),
                child: Row(
                  children: [
                    Text(
                      _formatDuration(_controller!.value.position),
                      style: const TextStyle(fontSize: 12),
                    ),
                    Expanded(
                      child: Slider(
                        value: _timelineDragging
                            ? _timelineValue
                            : _controller!.value.duration.inMilliseconds == 0
                            ? 0
                            : (_controller!.value.position.inMilliseconds /
                                      _controller!
                                          .value
                                          .duration
                                          .inMilliseconds)
                                  .clamp(0.0, 1.0),
                        onChangeStart: (_) {
                          setState(() => _timelineDragging = true);
                        },
                        onChanged: (value) {
                          setState(() => _timelineValue = value);
                        },
                        onChangeEnd: (value) {
                          _timelineDragging = false;
                          _seekToRatio(value);
                        },
                        activeColor: const Color(0xFFFFC107),
                      ),
                    ),
                    Text(
                      _controller!.value.duration.inMilliseconds > 0
                          ? _formatDuration(_controller!.value.duration)
                          : '--:--',
                      style: const TextStyle(fontSize: 12),
                    ),
                  ],
                ),
              ),
            if (_controller != null && !_loading)
              Column(
                children: [
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                    children: [
                      IconButton(
                        tooltip: 'Lùi 10 giây',
                        onPressed: () => _seekBy(-10),
                        icon: const Icon(Icons.replay_10_rounded),
                      ),
                      IconButton(
                        tooltip: _controller!.value.isPlaying
                            ? 'Tạm dừng'
                            : 'Phát',
                        onPressed: () {
                          if (_controller!.value.isPlaying) {
                            _controller!.pause();
                          } else {
                            _controller!.play();
                          }
                        },
                        icon: Icon(
                          _controller!.value.isPlaying
                              ? Icons.pause_circle_filled_rounded
                              : Icons.play_circle_filled_rounded,
                        ),
                        iconSize: 42,
                      ),
                      IconButton(
                        tooltip: 'Tua 10 giây',
                        onPressed: () => _seekBy(10),
                        icon: const Icon(Icons.forward_10_rounded),
                      ),
                      IconButton(
                        tooltip: 'Dừng và về đầu',
                        onPressed: _stopVideo,
                        icon: const Icon(Icons.stop_circle_rounded),
                      ),
                      IconButton(
                        tooltip: 'Toàn màn hình',
                        onPressed: _toggleFullscreen,
                        icon: const Icon(Icons.fullscreen_rounded),
                      ),
                    ],
                  ),
                  Row(
                    children: [
                      const Icon(Icons.volume_up_rounded, size: 20),
                      Expanded(
                        child: Slider(
                          value: _volume,
                          min: 0,
                          max: 1,
                          divisions: 20,
                          onChanged: _setVolume,
                        ),
                      ),
                      PopupMenuButton<double>(
                        tooltip: 'Tốc độ phát',
                        onSelected: _setSpeed,
                        itemBuilder: (_) => const [
                          PopupMenuItem(value: 0.5, child: Text('0.5x')),
                          PopupMenuItem(value: 0.75, child: Text('0.75x')),
                          PopupMenuItem(value: 1.0, child: Text('1x')),
                          PopupMenuItem(value: 1.25, child: Text('1.25x')),
                          PopupMenuItem(value: 1.5, child: Text('1.5x')),
                          PopupMenuItem(value: 2.0, child: Text('2x')),
                        ],
                        child: Padding(
                          padding: const EdgeInsets.symmetric(horizontal: 8),
                          child: Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              const Icon(Icons.speed_rounded, size: 20),
                              const SizedBox(width: 4),
                              Text('${_speed}x'),
                            ],
                          ),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
          ],
        ),
      ),
    );
  }
}
