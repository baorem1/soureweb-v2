import 'package:material_ui/material_ui.dart';
import 'package:google_sign_in/google_sign_in.dart';

import '../../../auth/presentation/pages/auth_page.dart';
import '../../../../core/storage/auth_session_store.dart';
import '../../../courses/data/services/course_api_service.dart';
import '../../../courses/presentation/pages/course_explore_page.dart';
import '../../../courses/presentation/pages/owned_courses_page.dart';
import '../../../orders/data/services/order_api_service.dart';
import '../../../profile/data/services/profile_api_service.dart';
import '../../../profile/data/models/mobile_profile.dart';
import '../../../profile/presentation/pages/profile_page.dart';

const _homeBlue = Color(0xFF1757B8);
const _homeInk = Color(0xFF172B4D);
const _homeMuted = Color(0xFF64748B);

class HomePage extends StatefulWidget {
  const HomePage({
    required this.fullName,
    required this.accessToken,
    this.courseApiService,
    this.profileApiService,
    this.orderApiService,
    super.key,
  });

  final String fullName;
  final String accessToken;
  final CourseApiService? courseApiService;
  final ProfileApiService? profileApiService;
  final OrderApiService? orderApiService;

  @override
  State<HomePage> createState() => _HomePageState();
}

class _HomePageState extends State<HomePage> {
  late String _fullName;
  MobileProfile? _profile;
  String? _profileError;
  bool _isLoadingProfile = false;
  late final CourseApiService _courseApiService;
  late final ProfileApiService _profileApiService;
  late final OrderApiService _orderApiService;
  late final bool _ownsCourseApiService;
  late final bool _ownsProfileApiService;
  late final bool _ownsOrderApiService;

  int _selectedIndex = 0;
  Widget? _coursesTab;
  Widget? _profileTab;

  @override
  void initState() {
    super.initState();
    _fullName = widget.fullName;
    _ownsCourseApiService = widget.courseApiService == null;
    _courseApiService = widget.courseApiService ?? CourseApiService();
    _ownsProfileApiService = widget.profileApiService == null;
    _profileApiService = widget.profileApiService ?? ProfileApiService();
    _ownsOrderApiService = widget.orderApiService == null;
    _orderApiService = widget.orderApiService ?? OrderApiService();
    _loadProfile();
  }

  Future<void> _loadProfile() async {
    if (_isLoadingProfile) return;
    setState(() {
      _isLoadingProfile = true;
      _profileError = null;
    });
    try {
      final profile = await _profileApiService.getMyProfile(widget.accessToken);
      if (!mounted) return;
      setState(() {
        _profile = profile;
        _profileError = null;
        _fullName = profile.fullName;
        _isLoadingProfile = false;
      });
    } on ProfileApiException catch (error) {
      if (!mounted) return;
      setState(() {
        _profileError = error.message;
        _isLoadingProfile = false;
      });
    }
  }

  Future<void> _openMyCourses() async {
    await Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (_) => OwnedCoursesPage(
          accessToken: widget.accessToken,
          apiService: _courseApiService,
        ),
      ),
    );
    if (mounted) await _loadProfile();
  }

  @override
  void dispose() {
    if (_ownsCourseApiService) _courseApiService.close();
    if (_ownsProfileApiService) _profileApiService.close();
    if (_ownsOrderApiService) _orderApiService.close();
    super.dispose();
  }

  void _selectTab(int index) {
    if (index == 0) _loadProfile();
    setState(() {
      _selectedIndex = index;
      if (index == 1) {
        _coursesTab ??= CourseExplorePage(
          apiService: _courseApiService,
          accessToken: widget.accessToken,
          orderApiService: _orderApiService,
        );
      } else if (index == 2) {
        _profileTab ??= ProfilePage(
          accessToken: widget.accessToken,
          apiService: _profileApiService,
          orderApiService: _orderApiService,
          onLogout: _logout,
          onProfileUpdated: _onProfileUpdated,
        );
      }
    });
  }

  Future<void> _logout() async {
    await AuthSessionStore().clear();
    try {
      await GoogleSignIn.instance.signOut();
    } catch (_) {}
    if (!mounted) return;
    Navigator.of(context).pushAndRemoveUntil(
      MaterialPageRoute<void>(builder: (_) => const AuthPage()),
      (_) => false,
    );
  }

  void _onProfileUpdated(MobileProfile profile) {
    setState(() {
      _fullName = profile.fullName;
      _profileTab = null;
    });
    AuthSessionStore().save(
      accessToken: widget.accessToken,
      fullName: profile.fullName,
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: _selectedIndex == 0
          ? AppBar(
              title: const Text(
                'SpaceX-VN Academy',
                style: TextStyle(fontWeight: FontWeight.w700),
              ),
            )
          : null,
      body: IndexedStack(
        index: _selectedIndex,
        children: [
          _HomeDashboard(
            fullName: _fullName,
            profile: _profile,
            profileError: _profileError,
            isLoadingProfile: _isLoadingProfile,
            onExplore: () => _selectTab(1),
            onMyCourses: _openMyCourses,
            onRetryProfile: _loadProfile,
          ),
          _coursesTab ?? const SizedBox.shrink(),
          _profileTab ?? const SizedBox.shrink(),
        ],
      ),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _selectedIndex,
        onDestinationSelected: _selectTab,
        destinations: const [
          NavigationDestination(
            key: ValueKey('home-tab-home'),
            icon: Icon(Icons.home_outlined),
            selectedIcon: Icon(Icons.home_rounded),
            label: 'Trang chủ',
          ),
          NavigationDestination(
            key: ValueKey('home-tab-explore'),
            icon: Icon(Icons.search_rounded),
            label: 'Khám phá',
          ),
          NavigationDestination(
            key: ValueKey('home-tab-profile'),
            icon: Icon(Icons.person_outline_rounded),
            selectedIcon: Icon(Icons.person_rounded),
            label: 'Cá nhân',
          ),
        ],
      ),
    );
  }
}

class _HomeDashboard extends StatelessWidget {
  const _HomeDashboard({
    required this.fullName,
    required this.profile,
    required this.profileError,
    required this.isLoadingProfile,
    required this.onExplore,
    required this.onMyCourses,
    required this.onRetryProfile,
  });

  final String fullName;
  final MobileProfile? profile;
  final String? profileError;
  final bool isLoadingProfile;
  final VoidCallback onExplore;
  final VoidCallback onMyCourses;
  final VoidCallback onRetryProfile;

  @override
  Widget build(BuildContext context) {
    final completedLessons = profile?.completedLessons.toString() ?? '—';
    final ownedCourses = profile?.ownedCourses.toString() ?? '—';
    final levelName = profile?.levelName ?? '—';
    final levelProgress = profile?.levelProgress ?? 0;
    return SafeArea(
      child: ListView(
        padding: const EdgeInsets.fromLTRB(16, 10, 16, 28),
        children: [
          Row(
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      'Xin chào, $fullName 👋',
                      style: const TextStyle(
                        color: _homeInk,
                        fontSize: 23,
                        fontWeight: FontWeight.w800,
                      ),
                    ),
                    const SizedBox(height: 4),
                    const Text(
                      'Tiếp tục hành trình học tập hôm nay',
                      style: TextStyle(color: _homeMuted, fontSize: 13),
                    ),
                  ],
                ),
              ),
              Container(
                width: 44,
                height: 44,
                decoration: BoxDecoration(
                  color: const Color(0xFFEAF1FF),
                  borderRadius: BorderRadius.circular(14),
                ),
                child: IconButton(
                  tooltip: 'Thông báo',
                  onPressed: () {},
                  icon: const Icon(
                    Icons.notifications_none_rounded,
                    color: _homeBlue,
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 18),
          Container(
            padding: const EdgeInsets.all(18),
            decoration: BoxDecoration(
              gradient: const LinearGradient(
                colors: [Color(0xFF1757B8), Color(0xFF2688D8)],
                begin: Alignment.topLeft,
                end: Alignment.bottomRight,
              ),
              borderRadius: BorderRadius.circular(20),
              boxShadow: const [
                BoxShadow(
                  color: Color(0x251757B8),
                  blurRadius: 18,
                  offset: Offset(0, 8),
                ),
              ],
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Row(
                  children: [
                    Icon(
                      Icons.play_lesson_rounded,
                      color: Colors.white,
                      size: 28,
                    ),
                    Spacer(),
                    Text(
                      'TIẾP TỤC',
                      style: TextStyle(
                        color: Colors.white70,
                        fontSize: 11,
                        fontWeight: FontWeight.w800,
                        letterSpacing: 1,
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 14),
                const Text(
                  'Học trực tuyến theo lộ trình',
                  style: TextStyle(
                    color: Colors.white,
                    fontSize: 19,
                    fontWeight: FontWeight.w800,
                  ),
                ),
                const SizedBox(height: 6),
                Text(
                  profile == null
                      ? 'Chưa có dữ liệu tiến độ học tập'
                      : 'Đã hoàn thành $levelProgress% đến cấp độ tiếp theo',
                  style: const TextStyle(color: Colors.white70, fontSize: 13),
                ),
                const SizedBox(height: 14),
                ClipRRect(
                  borderRadius: BorderRadius.circular(99),
                  child: LinearProgressIndicator(
                    value: (levelProgress / 100).clamp(0.0, 1.0),
                    minHeight: 7,
                    backgroundColor: Colors.white24,
                    valueColor: const AlwaysStoppedAnimation<Color>(
                      Color(0xFFFFC107),
                    ),
                  ),
                ),
                const SizedBox(height: 12),
                Align(
                  alignment: Alignment.centerLeft,
                  child: OutlinedButton(
                    onPressed: onMyCourses,
                    style: OutlinedButton.styleFrom(
                      foregroundColor: Colors.white,
                      side: const BorderSide(color: Colors.white70),
                      backgroundColor: Colors.white12,
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(12),
                      ),
                    ),
                    child: const Text('Tiếp tục học'),
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: 18),
          if (profileError != null)
            Card(
              color: const Color(0xFFFFF1F0),
              child: Padding(
                padding: const EdgeInsets.all(14),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      profileError!,
                      style: const TextStyle(color: Color(0xFFB42318)),
                    ),
                    Align(
                      alignment: Alignment.centerRight,
                      child: TextButton.icon(
                        onPressed: onRetryProfile,
                        icon: const Icon(Icons.refresh_rounded),
                        label: const Text('Tải lại'),
                      ),
                    ),
                  ],
                ),
              ),
            ),
          if (profileError != null) const SizedBox(height: 10),
          Row(
            children: [
              Expanded(
                child: _StatCard(
                  icon: Icons.school_outlined,
                  iconColor: const Color(0xFF1757B8),
                  value: ownedCourses,
                  label: 'Khóa học',
                  loading: isLoadingProfile,
                ),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: _StatCard(
                  icon: Icons.check_circle_outline_rounded,
                  iconColor: const Color(0xFF168A5B),
                  value: completedLessons,
                  label: 'Bài đã học',
                  loading: isLoadingProfile,
                ),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: _StatCard(
                  icon: Icons.workspace_premium_outlined,
                  iconColor: const Color(0xFFE7A819),
                  value: levelName,
                  label: 'Cấp độ',
                  loading: isLoadingProfile,
                  compact: true,
                ),
              ),
            ],
          ),
          const SizedBox(height: 22),
          const Text(
            'Hành động nhanh',
            style: TextStyle(
              color: _homeInk,
              fontSize: 18,
              fontWeight: FontWeight.w800,
            ),
          ),
          const SizedBox(height: 10),
          Row(
            children: [
              Expanded(
                child: _QuickAction(
                  icon: Icons.explore_outlined,
                  title: 'Khám phá',
                  subtitle: 'Tìm khóa học',
                  onTap: onExplore,
                ),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: _QuickAction(
                  icon: Icons.play_lesson_outlined,
                  title: 'Khóa của tôi',
                  subtitle: 'Học tiếp',
                  onTap: onMyCourses,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

class _StatCard extends StatelessWidget {
  const _StatCard({
    required this.icon,
    required this.iconColor,
    required this.value,
    required this.label,
    required this.loading,
    this.compact = false,
  });

  final IconData icon;
  final Color iconColor;
  final String value;
  final String label;
  final bool loading;
  final bool compact;

  @override
  Widget build(BuildContext context) {
    return Card(
      elevation: 0,
      margin: EdgeInsets.zero,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: const BorderSide(color: Color(0xFFE2E8F0)),
      ),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 12),
        child: Column(
          children: [
            Icon(icon, color: iconColor, size: 22),
            const SizedBox(height: 7),
            loading
                ? const SizedBox(
                    width: 22,
                    height: 22,
                    child: CircularProgressIndicator(strokeWidth: 2),
                  )
                : Text(
                    value,
                    maxLines: compact ? 1 : 1,
                    overflow: TextOverflow.ellipsis,
                    textAlign: TextAlign.center,
                    style: TextStyle(
                      color: _homeInk,
                      fontSize: compact ? 11 : 18,
                      fontWeight: FontWeight.w800,
                    ),
                  ),
            const SizedBox(height: 3),
            Text(
              label,
              textAlign: TextAlign.center,
              style: const TextStyle(
                color: _homeMuted,
                fontSize: 10,
                fontWeight: FontWeight.w600,
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _QuickAction extends StatelessWidget {
  const _QuickAction({
    required this.icon,
    required this.title,
    required this.subtitle,
    required this.onTap,
  });

  final IconData icon;
  final String title;
  final String subtitle;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Card(
      elevation: 0,
      margin: EdgeInsets.zero,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: const BorderSide(color: Color(0xFFE2E8F0)),
      ),
      child: InkWell(
        borderRadius: BorderRadius.circular(16),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.all(14),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Container(
                width: 38,
                height: 38,
                decoration: BoxDecoration(
                  color: const Color(0xFFEAF1FF),
                  borderRadius: BorderRadius.circular(12),
                ),
                child: Icon(icon, color: _homeBlue),
              ),
              const SizedBox(height: 10),
              Text(
                title,
                style: const TextStyle(
                  color: _homeInk,
                  fontWeight: FontWeight.w800,
                ),
              ),
              const SizedBox(height: 3),
              Text(
                subtitle,
                style: const TextStyle(color: _homeMuted, fontSize: 12),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
