import 'package:material_ui/material_ui.dart';
import 'package:image_picker/image_picker.dart';

import 'dart:io';

import '../../../../core/config/app_config.dart';
import '../../../courses/presentation/pages/certificate_page.dart';
import '../../../../core/theme/theme_controller.dart';
import '../../../auth/data/services/auth_api_service.dart';
import '../../../auth/presentation/pages/auth_page.dart';
import '../../../../core/storage/auth_session_store.dart';
import '../../../orders/data/services/order_api_service.dart';
import '../../../orders/presentation/pages/order_history_page.dart';
import '../../../support/data/support_api_service.dart';
import '../../../support/presentation/pages/bug_report_page.dart';
import '../../../support/presentation/pages/support_chat_page.dart';
import '../../data/models/mobile_profile.dart';
import '../../data/services/profile_api_service.dart';

const _profileBlue = Color(0xFF1757B8);
const _profileInk = Color(0xFF172B4D);
const _profileMuted = Color(0xFF64748B);

class ProfilePage extends StatefulWidget {
  const ProfilePage({
    required this.accessToken,
    required this.onLogout,
    this.onProfileUpdated,
    this.apiService,
    this.orderApiService,
    this.supportApiService,
    super.key,
  });

  final String accessToken;
  final VoidCallback onLogout;
  final ValueChanged<MobileProfile>? onProfileUpdated;
  final ProfileApiService? apiService;
  final OrderApiService? orderApiService;
  final SupportApiService? supportApiService;

  @override
  State<ProfilePage> createState() => _ProfilePageState();
}

class _ProfilePageState extends State<ProfilePage> {
  late final ProfileApiService _apiService;
  late final bool _ownsApiService;
  late final OrderApiService _orderApiService;
  late final bool _ownsOrderApiService;
  late final SupportApiService _supportApiService;
  late final bool _ownsSupportApiService;
  late Future<MobileProfile> _profileFuture;

  @override
  void initState() {
    super.initState();
    _apiService = widget.apiService ?? ProfileApiService();
    _ownsApiService = widget.apiService == null;
    _orderApiService = widget.orderApiService ?? OrderApiService();
    _ownsOrderApiService = widget.orderApiService == null;
    _supportApiService = widget.supportApiService ?? SupportApiService();
    _ownsSupportApiService = widget.supportApiService == null;
    _profileFuture = _apiService.getMyProfile(widget.accessToken);
  }

  @override
  void dispose() {
    if (_ownsApiService) _apiService.close();
    if (_ownsOrderApiService) _orderApiService.close();
    if (_ownsSupportApiService) _supportApiService.close();
    super.dispose();
  }

  Future<void> _reload() async {
    final future = _apiService.getMyProfile(widget.accessToken);
    setState(() => _profileFuture = future);
    try {
      await future;
    } on ProfileApiException {
      // FutureBuilder renders the error and keeps the retry action visible.
    }
  }

  Future<void> _confirmLogout() async {
    final shouldLogout = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Đăng xuất?'),
        content: const Text('Bạn có chắc muốn đăng xuất khỏi tài khoản này?'),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: const Text('Ở lại'),
          ),
          TextButton(
            onPressed: () => Navigator.pop(context, true),
            child: const Text('Đăng xuất', style: TextStyle(color: Colors.red)),
          ),
        ],
      ),
    );
    if (shouldLogout == true) widget.onLogout();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Tài khoản')),
      body: FutureBuilder<MobileProfile>(
        future: _profileFuture,
        builder: (context, snapshot) {
          if (snapshot.connectionState != ConnectionState.done) {
            return const Center(child: CircularProgressIndicator());
          }
          if (snapshot.hasError) {
            return _ProfileError(
              message: snapshot.error is ProfileApiException
                  ? (snapshot.error! as ProfileApiException).message
                  : 'Không tải được thông tin tài khoản.',
              onRetry: _reload,
              onLogout: widget.onLogout,
            );
          }

          final profile = snapshot.data!;
          return RefreshIndicator(
            onRefresh: _reload,
            child: ListView(
              padding: const EdgeInsets.fromLTRB(16, 16, 16, 28),
              children: [
                _ProfileHeader(profile: profile),
                const SizedBox(height: 16),
                _AchievementCard(profile: profile),
                const SizedBox(height: 20),
                const Padding(
                  padding: EdgeInsets.only(left: 4, bottom: 8),
                  child: Text(
                    'Tài khoản của bạn',
                    style: TextStyle(
                      color: _profileInk,
                      fontSize: 17,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                ),
                _ProfileMenuItem(
                  icon: Icons.badge_outlined,
                  iconColor: const Color(0xFF64748B),
                  title: 'Hồ sơ cá nhân',
                  onTap: () => _openPage(
                    context,
                    ProfileDetailsPage(
                      profile: profile,
                      accessToken: widget.accessToken,
                      apiService: _apiService,
                      onUpdated: (updated) {
                        setState(() {
                          _profileFuture = Future.value(updated);
                        });
                        widget.onProfileUpdated?.call(updated);
                      },
                    ),
                  ),
                ),
                _ProfileMenuItem(
                  icon: Icons.route_rounded,
                  iconColor: const Color(0xFF168A5B),
                  title: 'Lộ trình & tiến độ học tập',
                  onTap: () => _openPage(
                    context,
                    LearningProgressPage(profile: profile),
                  ),
                ),
                _ProfileMenuItem(
                  icon: Icons.receipt_long_rounded,
                  iconColor: const Color(0xFFE7A819),
                  title: 'Lịch sử đơn hàng',
                  onTap: () => _openPage(
                    context,
                    OrderHistoryPage(
                      accessToken: widget.accessToken,
                      apiService: _orderApiService,
                    ),
                  ),
                ),
                _ProfileMenuItem(
                  icon: Icons.workspace_premium_rounded,
                  iconColor: const Color(0xFF17A9C6),
                  title: 'Chứng nhận của tôi',
                  onTap: () => _openPage(
                    context,
                    CertificatePage(accessToken: widget.accessToken),
                  ),
                ),
                _ProfileMenuItem(
                  icon: Icons.bug_report_outlined,
                  iconColor: const Color(0xFFE7A819),
                  title: 'Báo lỗi / Góp ý',
                  onTap: () => _openPage(
                    context,
                    BugReportPage(
                      accessToken: widget.accessToken,
                      apiService: _supportApiService,
                    ),
                  ),
                ),
                _ProfileMenuItem(
                  icon: Icons.support_agent_rounded,
                  iconColor: const Color(0xFF168A5B),
                  title: 'Chat với CSKH',
                  onTap: () => _openPage(
                    context,
                    SupportChatPage(
                      accessToken: widget.accessToken,
                      apiService: _supportApiService,
                    ),
                  ),
                ),
                _ProfileMenuItem(
                  icon: Icons.settings_outlined,
                  iconColor: const Color(0xFF64748B),
                  title: 'Cài đặt',
                  onTap: () => _openPage(
                    context,
                    SettingsPage(
                      accessToken: widget.accessToken,
                      apiService: _apiService,
                      email: profile.email,
                    ),
                  ),
                ),
                const SizedBox(height: 12),
                const Divider(height: 1),
                const SizedBox(height: 8),
                _ProfileMenuItem(
                  icon: Icons.logout_rounded,
                  iconColor: const Color(0xFFDC3545),
                  title: 'Đăng xuất',
                  titleColor: const Color(0xFFDC3545),
                  onTap: _confirmLogout,
                ),
              ],
            ),
          );
        },
      ),
    );
  }

  void _openPage(BuildContext context, Widget page) {
    Navigator.of(context).push(MaterialPageRoute<void>(builder: (_) => page));
  }
}

class _ProfileHeader extends StatelessWidget {
  const _ProfileHeader({required this.profile});

  final MobileProfile profile;

  @override
  Widget build(BuildContext context) {
    final avatarUrl = _resolveAvatarUrl(profile.avatarUrl);
    return Card(
      margin: EdgeInsets.zero,
      child: Padding(
        padding: const EdgeInsets.all(18),
        child: Row(
          children: [
            CircleAvatar(
              radius: 34,
              backgroundColor: const Color(0xFFEAF1FF),
              foregroundImage: avatarUrl == null
                  ? null
                  : NetworkImage(avatarUrl),
              onForegroundImageError: avatarUrl == null ? null : (_, _) {},
              child: Text(
                profile.fullName.isEmpty
                    ? '?'
                    : profile.fullName.characters.first.toUpperCase(),
                style: const TextStyle(
                  color: _profileBlue,
                  fontSize: 24,
                  fontWeight: FontWeight.w800,
                ),
              ),
            ),
            const SizedBox(width: 14),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    profile.fullName,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: const TextStyle(
                      color: _profileInk,
                      fontSize: 18,
                      fontWeight: FontWeight.w800,
                    ),
                  ),
                  const SizedBox(height: 4),
                  Text(
                    profile.email,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: const TextStyle(color: _profileMuted, fontSize: 13),
                  ),
                  const SizedBox(height: 8),
                  DecoratedBox(
                    decoration: BoxDecoration(
                      color: const Color(0xFFFFF3D0),
                      borderRadius: BorderRadius.circular(20),
                    ),
                    child: Padding(
                      padding: const EdgeInsets.symmetric(
                        horizontal: 10,
                        vertical: 5,
                      ),
                      child: Text(
                        profile.roleName,
                        style: const TextStyle(
                          color: Color(0xFF8A5A00),
                          fontSize: 12,
                          fontWeight: FontWeight.w700,
                        ),
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _AchievementCard extends StatelessWidget {
  const _AchievementCard({required this.profile});

  final MobileProfile profile;

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: EdgeInsets.zero,
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                const Expanded(
                  child: Text(
                    'Thành tích học tập',
                    style: TextStyle(
                      color: _profileInk,
                      fontSize: 16,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                ),
                const Icon(Icons.stars_rounded, color: Color(0xFFE7A819)),
                const SizedBox(width: 4),
                Text(
                  '${profile.levelName} · Level ${profile.level}',
                  style: const TextStyle(
                    color: _profileBlue,
                    fontSize: 12,
                    fontWeight: FontWeight.w700,
                  ),
                ),
              ],
            ),
            const SizedBox(height: 16),
            Row(
              children: [
                Expanded(
                  child: _AchievementValue(
                    value: '${profile.completedLessons}',
                    label: 'Bài học đã xong',
                    color: _profileBlue,
                  ),
                ),
                Expanded(
                  child: _AchievementValue(
                    value: '${profile.ownedCourses}',
                    label: 'Khóa học sở hữu',
                    color: const Color(0xFF168A5B),
                  ),
                ),
                Expanded(
                  child: _AchievementValue(
                    value: '${profile.level}',
                    label: 'Cấp độ hiện tại',
                    color: const Color(0xFFE7A819),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 16),
            Row(
              children: [
                const Expanded(
                  child: Text(
                    'Tiến trình lên cấp tiếp theo',
                    style: TextStyle(color: _profileMuted, fontSize: 12),
                  ),
                ),
                Text(
                  '${profile.levelProgress}%',
                  style: const TextStyle(
                    color: _profileBlue,
                    fontWeight: FontWeight.w700,
                  ),
                ),
              ],
            ),
            const SizedBox(height: 7),
            LinearProgressIndicator(
              value: profile.levelProgress.clamp(0, 100) / 100,
              minHeight: 8,
              borderRadius: BorderRadius.circular(8),
              backgroundColor: const Color(0xFFEAF1FF),
              color: _profileBlue,
            ),
          ],
        ),
      ),
    );
  }
}

class _AchievementValue extends StatelessWidget {
  const _AchievementValue({
    required this.value,
    required this.label,
    required this.color,
  });

  final String value;
  final String label;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        Text(
          value,
          style: TextStyle(
            color: color,
            fontSize: 22,
            fontWeight: FontWeight.w800,
          ),
        ),
        const SizedBox(height: 3),
        Text(
          label,
          textAlign: TextAlign.center,
          style: const TextStyle(color: _profileMuted, fontSize: 11),
        ),
      ],
    );
  }
}

class SettingsPage extends StatefulWidget {
  const SettingsPage({
    required this.accessToken,
    required this.apiService,
    required this.email,
    super.key,
  });

  final String accessToken;
  final ProfileApiService apiService;
  final String email;

  @override
  State<SettingsPage> createState() => _SettingsPageState();
}

class _SettingsPageState extends State<SettingsPage> {
  Future<void> _openPolicy() async {
    await Navigator.of(
      context,
    ).push(MaterialPageRoute<void>(builder: (_) => const CoursePolicyPage()));
  }

  Future<void> _openChangePassword() async {
    await Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (_) => ChangePasswordPage(
          accessToken: widget.accessToken,
          apiService: widget.apiService,
          email: widget.email,
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Cài đặt')),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          const Text(
            'Giao diện',
            style: TextStyle(
              color: _profileInk,
              fontSize: 17,
              fontWeight: FontWeight.w800,
            ),
          ),
          const SizedBox(height: 10),
          ValueListenableBuilder<ThemeMode>(
            valueListenable: ThemeController.notMode,
            builder: (context, mode, _) {
              final isDark = mode == ThemeMode.dark;
              return Card(
                margin: EdgeInsets.zero,
                child: SwitchListTile(
                  secondary: Icon(
                    isDark ? Icons.dark_mode_rounded : Icons.light_mode_rounded,
                    color: _profileBlue,
                  ),
                  title: Text(isDark ? 'Chế độ tối' : 'Chế độ sáng'),
                  subtitle: const Text('Thay đổi giao diện ứng dụng'),
                  value: isDark,
                  onChanged: ThemeController.setDark,
                ),
              );
            },
          ),
          const SizedBox(height: 20),
          const Text(
            'Tài khoản & pháp lý',
            style: TextStyle(
              color: _profileInk,
              fontSize: 17,
              fontWeight: FontWeight.w800,
            ),
          ),
          const SizedBox(height: 10),
          Card(
            margin: EdgeInsets.zero,
            child: Column(
              children: [
                ListTile(
                  leading: const Icon(
                    Icons.policy_outlined,
                    color: _profileBlue,
                  ),
                  title: const Text('Chính sách khóa học'),
                  subtitle: const Text(
                    'Quyền riêng tư, thanh toán và hoàn tiền',
                  ),
                  trailing: const Icon(Icons.chevron_right_rounded),
                  onTap: _openPolicy,
                ),
                const Divider(height: 1),
                ListTile(
                  leading: const Icon(
                    Icons.lock_reset_rounded,
                    color: _profileBlue,
                  ),
                  title: const Text('Đổi mật khẩu'),
                  subtitle: const Text('Kiểm tra bằng mật khẩu hiện tại'),
                  trailing: const Icon(Icons.chevron_right_rounded),
                  onTap: _openChangePassword,
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class CoursePolicyPage extends StatelessWidget {
  const CoursePolicyPage({super.key});

  @override
  Widget build(BuildContext context) {
    final sections = <Map<String, Object>>[
      {
        'title': '1. Phạm vi áp dụng',
        'body': 'Chính sách này áp dụng cho website SPACEX-VN và các dịch vụ học trực tuyến do SPACEX-VN cung cấp.',
      },
      {
        'title': '2. Thông tin thu thập',
        'body': 'Họ tên, email, số điện thoại, ảnh đại diện, thông tin đơn hàng, tiến độ học tập và dữ liệu kỹ thuật cần thiết.',
      },
      {
        'title': '3. Mục đích sử dụng',
        'body': 'Quản lý tài khoản, cấp quyền khóa học, xử lý thanh toán, hỗ trợ học viên, gửi thông báo và cải thiện nền tảng.',
      },
      {
        'title': '4. Thanh toán và bảo mật',
        'body': 'Không cung cấp mật khẩu, OTP hoặc mã thẻ qua tin nhắn, email hoặc kênh hỗ trợ. Kiểm tra kỹ giao dịch trước khi thanh toán.',
      },
      {
        'title': '5. Chính sách hủy và hoàn tiền',
        'body': 'Liên hệ hỗ trợ trong 07 ngày nếu thanh toán bị lỗi, trừ tiền nhưng chưa cấp quyền hoặc phát sinh lỗi kỹ thuật nghiêm trọng.',
      },
      {
        'title': '6. Quyền và trách nhiệm',
        'body': 'Không chia sẻ tài khoản, video, tài liệu hoặc nội dung khóa học. Không sao chép, phát tán, bán lại hoặc can thiệp hệ thống.',
      },
      {
        'title': '7. Quyền dữ liệu cá nhân',
        'body': 'Bạn có thể yêu cầu kiểm tra, cập nhật hoặc xóa dữ liệu cá nhân trong phạm vi pháp luật và khả năng vận hành.',
      },
      {
        'title': '8. Liên hệ',
        'body': 'Email: kuri19102005@gmail.com\nZalo/Hotline: 0362.923.085',
      },
    ];

    return Scaffold(
      appBar: AppBar(title: const Text('Chính sách khóa học')),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Container(
            padding: const EdgeInsets.all(18),
            decoration: BoxDecoration(
              gradient: const LinearGradient(
                colors: [Color(0xFF061638), Color(0xFF0C2B61)],
              ),
              borderRadius: BorderRadius.circular(18),
            ),
            child: const Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'SPACEX-VN',
                  style: TextStyle(
                    color: Color(0xFFFFC107),
                    fontWeight: FontWeight.w800,
                  ),
                ),
                SizedBox(height: 8),
                Text(
                  'Chính sách sử dụng',
                  style: TextStyle(
                    color: Colors.white,
                    fontSize: 21,
                    fontWeight: FontWeight.w800,
                  ),
                ),
                SizedBox(height: 6),
                Text(
                  'Quyền riêng tư, tài khoản, thanh toán và sử dụng khóa học',
                  style: TextStyle(color: Colors.white70),
                ),
              ],
            ),
          ),
          const SizedBox(height: 14),
          ...sections.map(
            (section) => Card(
              margin: const EdgeInsets.only(bottom: 10),
              child: Padding(
                padding: const EdgeInsets.all(14),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      section['title'] as String,
                      style: const TextStyle(
                        color: _profileBlue,
                        fontWeight: FontWeight.w800,
                      ),
                    ),
                    const SizedBox(height: 7),
                    Text(
                      section['body'] as String,
                      style: const TextStyle(color: _profileInk, height: 1.45),
                    ),
                  ],
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class ChangePasswordPage extends StatefulWidget {
  const ChangePasswordPage({
    required this.accessToken,
    required this.apiService,
    required this.email,
    super.key,
  });

  final String accessToken;
  final ProfileApiService apiService;
  final String email;

  @override
  State<ChangePasswordPage> createState() => _ChangePasswordPageState();
}

class _ChangePasswordPageState extends State<ChangePasswordPage> {
  final _formKey = GlobalKey<FormState>();
  final AuthApiService _authApiService = AuthApiService();
  final _currentController = TextEditingController();
  final _newController = TextEditingController();
  final _confirmController = TextEditingController();
  bool _hideCurrent = true;
  bool _hideNew = true;
  bool _hideConfirm = true;
  bool _isSaving = false;

  @override
  void dispose() {
    _currentController.dispose();
    _newController.dispose();
    _confirmController.dispose();
    _authApiService.close();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() => _isSaving = true);
    try {
      final message = await widget.apiService.changePassword(
        accessToken: widget.accessToken,
        currentPassword: _currentController.text,
        newPassword: _newController.text,
        confirmPassword: _confirmController.text,
      );
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(message)));
      Navigator.pop(context);
    } on ProfileApiException catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.message)));
    } finally {
      if (mounted) setState(() => _isSaving = false);
    }
  }

  Future<void> _forgotPassword() async {
    try {
      await _authApiService.requestPasswordResetCode(widget.email);
      if (!mounted) return;
      await _showResetPasswordDialog();
    } on AuthApiException catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.message)));
    }
  }

  Future<void> _showResetPasswordDialog() async {
    final formKey = GlobalKey<FormState>();
    var code = '';
    var newPassword = '';

    await showDialog<void>(
      context: context,
      builder: (dialogContext) => AlertDialog(
        title: const Text('Khôi phục mật khẩu'),
        content: Form(
          key: formKey,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Text(
                'Mã OTP đã được gửi đến ${widget.email}.',
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 14),
              TextFormField(
                keyboardType: TextInputType.number,
                maxLength: 6,
                decoration: const InputDecoration(
                  labelText: 'Mã OTP',
                  counterText: '',
                ),
                validator: (value) {
                  if (value == null || !RegExp(r'^\d{6}$').hasMatch(value)) {
                    return 'Nhập mã gồm 6 chữ số.';
                  }
                  return null;
                },
                onSaved: (value) => code = value!.trim(),
              ),
              const SizedBox(height: 10),
              TextFormField(
                obscureText: true,
                decoration: const InputDecoration(labelText: 'Mật khẩu mới'),
                validator: (value) {
                  if (value == null || value.length < 6) {
                    return 'Mật khẩu phải có ít nhất 6 ký tự.';
                  }
                  return null;
                },
                onSaved: (value) => newPassword = value!,
              ),
            ],
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(dialogContext),
            child: const Text('Hủy'),
          ),
          FilledButton(
            onPressed: () async {
              if (!formKey.currentState!.validate()) return;
              formKey.currentState!.save();
              try {
                await _authApiService.resetPassword(
                  email: widget.email,
                  code: code,
                  newPassword: newPassword,
                );
                await AuthSessionStore().clear();
                if (!mounted) return;
                if (!dialogContext.mounted) return;
                Navigator.pop(dialogContext);
                Navigator.of(context).pushAndRemoveUntil(
                  MaterialPageRoute<void>(builder: (_) => const AuthPage()),
                  (_) => false,
                );
              } on AuthApiException catch (error) {
                if (!mounted) return;
                ScaffoldMessenger.of(context)
                    .showSnackBar(SnackBar(content: Text(error.message)));
              }
            },
            child: const Text('Xác nhận'),
          ),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Đổi mật khẩu')),
      body: Form(
        key: _formKey,
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            TextFormField(
              controller: _currentController,
              obscureText: _hideCurrent,
              decoration: InputDecoration(
                labelText: 'Mật khẩu hiện tại',
                prefixIcon: const Icon(Icons.lock_outline_rounded),
                suffixIcon: IconButton(
                  onPressed: () => setState(() => _hideCurrent = !_hideCurrent),
                  icon: Icon(
                    _hideCurrent
                        ? Icons.visibility_outlined
                        : Icons.visibility_off_outlined,
                  ),
                ),
              ),
              validator: (value) => value == null || value.isEmpty
                  ? 'Vui lòng nhập mật khẩu hiện tại.'
                  : null,
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _newController,
              obscureText: _hideNew,
              decoration: InputDecoration(
                labelText: 'Mật khẩu mới',
                prefixIcon: const Icon(Icons.password_outlined),
                suffixIcon: IconButton(
                  onPressed: () => setState(() => _hideNew = !_hideNew),
                  icon: Icon(
                    _hideNew
                        ? Icons.visibility_outlined
                        : Icons.visibility_off_outlined,
                  ),
                ),
              ),
              validator: (value) {
                if (value == null || value.isEmpty) {
                  return 'Vui lòng nhập mật khẩu mới.';
                }
                if (value.length < 6) {
                  return 'Mật khẩu phải có ít nhất 6 ký tự.';
                }
                return null;
              },
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _confirmController,
              obscureText: _hideConfirm,
              decoration: InputDecoration(
                labelText: 'Nhập lại mật khẩu mới',
                prefixIcon: const Icon(Icons.verified_user_outlined),
                suffixIcon: IconButton(
                  onPressed: () => setState(() => _hideConfirm = !_hideConfirm),
                  icon: Icon(
                    _hideConfirm
                        ? Icons.visibility_outlined
                        : Icons.visibility_off_outlined,
                  ),
                ),
              ),
              validator: (value) {
                if (value == null || value.isEmpty) {
                  return 'Vui lòng nhập lại mật khẩu mới.';
                }
                if (value != _newController.text) {
                  return 'Mật khẩu xác nhận không khớp.';
                }
                return null;
              },
            ),
            const SizedBox(height: 22),
            Align(
              alignment: Alignment.centerRight,
              child: TextButton.icon(
                onPressed: _forgotPassword,
                icon: const Icon(Icons.mark_email_unread_outlined),
                label: const Text('Quên mật khẩu?'),
              ),
            ),
            const SizedBox(height: 8),
            FilledButton(
              onPressed: _isSaving ? null : _submit,
              style: FilledButton.styleFrom(
                minimumSize: const Size.fromHeight(50),
              ),
              child: _isSaving
                  ? const SizedBox(
                      width: 20,
                      height: 20,
                      child: CircularProgressIndicator(
                        strokeWidth: 2,
                        color: Colors.white,
                      ),
                    )
                  : const Text('Đổi mật khẩu'),
            ),
          ],
        ),
      ),
    );
  }
}

class _ProfileMenuItem extends StatelessWidget {
  const _ProfileMenuItem({
    required this.icon,
    required this.iconColor,
    required this.title,
    required this.onTap,
    this.titleColor = _profileInk,
  });

  final IconData icon;
  final Color iconColor;
  final String title;
  final Color titleColor;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: ListTile(
        onTap: onTap,
        leading: Icon(icon, color: iconColor),
        title: Text(
          title,
          style: TextStyle(color: titleColor, fontWeight: FontWeight.w600),
        ),
        trailing: const Icon(Icons.chevron_right_rounded, color: _profileMuted),
      ),
    );
  }
}

class ProfileDetailsPage extends StatefulWidget {
  const ProfileDetailsPage({
    required this.profile,
    required this.accessToken,
    required this.apiService,
    this.onUpdated,
    super.key,
  });

  final MobileProfile profile;
  final String accessToken;
  final ProfileApiService apiService;
  final ValueChanged<MobileProfile>? onUpdated;

  @override
  State<ProfileDetailsPage> createState() => _ProfileDetailsPageState();
}

class _ProfileDetailsPageState extends State<ProfileDetailsPage> {
  late final TextEditingController _fullNameController;
  late final TextEditingController _phoneController;
  late final TextEditingController _birthDateController;
  final _formKey = GlobalKey<FormState>();
  DateTime? _birthDate;
  File? _avatarFile;
  bool _isSaving = false;
  late MobileProfile _profile;

  @override
  void initState() {
    super.initState();
    _profile = widget.profile;
    _fullNameController = TextEditingController(text: _profile.fullName);
    _phoneController = TextEditingController(text: _profile.phoneNumber ?? '');
    _birthDate = DateTime.tryParse(_profile.birthDate ?? '');
    _birthDateController = TextEditingController(
      text: _birthDate == null
          ? ''
          : _formatDate(
              '${_birthDate!.year}-${_birthDate!.month}-${_birthDate!.day}',
            ),
    );
  }

  @override
  void dispose() {
    _fullNameController.dispose();
    _phoneController.dispose();
    _birthDateController.dispose();
    super.dispose();
  }

  Future<void> _pickAvatar() async {
    final picker = ImagePicker();
    final image = await picker.pickImage(
      source: ImageSource.gallery,
      imageQuality: 85,
      maxWidth: 1024,
      maxHeight: 1024,
    );
    if (image == null) return;
    setState(() => _avatarFile = File(image.path));
  }

  Future<void> _pickBirthDate() async {
    final initialDate = _birthDate ?? DateTime(2000, 1, 1);
    final date = await showDatePicker(
      context: context,
      initialDate: initialDate,
      firstDate: DateTime(1900),
      lastDate: DateTime.now(),
    );
    if (date != null) {
      setState(() {
        _birthDate = date;
        _birthDateController.text =
            '${date.day.toString().padLeft(2, '0')}/'
            '${date.month.toString().padLeft(2, '0')}/'
            '${date.year}';
      });
    }
  }

  Future<void> _save() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() => _isSaving = true);
    try {
      final updated = await widget.apiService.updateMyProfile(
        accessToken: widget.accessToken,
        fullName: _fullNameController.text,
        phoneNumber: _phoneController.text,
        birthDate: _birthDate == null
            ? null
            : '${_birthDate!.year.toString().padLeft(4, '0')}-'
                  '${_birthDate!.month.toString().padLeft(2, '0')}-'
                  '${_birthDate!.day.toString().padLeft(2, '0')}',
        avatarFile: _avatarFile,
      );
      if (!mounted) return;
      setState(() {
        _profile = updated;
        _avatarFile = null;
      });
      widget.onUpdated?.call(updated);
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Cập nhật hồ sơ thành công')),
      );
    } on ProfileApiException catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.message)));
    } finally {
      if (mounted) setState(() => _isSaving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final avatarUrl = _resolveAvatarUrl(_profile.avatarUrl);
    return Scaffold(
      appBar: AppBar(
        title: const Text('Hồ sơ cá nhân'),
        actions: [
          TextButton(
            onPressed: _isSaving ? null : _save,
            child: _isSaving
                ? const SizedBox(
                    width: 18,
                    height: 18,
                    child: CircularProgressIndicator(strokeWidth: 2),
                  )
                : const Text('Lưu'),
          ),
        ],
      ),
      body: Form(
        key: _formKey,
        child: ListView(
          padding: const EdgeInsets.fromLTRB(16, 18, 16, 32),
          children: [
            Card(
              margin: EdgeInsets.zero,
              child: Padding(
                padding: const EdgeInsets.symmetric(vertical: 22),
                child: Column(
                  children: [
                    Stack(
                      alignment: Alignment.bottomRight,
                      children: [
                        CircleAvatar(
                          radius: 48,
                          backgroundColor: const Color(0xFFEAF1FF),
                          foregroundImage: _avatarFile != null
                              ? FileImage(_avatarFile!)
                              : avatarUrl == null
                              ? null
                              : NetworkImage(avatarUrl),
                          child: Text(
                            _profile.fullName.isEmpty
                                ? '?'
                                : _profile.fullName.characters.first
                                      .toUpperCase(),
                            style: const TextStyle(
                              color: _profileBlue,
                              fontSize: 30,
                              fontWeight: FontWeight.w800,
                            ),
                          ),
                        ),
                        IconButton.filled(
                          onPressed: _pickAvatar,
                          icon: const Icon(Icons.camera_alt_rounded, size: 18),
                          style: IconButton.styleFrom(
                            backgroundColor: _profileBlue,
                            foregroundColor: Colors.white,
                            fixedSize: const Size(36, 36),
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 10),
                    Text(
                      _profile.fullName,
                      style: const TextStyle(
                        color: _profileInk,
                        fontSize: 18,
                        fontWeight: FontWeight.w800,
                      ),
                    ),
                    const SizedBox(height: 4),
                    Text(
                      _profile.roleName,
                      style: const TextStyle(
                        color: _profileBlue,
                        fontWeight: FontWeight.w700,
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 18),
            const Padding(
              padding: EdgeInsets.only(left: 4, bottom: 8),
              child: Text(
                'Thông tin cá nhân',
                style: TextStyle(
                  color: _profileInk,
                  fontSize: 17,
                  fontWeight: FontWeight.w800,
                ),
              ),
            ),
            TextFormField(
              controller: _fullNameController,
              decoration: const InputDecoration(
                labelText: 'Họ và tên',
                prefixIcon: Icon(Icons.person_outline_rounded),
              ),
              validator: (value) {
                if (value == null || value.trim().length < 2) {
                  return 'Vui lòng nhập họ và tên.';
                }
                return null;
              },
            ),
            const SizedBox(height: 12),
            TextFormField(
              initialValue: _profile.email,
              readOnly: true,
              decoration: const InputDecoration(
                labelText: 'Email',
                prefixIcon: Icon(Icons.mail_outline_rounded),
                suffixIcon: Icon(Icons.lock_outline_rounded),
              ),
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _phoneController,
              keyboardType: TextInputType.phone,
              decoration: const InputDecoration(
                labelText: 'Số điện thoại',
                prefixIcon: Icon(Icons.phone_outlined),
              ),
            ),
            const SizedBox(height: 12),
            TextFormField(
              readOnly: true,
              controller: _birthDateController,
              onTap: _pickBirthDate,
              decoration: const InputDecoration(
                labelText: 'Ngày sinh',
                prefixIcon: Icon(Icons.cake_outlined),
                suffixIcon: Icon(Icons.calendar_month_outlined),
                hintText: 'Chọn ngày sinh',
              ),
            ),
            const SizedBox(height: 22),
            FilledButton.icon(
              onPressed: _isSaving ? null : _save,
              icon: _isSaving
                  ? const SizedBox(
                      width: 18,
                      height: 18,
                      child: CircularProgressIndicator(
                        strokeWidth: 2,
                        color: Colors.white,
                      ),
                    )
                  : const Icon(Icons.save_outlined),
              label: const Text('Lưu thay đổi'),
              style: FilledButton.styleFrom(
                minimumSize: const Size.fromHeight(50),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class LearningProgressPage extends StatelessWidget {
  const LearningProgressPage({required this.profile, super.key});

  final MobileProfile profile;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Lộ trình học tập')),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          _AchievementCard(profile: profile),
          const SizedBox(height: 14),
          Card(
            child: ListTile(
              leading: const Icon(Icons.menu_book_rounded, color: _profileBlue),
              title: const Text('Khóa học của tôi'),
              subtitle: Text('${profile.ownedCourses} khóa học đã đăng ký'),
            ),
          ),
          Card(
            child: ListTile(
              leading: const Icon(
                Icons.check_circle_outline_rounded,
                color: Color(0xFF168A5B),
              ),
              title: const Text('Bài học đã hoàn thành'),
              subtitle: Text('${profile.completedLessons} bài học'),
            ),
          ),
        ],
      ),
    );
  }
}

class ProfileFeaturePlaceholderPage extends StatelessWidget {
  const ProfileFeaturePlaceholderPage({
    required this.title,
    required this.message,
    required this.icon,
    super.key,
  });

  final String title;
  final String message;
  final IconData icon;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text(title)),
      body: Center(
        child: Padding(
          padding: const EdgeInsets.all(28),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Icon(icon, color: _profileBlue, size: 52),
              const SizedBox(height: 14),
              Text(message, textAlign: TextAlign.center),
            ],
          ),
        ),
      ),
    );
  }
}

class _ProfileError extends StatelessWidget {
  const _ProfileError({
    required this.message,
    required this.onRetry,
    required this.onLogout,
  });

  final String message;
  final VoidCallback onRetry;
  final VoidCallback onLogout;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(28),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            const Icon(Icons.cloud_off_rounded, color: _profileMuted, size: 48),
            const SizedBox(height: 12),
            Text(message, textAlign: TextAlign.center),
            const SizedBox(height: 16),
            FilledButton(onPressed: onRetry, child: const Text('Thử lại')),
            TextButton(onPressed: onLogout, child: const Text('Đăng xuất')),
          ],
        ),
      ),
    );
  }
}

String? _resolveAvatarUrl(String? path) {
  if (path == null || path.trim().isEmpty) return null;
  final imageUri = Uri.tryParse(path.trim());
  if (imageUri == null) return null;
  if (imageUri.hasScheme) return imageUri.toString();
  final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
  return baseUri?.resolveUri(imageUri).toString();
}

String _formatDate(String? value) {
  if (value == null || value.isEmpty) return 'Chưa cập nhật';
  final date = DateTime.tryParse(value);
  if (date == null) return value;
  final day = date.day.toString().padLeft(2, '0');
  final month = date.month.toString().padLeft(2, '0');
  return '$day/$month/${date.year}';
}
