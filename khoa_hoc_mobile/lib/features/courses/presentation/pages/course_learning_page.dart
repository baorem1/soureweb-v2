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
    required this.controller,
    required this.title,
    required this.volume,
    required this.speed,
    required this.onSeek,
    required this.onTogglePlayback,
    required this.onVolumeChanged,
    required this.onSpeedChanged,
  });

  final VideoPlayerController controller;
  final String title;
  final double volume;
  final double speed;
  final Future<void> Function(Duration position) onSeek;
  final Future<void> Function() onTogglePlayback;
  final Future<void> Function(double volume) onVolumeChanged;
  final Future<void> Function(double speed) onSpeedChanged;

  @override
  State<_LandscapeLessonPlayer> createState() => _LandscapeLessonPlayerState();
}

class _LandscapeLessonPlayerState extends State<_LandscapeLessonPlayer> {
  VideoPlayerController get _controller => widget.controller;
  late double _volume = widget.volume;
  late double _speed = widget.speed;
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
    if (!mounted) return;
    _controller.addListener(_listener);
  }

  void _listener() {
    if (!mounted || _timelineDragging) return;
    final duration = _controller.value.duration;
    if (duration.inMilliseconds <= 0) return;
    setState(() {
      _timelineValue =
          (_controller.value.position.inMilliseconds / duration.inMilliseconds)
              .clamp(0.0, 1.0);
    });
  }

  Future<void> _seekBy(int seconds) async {
    if (!_controller.value.isInitialized ||
        _controller.value.duration.inMilliseconds <= 0) {
      return;
    }
    var position = _controller.value.position + Duration(seconds: seconds);
    if (position < Duration.zero) position = Duration.zero;
    final duration = _controller.value.duration;
    if (duration > Duration.zero && position > duration) position = duration;
    await widget.onSeek(position);
  }

  Future<void> _seekToRatio(double ratio) async {
    if (!_controller.value.isInitialized ||
        _controller.value.duration.inMilliseconds <= 0) {
      return;
    }
    final duration = _controller.value.duration;
    if (duration <= Duration.zero) return;
    await widget.onSeek(duration * ratio);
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
    _controller.removeListener(_listener);
    SystemChrome.setEnabledSystemUIMode(SystemUiMode.edgeToEdge);
    SystemChrome.setPreferredOrientations([
      DeviceOrientation.portraitUp,
      DeviceOrientation.portraitDown,
    ]);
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
              Center(
                child: AspectRatio(
                  aspectRatio: controller.value.aspectRatio,
                  child: VideoPlayer(controller),
                ),
              ),
              if (!controller.value.isPlaying && !controller.value.hasError)
                Center(
                  child: IconButton.filled(
                    tooltip: 'Phát video',
                    onPressed: widget.onTogglePlayback,
                    style: IconButton.styleFrom(
                      backgroundColor: Colors.black54,
                      foregroundColor: Colors.white,
                    ),
                    iconSize: 46,
                    icon: const Icon(Icons.play_arrow_rounded),
                  ),
                ),
              if (controller.value.isBuffering)
                const Center(
                  child: CircularProgressIndicator(color: Colors.white),
                ),
              if (controller.value.hasError)
                const Center(
                  child: Padding(
                    padding: EdgeInsets.all(24),
                    child: Text(
                      'Video gặp sự cố. Hãy kiểm tra kết nối rồi thử lại.',
                      textAlign: TextAlign.center,
                      style: TextStyle(color: Colors.white),
                    ),
                  ),
                ),
              Positioned(
                left: 16,
                top: 8,
                child: Row(
                  children: [
                    IconButton(
                      tooltip: 'Thoát toàn màn hình',
                      onPressed: _exit,
                      icon: const Icon(
                        Icons.arrow_back_rounded,
                        color: Colors.white,
                      ),
                    ),
                    const SizedBox(width: 8),
                    Text(
                      widget.title,
                      style: const TextStyle(
                        color: Colors.white,
                        fontWeight: FontWeight.w700,
                      ),
                    ),
                  ],
                ),
              ),
              if (controller.value.isInitialized)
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
                              onPressed: widget.onTogglePlayback,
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
                                final volume = _volume == 0 ? 1.0 : 0.0;
                                setState(() => _volume = volume);
                                widget.onVolumeChanged(volume);
                              },
                              tooltip: _volume == 0 ? 'Bật tiếng' : 'Tắt tiếng',
                              icon: Icon(
                                _volume == 0
                                    ? Icons.volume_off_rounded
                                    : Icons.volume_up_rounded,
                                color: Colors.white,
                              ),
                            ),
                            PopupMenuButton<double>(
                              onSelected: (value) {
                                setState(() => _speed = value);
                                widget.onSpeedChanged(value);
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
      builder: (_) => FractionallySizedBox(
        heightFactor: 0.94,
        child: _LessonPlayerSheet(
          courseId: widget.courseId,
          lessonId: lesson['id'] as int,
          accessToken: widget.accessToken,
          courseTitle: widget.courseTitle,
          title: lesson['title'] as String,
          summary: lesson['summary'] as String? ?? '',
          videoUrl: lesson['videoUrl'] as String?,
        ),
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
          final isOwned = learning['isOwned'] as bool;
          final chapters = learning['chapters'];
          final progress = learning['progressPercent'] as int;
          return ListView(
            padding: const EdgeInsets.all(16),
            children: [
              if (!isOwned)
                const Card(
                  color: Color(0xFFFFF6E5),
                  child: Padding(
                    padding: EdgeInsets.all(14),
                    child: Text(
                      'Bạn đang xem bài học thử miễn phí. Đăng ký khóa học để mở toàn bộ nội dung và lưu tiến độ.',
                      style: TextStyle(color: Color(0xFF795300)),
                    ),
                  ),
                ),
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
                              trailing: isLocked || !isOwned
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
    required this.courseTitle,
    required this.title,
    required this.summary,
    required this.videoUrl,
  });

  final int courseId;
  final int lessonId;
  final String accessToken;
  final String courseTitle;
  final String title;
  final String summary;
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
  bool _buffering = false;
  bool _timelineDragging = false;
  double _timelineValue = 0;
  bool _seekInProgress = false;
  Duration? _queuedSeek;
  DateTime _lastProgressUpdate = DateTime.fromMillisecondsSinceEpoch(0);

  @override
  void initState() {
    super.initState();
    _initializePlayer();
  }

  Future<void> _initializePlayer() async {
    final videoUrl = widget.videoUrl?.trim();
    final parsedVideoUri = videoUrl == null ? null : Uri.tryParse(videoUrl);
    final isHttpVideo =
        parsedVideoUri?.scheme == 'http' || parsedVideoUri?.scheme == 'https';
    final host = parsedVideoUri?.host.toLowerCase() ?? '';
    final isYouTube =
        host == 'youtube.com' ||
        host.endsWith('.youtube.com') ||
        host == 'youtu.be' ||
        host.endsWith('.youtu.be');

    if (isHttpVideo && isYouTube) {
      try {
        final launched = await launchUrl(
          parsedVideoUri!,
          mode: LaunchMode.externalApplication,
        );
        if (!mounted) return;
        setState(() {
          _loading = false;
          _error = launched
              ? 'Video YouTube đã được mở bên ngoài ứng dụng.'
              : 'Không mở được video YouTube. Hãy thử lại.';
        });
      } catch (error) {
        debugPrint('Opening external video failed: $error');
        if (mounted) {
          setState(() {
            _loading = false;
            _error = 'Không mở được video YouTube. Hãy thử lại.';
          });
        }
      }
      return;
    }

    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null || baseUri.scheme != 'https' || baseUri.host.isEmpty) {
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
    } else if (isHttpVideo &&
        parsedVideoUri != null &&
        _isSupportedVideoPath(parsedVideoUri.path)) {
      playerUri = parsedVideoUri;
    } else {
      playerUri = baseUri.resolve(
        '/api/mobile/courses/${widget.courseId}/lessons/${widget.lessonId}/video',
      );
    }

    final requestHeaders = <String, String>{
      'Accept': 'video/mp4, video/webm, video/ogg',
    };
    if (playerUri.origin == baseUri.origin) {
      requestHeaders['Authorization'] = 'Bearer ${widget.accessToken}';
    }

    final controller = VideoPlayerController.networkUrl(
      playerUri,
      httpHeaders: requestHeaders,
    );
    _controller = controller;
    try {
      await controller.initialize();
      await controller.setLooping(false);
      await controller.setVolume(_volume);
      await controller.setPlaybackSpeed(_speed);
      controller.addListener(_playerListener);
      _buffering = controller.value.isBuffering;
      if (!mounted) return;
      setState(() => _loading = false);
      await controller.play();
    } catch (error) {
      debugPrint('Video initialization failed: $error');
      if (!mounted) return;
      setState(() {
        _loading = false;
        _error =
            controller.value.errorDescription ??
            'Không phát được video. Hãy kiểm tra kết nối và thử lại.';
      });
    }
  }

  bool _isSupportedVideoPath(String path) {
    final lowerPath = path.toLowerCase();
    return lowerPath.endsWith('.mp4') ||
        lowerPath.endsWith('.webm') ||
        lowerPath.endsWith('.ogv') ||
        lowerPath.endsWith('.m3u8') ||
        lowerPath.endsWith('.mpd');
  }

  void _playerListener() {
    if (!mounted) return;
    final controller = _controller;
    if (controller == null) return;
    final value = controller.value;
    if (value.hasError) {
      if (_error == null) {
        setState(() {
          _error = 'Video bị gián đoạn. Hãy kiểm tra kết nối rồi thử lại.';
        });
      }
      return;
    }
    final now = DateTime.now();
    if (now.difference(_lastProgressUpdate) <
            const Duration(milliseconds: 220) &&
        value.isBuffering == _buffering) {
      return;
    }
    _lastProgressUpdate = now;
    if (_timelineDragging) {
      if (value.isBuffering != _buffering) {
        setState(() => _buffering = value.isBuffering);
      }
      return;
    }
    final duration = value.duration;
    if (duration.inMilliseconds <= 0) return;
    setState(() {
      _buffering = value.isBuffering;
      _timelineValue = (value.position.inMilliseconds / duration.inMilliseconds)
          .clamp(0.0, 1.0);
    });
  }

  Future<void> _seekBy(int seconds) async {
    final controller = _controller;
    if (controller == null) return;
    if (!controller.value.isInitialized ||
        controller.value.duration.inMilliseconds <= 0) {
      return;
    }
    final position =
        (_queuedSeek ?? controller.value.position) + Duration(seconds: seconds);
    await _seekTo(position);
  }

  Future<void> _seekTo(Duration requestedPosition) async {
    final controller = _controller;
    if (controller == null ||
        !controller.value.isInitialized ||
        controller.value.duration <= Duration.zero) {
      return;
    }

    var clampedPosition = requestedPosition;
    if (clampedPosition < Duration.zero) clampedPosition = Duration.zero;
    if (clampedPosition > controller.value.duration) {
      clampedPosition = controller.value.duration;
    }
    _queuedSeek = clampedPosition;
    if (_seekInProgress) return;

    _seekInProgress = true;
    final resumePlayback = controller.value.isPlaying;
    try {
      if (resumePlayback) await controller.pause();
      while (_queuedSeek != null && mounted) {
        final position = _queuedSeek!;
        _queuedSeek = null;
        await controller.seekTo(position);
      }
      if (resumePlayback && mounted && !controller.value.isPlaying) {
        await controller.play();
      }
    } catch (error) {
      debugPrint('Video seek failed: $error');
      if (mounted) {
        setState(() {
          _error = 'Không tua được video. Hãy thử lại sau giây lát.';
        });
      }
    } finally {
      _seekInProgress = false;
    }
  }

  Future<void> _retryPlayback() async {
    _controller?.removeListener(_playerListener);
    await _controller?.dispose();
    if (!mounted) return;
    setState(() {
      _controller = null;
      _error = null;
      _loading = true;
      _queuedSeek = null;
      _seekInProgress = false;
    });
    await _initializePlayer();
  }

  Future<void> _seekToRatio(double ratio) async {
    final controller = _controller;
    if (controller == null) return;
    if (!controller.value.isInitialized ||
        controller.value.duration.inMilliseconds <= 0) {
      return;
    }
    final duration = controller.value.duration;
    if (duration <= Duration.zero) return;
    await _seekTo(duration * ratio);
  }

  Future<void> _togglePlayback() async {
    final controller = _controller;
    if (controller == null || !controller.value.isInitialized) return;
    try {
      if (controller.value.isPlaying) {
        await controller.pause();
      } else {
        if (controller.value.position >= controller.value.duration) {
          await _seekTo(Duration.zero);
        }
        await controller.play();
      }
    } catch (error) {
      debugPrint('Video playback toggle failed: $error');
      if (mounted) {
        setState(() {
          _error = 'Không thể tiếp tục phát video. Hãy thử tải lại bài học.';
        });
      }
    }
  }

  String _formatDuration(Duration duration) {
    final totalSeconds = duration.inSeconds;
    if (totalSeconds <= 0) return '0:00';
    final minutes = totalSeconds ~/ 60;
    final seconds = (totalSeconds % 60).toString().padLeft(2, '0');
    return '$minutes:$seconds';
  }

  Future<void> _setVolume(double volume) async {
    final controller = _controller;
    if (controller == null) return;
    try {
      await controller.setVolume(volume);
      if (mounted) setState(() => _volume = volume);
    } catch (error) {
      debugPrint('Video volume update failed: $error');
      if (mounted) {
        setState(() => _error = 'Không thay đổi được âm lượng video.');
      }
    }
  }

  Future<void> _setSpeed(double speed) async {
    final controller = _controller;
    if (controller == null) return;
    try {
      await controller.setPlaybackSpeed(speed);
      if (mounted) setState(() => _speed = speed);
    } catch (error) {
      debugPrint('Video speed update failed: $error');
      if (mounted) {
        setState(() => _error = 'Không thay đổi được tốc độ phát video.');
      }
    }
  }

  Future<void> _toggleFullscreen() async {
    final controller = _controller;
    if (controller == null) return;
    await Navigator.of(context).push(
      MaterialPageRoute<void>(
        fullscreenDialog: true,
        builder: (_) => _LandscapeLessonPlayer(
          controller: controller,
          title: widget.title,
          volume: _volume,
          speed: _speed,
          onSeek: _seekTo,
          onTogglePlayback: _togglePlayback,
          onVolumeChanged: _setVolume,
          onSpeedChanged: _setSpeed,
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
    final controller = _controller;
    return SafeArea(
      child: Material(
        color: const Color(0xFFF4F6FA),
        child: Padding(
          padding: const EdgeInsets.fromLTRB(18, 12, 18, 12),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Center(
                child: Container(
                  width: 38,
                  height: 4,
                  decoration: BoxDecoration(
                    color: const Color(0xFFCBD5E1),
                    borderRadius: BorderRadius.circular(8),
                  ),
                ),
              ),
              const SizedBox(height: 12),
              Row(
                children: [
                  const Icon(
                    Icons.play_circle_fill_rounded,
                    color: Color(0xFF1757B8),
                  ),
                  const SizedBox(width: 10),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          widget.courseTitle,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(
                            color: Color(0xFF64748B),
                            fontSize: 12,
                          ),
                        ),
                        Text(
                          widget.title,
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(
                            color: Color(0xFF172B4D),
                            fontSize: 16,
                            fontWeight: FontWeight.w800,
                          ),
                        ),
                      ],
                    ),
                  ),
                  IconButton(
                    tooltip: 'Đóng trình phát',
                    onPressed: () => Navigator.of(context).pop(),
                    icon: const Icon(Icons.keyboard_arrow_down_rounded),
                  ),
                ],
              ),
              const SizedBox(height: 12),
              if (_loading)
                AspectRatio(
                  aspectRatio: 16 / 9,
                  child: Container(
                    decoration: BoxDecoration(
                      color: Colors.black,
                      borderRadius: BorderRadius.circular(16),
                    ),
                    child: const Center(child: CircularProgressIndicator()),
                  ),
                )
              else if (_error != null)
                _buildPlaybackError()
              else if (controller != null)
                _buildVideo(controller),
              if (controller != null && !_loading && _error == null) ...[
                const SizedBox(height: 8),
                Row(
                  children: [
                    Text(
                      _formatDuration(controller.value.position),
                      style: const TextStyle(
                        color: Color(0xFF475569),
                        fontSize: 12,
                        fontFeatures: [FontFeature.tabularFigures()],
                      ),
                    ),
                    Expanded(
                      child: SliderTheme(
                        data: SliderTheme.of(context).copyWith(
                          trackHeight: 3,
                          activeTrackColor: const Color(0xFF1757B8),
                          inactiveTrackColor: const Color(0xFFD8E0EA),
                          thumbColor: const Color(0xFF1757B8),
                          overlayColor: const Color(0x221757B8),
                          thumbShape: const RoundSliderThumbShape(
                            enabledThumbRadius: 6,
                          ),
                        ),
                        child: Slider(
                          value: _timelineDragging
                              ? _timelineValue
                              : controller.value.duration.inMilliseconds == 0
                              ? 0
                              : (controller.value.position.inMilliseconds /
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
                            setState(() => _timelineDragging = false);
                            _seekToRatio(value);
                          },
                        ),
                      ),
                    ),
                    Text(
                      controller.value.duration.inMilliseconds > 0
                          ? _formatDuration(controller.value.duration)
                          : '--:--',
                      style: const TextStyle(
                        color: Color(0xFF475569),
                        fontSize: 12,
                        fontFeatures: [FontFeature.tabularFigures()],
                      ),
                    ),
                  ],
                ),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                  children: [
                    IconButton(
                      tooltip: 'Lùi 10 giây',
                      onPressed: () => _seekBy(-10),
                      icon: const Icon(Icons.replay_10_rounded),
                    ),
                    IconButton.filled(
                      tooltip: controller.value.isPlaying ? 'Tạm dừng' : 'Phát',
                      onPressed: _togglePlayback,
                      style: IconButton.styleFrom(
                        backgroundColor: const Color(0xFF1757B8),
                        foregroundColor: Colors.white,
                      ),
                      iconSize: 32,
                      icon: Icon(
                        controller.value.isPlaying
                            ? Icons.pause_rounded
                            : Icons.play_arrow_rounded,
                      ),
                    ),
                    IconButton(
                      tooltip: 'Tua 10 giây',
                      onPressed: () => _seekBy(10),
                      icon: const Icon(Icons.forward_10_rounded),
                    ),
                    IconButton(
                      tooltip: 'Toàn màn hình',
                      onPressed: _toggleFullscreen,
                      icon: const Icon(Icons.fullscreen_rounded),
                    ),
                  ],
                ),
                Card(
                  margin: EdgeInsets.zero,
                  elevation: 0,
                  color: Colors.white,
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(14),
                  ),
                  child: Padding(
                    padding: const EdgeInsets.symmetric(
                      horizontal: 12,
                      vertical: 4,
                    ),
                    child: Row(
                      children: [
                        IconButton(
                          tooltip: _volume == 0 ? 'Bật tiếng' : 'Tắt tiếng',
                          onPressed: () => _setVolume(_volume == 0 ? 1 : 0),
                          icon: Icon(
                            _volume == 0
                                ? Icons.volume_off_rounded
                                : Icons.volume_up_rounded,
                            color: const Color(0xFF475569),
                          ),
                        ),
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
                                const Icon(
                                  Icons.speed_rounded,
                                  color: Color(0xFF475569),
                                  size: 20,
                                ),
                                const SizedBox(width: 4),
                                Text(
                                  '${_speed}x',
                                  style: const TextStyle(
                                    color: Color(0xFF172B4D),
                                    fontWeight: FontWeight.w700,
                                  ),
                                ),
                              ],
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ],
              const SizedBox(height: 12),
              Expanded(
                child: SingleChildScrollView(
                  child: Container(
                    width: double.infinity,
                    padding: const EdgeInsets.all(14),
                    decoration: BoxDecoration(
                      color: Colors.white,
                      borderRadius: BorderRadius.circular(14),
                    ),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Text(
                          'NỘI DUNG BÀI HỌC',
                          style: TextStyle(
                            color: Color(0xFF64748B),
                            fontSize: 11,
                            fontWeight: FontWeight.w800,
                            letterSpacing: 0.8,
                          ),
                        ),
                        const SizedBox(height: 6),
                        Text(
                          widget.title,
                          style: const TextStyle(
                            color: Color(0xFF172B4D),
                            fontSize: 16,
                            fontWeight: FontWeight.w700,
                          ),
                        ),
                        if (widget.summary.trim().isNotEmpty) ...[
                          const SizedBox(height: 6),
                          Text(
                            widget.summary,
                            style: const TextStyle(
                              color: Color(0xFF64748B),
                              height: 1.4,
                            ),
                          ),
                        ],
                      ],
                    ),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildVideo(VideoPlayerController controller) {
    final ratio = controller.value.aspectRatio;
    return ClipRRect(
      borderRadius: BorderRadius.circular(16),
      child: AspectRatio(
        aspectRatio: ratio.isFinite && ratio > 0 ? ratio : 16 / 9,
        child: ColoredBox(
          color: Colors.black,
          child: Stack(
            fit: StackFit.expand,
            children: [
              VideoPlayer(controller),
              GestureDetector(
                behavior: HitTestBehavior.opaque,
                onTap: _togglePlayback,
                child: const ColoredBox(color: Colors.transparent),
              ),
              if (_buffering)
                const Center(
                  child: CircularProgressIndicator(color: Colors.white),
                ),
              if (!controller.value.isPlaying && !_buffering)
                Center(
                  child: IconButton.filled(
                    tooltip: 'Phát video',
                    onPressed: _togglePlayback,
                    style: IconButton.styleFrom(
                      backgroundColor: Colors.black54,
                      foregroundColor: Colors.white,
                    ),
                    iconSize: 54,
                    icon: const Icon(Icons.play_arrow_rounded),
                  ),
                ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildPlaybackError() {
    return AspectRatio(
      aspectRatio: 16 / 9,
      child: Container(
        padding: const EdgeInsets.all(20),
        decoration: BoxDecoration(
          color: const Color(0xFF172B4D),
          borderRadius: BorderRadius.circular(16),
        ),
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            const Icon(
              Icons.signal_wifi_connected_no_internet_4_rounded,
              color: Colors.white70,
              size: 30,
            ),
            const SizedBox(height: 8),
            Text(
              _error ?? 'Không phát được video.',
              textAlign: TextAlign.center,
              style: const TextStyle(color: Colors.white),
            ),
            const SizedBox(height: 10),
            OutlinedButton.icon(
              onPressed: _retryPlayback,
              icon: const Icon(Icons.refresh_rounded),
              label: const Text('Thử phát lại'),
              style: OutlinedButton.styleFrom(
                foregroundColor: Colors.white,
                side: const BorderSide(color: Colors.white70),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
