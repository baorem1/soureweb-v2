import 'package:material_ui/material_ui.dart';

import '../../../auth/presentation/pages/auth_page.dart';

const _homeBlue = Color(0xFF1757B8);
const _homeInk = Color(0xFF172B4D);
const _homeMuted = Color(0xFF64748B);

class HomePage extends StatelessWidget {
  const HomePage({
    required this.fullName,
    required this.accessToken,
    super.key,
  });

  final String fullName;
  final String accessToken;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text(
          'SpaceX-VN Academy',
          style: TextStyle(fontWeight: FontWeight.w700),
        ),
        actions: [
          IconButton(
            tooltip: 'Đăng xuất',
            onPressed: () {
              Navigator.of(context).pushAndRemoveUntil(
                MaterialPageRoute<void>(builder: (_) => const AuthPage()),
                (_) => false,
              );
            },
            icon: const Icon(Icons.logout_rounded),
          ),
        ],
      ),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.fromLTRB(20, 12, 20, 28),
          children: [
            Text(
              'Xin chào, $fullName 👋',
              style: const TextStyle(
                color: _homeInk,
                fontSize: 24,
                fontWeight: FontWeight.w800,
              ),
            ),
            const SizedBox(height: 6),
            const Text(
              'Sẵn sàng tiếp tục hành trình học tập của bạn?',
              style: TextStyle(color: _homeMuted, fontSize: 14),
            ),
            const SizedBox(height: 22),
            Container(
              padding: const EdgeInsets.all(22),
              decoration: BoxDecoration(
                gradient: const LinearGradient(
                  colors: [_homeBlue, Color(0xFF2688D8)],
                  begin: Alignment.topLeft,
                  end: Alignment.bottomRight,
                ),
                borderRadius: BorderRadius.circular(22),
              ),
              child: const Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Icon(
                    Icons.auto_stories_rounded,
                    color: Colors.white,
                    size: 32,
                  ),
                  SizedBox(height: 18),
                  Text(
                    'Học trực tuyến theo lộ trình',
                    style: TextStyle(
                      color: Colors.white,
                      fontSize: 20,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                  SizedBox(height: 8),
                  Text(
                    'Khám phá khóa học, học từng bài và theo dõi tiến độ của bạn.',
                    style: TextStyle(color: Colors.white, height: 1.4),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 26),
            const Text(
              'Bắt đầu học',
              style: TextStyle(
                color: _homeInk,
                fontSize: 19,
                fontWeight: FontWeight.w700,
              ),
            ),
            const SizedBox(height: 12),
            _HomeActionTile(
              icon: Icons.search_rounded,
              title: 'Khám phá khóa học',
              subtitle: 'Tìm khóa học phù hợp với bạn',
              onTap: () => _showComingSoon(context),
            ),
            const SizedBox(height: 10),
            _HomeActionTile(
              icon: Icons.play_lesson_outlined,
              title: 'Khóa học của tôi',
              subtitle: 'Tiếp tục các khóa học đã đăng ký',
              onTap: () => _showComingSoon(context),
            ),
            const SizedBox(height: 10),
            _HomeActionTile(
              icon: Icons.bar_chart_rounded,
              title: 'Tiến độ học tập',
              subtitle: 'Theo dõi bài học đã hoàn thành',
              onTap: () => _showComingSoon(context),
            ),
          ],
        ),
      ),
    );
  }

  static void _showComingSoon(BuildContext context) {
    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(content: Text('Chức năng này sẽ được bổ sung tiếp theo.')),
    );
  }
}

class _HomeActionTile extends StatelessWidget {
  const _HomeActionTile({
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
    return Material(
      color: Colors.white,
      borderRadius: BorderRadius.circular(16),
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(16),
        child: Padding(
          padding: const EdgeInsets.all(15),
          child: Row(
            children: [
              Container(
                width: 46,
                height: 46,
                decoration: BoxDecoration(
                  color: const Color(0xFFEAF1FF),
                  borderRadius: BorderRadius.circular(13),
                ),
                child: Icon(icon, color: _homeBlue),
              ),
              const SizedBox(width: 14),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      title,
                      style: const TextStyle(
                        color: _homeInk,
                        fontWeight: FontWeight.w700,
                      ),
                    ),
                    const SizedBox(height: 4),
                    Text(
                      subtitle,
                      style: const TextStyle(color: _homeMuted, fontSize: 12),
                    ),
                  ],
                ),
              ),
              const Icon(Icons.chevron_right_rounded, color: _homeMuted),
            ],
          ),
        ),
      ),
    );
  }
}
