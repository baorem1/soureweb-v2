import 'package:material_ui/material_ui.dart';
import 'package:google_sign_in/google_sign_in.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/storage/auth_session_store.dart';
import '../../../home/presentation/pages/home_page.dart';
import '../../data/models/mobile_login_request.dart';
import '../../data/models/mobile_register_request.dart';
import '../../data/services/auth_api_service.dart';

const _brandBlue = Color(0xFF1757B8);
const _ink = Color(0xFF172B4D);
const _muted = Color(0xFF64748B);

enum _AuthMode { login, register }

class AuthPage extends StatefulWidget {
  const AuthPage({super.key, this.authApiService, this.googleIdTokenProvider});

  final AuthApiService? authApiService;
  final Future<String?> Function()? googleIdTokenProvider;

  @override
  State<AuthPage> createState() => _AuthPageState();
}

class _AuthPageState extends State<AuthPage> {
  late final _authApiService = widget.authApiService ?? AuthApiService();
  final AuthSessionStore _sessionStore = AuthSessionStore();
  final _formKey = GlobalKey<FormState>();
  final _nameController = TextEditingController();
  final _emailController = TextEditingController();
  final _phoneController = TextEditingController();
  final _passwordController = TextEditingController();
  final _confirmPasswordController = TextEditingController();

  _AuthMode _mode = _AuthMode.login;
  bool _hidePassword = true;
  bool _hideConfirmPassword = true;
  bool _acceptedTerms = false;
  bool _isSubmitting = false;
  Future<void>? _googleInitialization;

  bool get _isRegistering => _mode == _AuthMode.register;

  @override
  void dispose() {
    _nameController.dispose();
    _emailController.dispose();
    _phoneController.dispose();
    _passwordController.dispose();
    _confirmPasswordController.dispose();
    _authApiService.close();
    super.dispose();
  }

  void _changeMode(_AuthMode mode) {
    if (_mode == mode) return;
    setState(() {
      _mode = mode;
      _acceptedTerms = false;
    });
    _formKey.currentState?.reset();
  }

  void _showMessage(String message) {
    ScaffoldMessenger.of(context)
      ..hideCurrentSnackBar()
      ..showSnackBar(SnackBar(content: Text(message)));
  }

  Future<void> _submit() async {
    if (_isSubmitting) return;
    if (!_formKey.currentState!.validate()) return;

    if (_isRegistering && !_acceptedTerms) {
      _showMessage('Vui lòng đồng ý với điều khoản sử dụng.');
      return;
    }

    setState(() => _isSubmitting = true);
    try {
      if (_isRegistering) {
        final response = await _authApiService.register(
          MobileRegisterRequest(
            fullName: _nameController.text.trim(),
            email: _emailController.text.trim(),
            phoneNumber: _phoneController.text.trim(),
            password: _passwordController.text,
          ),
        );
        if (!mounted) return;

        _passwordController.clear();
        _confirmPasswordController.clear();
        _changeMode(_AuthMode.login);
        _showMessage(response.message);
      } else {
        final response = await _authApiService.login(
          MobileLoginRequest(
            email: _emailController.text.trim(),
            password: _passwordController.text,
          ),
        );
        if (!mounted) return;
        await _sessionStore.save(
          accessToken: response.accessToken,
          fullName: response.fullName,
        );
        if (!mounted) return;
        await Navigator.of(context).pushReplacement(
          MaterialPageRoute<void>(
            builder: (_) => HomePage(
              fullName: response.fullName,
              accessToken: response.accessToken,
            ),
          ),
        );
      }
    } on AuthApiException catch (error) {
      if (mounted) _showMessage(error.message);
    } finally {
      if (mounted) setState(() => _isSubmitting = false);
    }
  }

  Future<void> _submitGoogleLogin() async {
    if (_isSubmitting) return;
    setState(() => _isSubmitting = true);
    try {
      final idToken =
          await (widget.googleIdTokenProvider?.call() ?? _getGoogleIdToken());
      if (idToken == null) return;

      final response = await _authApiService.loginWithGoogleIdToken(idToken);
      if (!mounted) return;
      await _sessionStore.save(
        accessToken: response.accessToken,
        fullName: response.fullName,
      );
      if (!mounted) return;
      await Navigator.of(context).pushReplacement(
        MaterialPageRoute<void>(
          builder: (_) => HomePage(
            fullName: response.fullName,
            accessToken: response.accessToken,
          ),
        ),
      );
    } on GoogleSignInException catch (error) {
      if (error.code == GoogleSignInExceptionCode.canceled) return;
      if (mounted) {
        _showMessage(
          error.description ??
              'Không thể mở đăng nhập Google. Vui lòng thử lại.',
        );
      }
    } on AuthApiException catch (error) {
      if (mounted) _showMessage(error.message);
    } finally {
      if (mounted) setState(() => _isSubmitting = false);
    }
  }

  Future<String?> _getGoogleIdToken() async {
    final serverClientId = AppConfig.googleServerClientId.trim();
    if (serverClientId.isEmpty) {
      throw const AuthApiException(
        'Chưa cấu hình Google OAuth. Hãy thêm GOOGLE_SERVER_CLIENT_ID vào cấu hình chạy app.',
      );
    }

    _googleInitialization ??= GoogleSignIn.instance.initialize(
      serverClientId: serverClientId,
    );
    await _googleInitialization;

    final account = await GoogleSignIn.instance.authenticate();
    final idToken = account.authentication.idToken;
    if (idToken == null || idToken.isEmpty) {
      throw const AuthApiException(
        'Google không trả về ID token. Hãy kiểm tra cấu hình OAuth client.',
      );
    }
    return idToken;
  }

  Future<void> _showForgotPasswordDialog() async {
    final formKey = GlobalKey<FormState>();
    var email = _emailController.text;

    await showDialog<void>(
      context: context,
      builder: (dialogContext) => AlertDialog(
        title: const Text('Khôi phục mật khẩu'),
        content: Form(
          key: formKey,
          child: TextFormField(
            initialValue: email,
            keyboardType: TextInputType.emailAddress,
            decoration: const InputDecoration(
              labelText: 'Email',
              hintText: 'ban@email.com',
              prefixIcon: Icon(Icons.email_outlined),
            ),
            validator: _validateEmail,
            onSaved: (value) => email = value?.trim() ?? '',
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(dialogContext),
            child: const Text('Để sau'),
          ),
          FilledButton(
            onPressed: () async {
              if (!formKey.currentState!.validate()) return;
              formKey.currentState!.save();
              Navigator.pop(dialogContext);
              await _requestPasswordResetCode(email);
            },
            child: const Text('Gửi mã OTP'),
          ),
        ],
      ),
    );
  }

  Future<void> _requestPasswordResetCode(String email) async {
    setState(() => _isSubmitting = true);
    try {
      await _authApiService.requestPasswordResetCode(email);
      if (!mounted) return;
      setState(() => _isSubmitting = false);
      await _showResetPasswordDialog(email);
    } on AuthApiException catch (error) {
      if (mounted) _showMessage(error.message);
    } finally {
      if (mounted) setState(() => _isSubmitting = false);
    }
  }

  Future<void> _showResetPasswordDialog(String email) async {
    final formKey = GlobalKey<FormState>();
    var code = '';
    var newPassword = '';

    await showDialog<void>(
      context: context,
      builder: (dialogContext) => AlertDialog(
        title: const Text('Xác minh mã OTP'),
        content: Form(
          key: formKey,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Text('Nếu email đã đăng ký, mã 6 chữ số sẽ được gửi đến $email.'),
              const SizedBox(height: 16),
              TextFormField(
                keyboardType: TextInputType.number,
                maxLength: 6,
                decoration: const InputDecoration(
                  labelText: 'Mã OTP',
                  prefixIcon: Icon(Icons.pin_outlined),
                  counterText: '',
                ),
                validator: (value) {
                  if (value == null || !RegExp(r'^\d{6}$').hasMatch(value)) {
                    return 'Mã OTP cần gồm 6 chữ số.';
                  }
                  return null;
                },
                onSaved: (value) => code = value?.trim() ?? '',
              ),
              const SizedBox(height: 12),
              TextFormField(
                obscureText: true,
                decoration: const InputDecoration(
                  labelText: 'Mật khẩu mới',
                  prefixIcon: Icon(Icons.lock_outline),
                ),
                validator: _validatePassword,
                onChanged: (value) => newPassword = value,
              ),
              const SizedBox(height: 12),
              TextFormField(
                obscureText: true,
                decoration: const InputDecoration(
                  labelText: 'Xác nhận mật khẩu mới',
                  prefixIcon: Icon(Icons.lock_reset_outlined),
                ),
                validator: (value) {
                  if (value != newPassword) {
                    return 'Mật khẩu xác nhận chưa khớp.';
                  }
                  return null;
                },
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
              Navigator.pop(dialogContext);
              setState(() => _isSubmitting = true);
              try {
                final message = await _authApiService.resetPassword(
                  email: email,
                  code: code,
                  newPassword: newPassword,
                );
                if (mounted) _showMessage(message);
              } on AuthApiException catch (error) {
                if (mounted) _showMessage(error.message);
              } finally {
                if (mounted) setState(() => _isSubmitting = false);
              }
            },
            child: const Text('Đặt lại mật khẩu'),
          ),
        ],
      ),
    );
  }

  static String? _validateEmail(String? value) {
    final email = value?.trim() ?? '';
    if (email.isEmpty) return 'Vui lòng nhập email.';
    if (!RegExp(r'^[^@\s]+@[^@\s]+\.[^@\s]+$').hasMatch(email)) {
      return 'Email chưa đúng định dạng.';
    }
    return null;
  }

  String? _validatePassword(String? value) {
    if (value == null || value.isEmpty) return 'Vui lòng nhập mật khẩu.';
    if (value.length < 6) {
      return 'Mật khẩu phải có ít nhất 6 ký tự.';
    }
    return null;
  }

  String? _validateLoginPassword(String? value) {
    if (value == null || value.isEmpty) return 'Vui lòng nhập mật khẩu.';
    return null;
  }

  String? _validateName(String? value) {
    if (value == null || value.trim().isEmpty) {
      return 'Vui lòng nhập họ và tên.';
    }
    return null;
  }

  String? _validatePhone(String? value) {
    final digits = (value ?? '').replaceAll(RegExp(r'\D'), '');
    if (digits.length < 9 || digits.length > 11) {
      return 'Số điện thoại cần có từ 9 đến 11 chữ số.';
    }
    return null;
  }

  String? _validateConfirmPassword(String? value) {
    if (value == null || value.isEmpty) return 'Vui lòng nhập lại mật khẩu.';
    if (value != _passwordController.text) {
      return 'Mật khẩu xác nhận chưa khớp.';
    }
    return null;
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: SafeArea(
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 520),
            child: SingleChildScrollView(
              padding: const EdgeInsets.fromLTRB(24, 28, 24, 32),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  const _BrandHeader(),
                  const SizedBox(height: 28),
                  _buildAuthCard(),
                  const SizedBox(height: 22),
                  const Text(
                    'Học mọi lúc, tiến bộ mỗi ngày',
                    textAlign: TextAlign.center,
                    style: TextStyle(color: _muted, fontSize: 13),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }

  Widget _buildAuthCard() {
    return Container(
      padding: const EdgeInsets.all(22),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(24),
        boxShadow: const [
          BoxShadow(
            color: Color(0x12172B4D),
            blurRadius: 28,
            offset: Offset(0, 12),
          ),
        ],
      ),
      child: Form(
        key: _formKey,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            _buildModeSelector(),
            const SizedBox(height: 24),
            Text(
              _isRegistering ? 'Tạo tài khoản mới' : 'Chào mừng bạn trở lại!',
              style: const TextStyle(
                color: _ink,
                fontSize: 22,
                fontWeight: FontWeight.w700,
              ),
            ),
            const SizedBox(height: 6),
            Text(
              _isRegistering
                  ? 'Đăng ký để bắt đầu hành trình học tập.'
                  : 'Đăng nhập để tiếp tục khóa học của bạn.',
              style: const TextStyle(color: _muted, fontSize: 14),
            ),
            const SizedBox(height: 22),
            if (_isRegistering) ...[
              _buildField(
                controller: _nameController,
                label: 'Họ và tên',
                hint: 'Nguyễn Văn A',
                icon: Icons.person_outline,
                validator: _validateName,
                textCapitalization: TextCapitalization.words,
              ),
              const SizedBox(height: 14),
            ],
            _buildField(
              controller: _emailController,
              label: 'Email',
              hint: 'ban@email.com',
              icon: Icons.email_outlined,
              keyboardType: TextInputType.emailAddress,
              validator: _validateEmail,
            ),
            if (_isRegistering) ...[
              const SizedBox(height: 14),
              _buildField(
                controller: _phoneController,
                label: 'Số điện thoại',
                hint: '09xxxxxxxx',
                icon: Icons.phone_outlined,
                keyboardType: TextInputType.phone,
                validator: _validatePhone,
              ),
            ],
            const SizedBox(height: 14),
            _buildField(
              controller: _passwordController,
              label: 'Mật khẩu',
              hint: _isRegistering ? 'Ít nhất 6 ký tự' : 'Nhập mật khẩu',
              icon: Icons.lock_outline,
              obscureText: _hidePassword,
              validator: _isRegistering
                  ? _validatePassword
                  : _validateLoginPassword,
              suffix: IconButton(
                tooltip: _hidePassword ? 'Hiện mật khẩu' : 'Ẩn mật khẩu',
                onPressed: () => setState(() => _hidePassword = !_hidePassword),
                icon: Icon(
                  _hidePassword
                      ? Icons.visibility_outlined
                      : Icons.visibility_off_outlined,
                ),
              ),
            ),
            if (_isRegistering) ...[
              const SizedBox(height: 14),
              _buildField(
                controller: _confirmPasswordController,
                label: 'Xác nhận mật khẩu',
                hint: 'Nhập lại mật khẩu',
                icon: Icons.lock_reset_outlined,
                obscureText: _hideConfirmPassword,
                validator: _validateConfirmPassword,
                suffix: IconButton(
                  tooltip: _hideConfirmPassword
                      ? 'Hiện mật khẩu'
                      : 'Ẩn mật khẩu',
                  onPressed: () => setState(
                    () => _hideConfirmPassword = !_hideConfirmPassword,
                  ),
                  icon: Icon(
                    _hideConfirmPassword
                        ? Icons.visibility_outlined
                        : Icons.visibility_off_outlined,
                  ),
                ),
              ),
              const SizedBox(height: 8),
              Material(
                color: Colors.transparent,
                child: CheckboxListTile(
                  key: const ValueKey('terms-checkbox'),
                  value: _acceptedTerms,
                  onChanged: (value) =>
                      setState(() => _acceptedTerms = value ?? false),
                  contentPadding: EdgeInsets.zero,
                  controlAffinity: ListTileControlAffinity.leading,
                  title: const Text(
                    'Tôi đồng ý với điều khoản sử dụng.',
                    style: TextStyle(color: _muted, fontSize: 13),
                  ),
                ),
              ),
            ] else ...[
              Align(
                alignment: Alignment.centerRight,
                child: TextButton(
                  onPressed: _showForgotPasswordDialog,
                  child: const Text('Quên mật khẩu?'),
                ),
              ),
            ],
            const SizedBox(height: 8),
            SizedBox(
              height: 52,
              child: FilledButton(
                key: const ValueKey('auth-submit'),
                onPressed: _isSubmitting ? null : _submit,
                style: FilledButton.styleFrom(
                  backgroundColor: _brandBlue,
                  foregroundColor: Colors.white,
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(14),
                  ),
                ),
                child: _isSubmitting
                    ? const SizedBox(
                        width: 22,
                        height: 22,
                        child: CircularProgressIndicator(
                          strokeWidth: 2,
                          color: Colors.white,
                        ),
                      )
                    : Text(
                        _isRegistering ? 'Tạo tài khoản' : 'Đăng nhập',
                        style: const TextStyle(
                          fontSize: 16,
                          fontWeight: FontWeight.w700,
                        ),
                      ),
              ),
            ),
            const SizedBox(height: 18),
            const _OrDivider(),
            const SizedBox(height: 16),
            OutlinedButton.icon(
              key: const ValueKey('google-login'),
              onPressed: _isSubmitting ? null : _submitGoogleLogin,
              icon: Image.asset(
                'assets/images/google-logo.jpg',
                width: 22,
                height: 22,
              ),
              label: const Text(
                'Đăng nhập với Google',
                style: TextStyle(
                  color: _ink,
                  fontSize: 16,
                  fontWeight: FontWeight.w700,
                ),
              ),
              style: OutlinedButton.styleFrom(
                backgroundColor: Colors.white,
                foregroundColor: _ink,
                minimumSize: const Size.fromHeight(50),
                side: const BorderSide(color: Color(0xFF172B4D)),
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(30),
                ),
              ),
            ),
            const SizedBox(height: 18),
            Wrap(
              alignment: WrapAlignment.center,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                Text(
                  _isRegistering ? 'Đã có tài khoản? ' : 'Chưa có tài khoản? ',
                  style: const TextStyle(color: _muted, fontSize: 14),
                ),
                TextButton(
                  key: ValueKey(
                    _isRegistering ? 'login-tab-link' : 'register-tab-link',
                  ),
                  onPressed: () => _changeMode(
                    _isRegistering ? _AuthMode.login : _AuthMode.register,
                  ),
                  style: TextButton.styleFrom(
                    padding: const EdgeInsets.symmetric(horizontal: 4),
                    minimumSize: Size.zero,
                    tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                  ),
                  child: Text(
                    _isRegistering ? 'Đăng nhập' : 'Đăng ký ngay',
                    style: const TextStyle(fontWeight: FontWeight.w700),
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildModeSelector() {
    return Container(
      padding: const EdgeInsets.all(4),
      decoration: BoxDecoration(
        color: const Color(0xFFF0F4FA),
        borderRadius: BorderRadius.circular(14),
      ),
      child: Row(
        children: [
          _modeButton(
            'Đăng nhập',
            _AuthMode.login,
            const ValueKey('login-tab'),
          ),
          _modeButton(
            'Đăng ký',
            _AuthMode.register,
            const ValueKey('register-tab'),
          ),
        ],
      ),
    );
  }

  Widget _modeButton(String label, _AuthMode mode, Key key) {
    final selected = _mode == mode;
    return Expanded(
      child: TextButton(
        key: key,
        onPressed: () => _changeMode(mode),
        style: TextButton.styleFrom(
          foregroundColor: selected ? _brandBlue : _muted,
          backgroundColor: selected ? Colors.white : Colors.transparent,
          elevation: selected ? 1 : 0,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(11),
          ),
          padding: const EdgeInsets.symmetric(vertical: 12),
        ),
        child: Text(label, style: const TextStyle(fontWeight: FontWeight.w700)),
      ),
    );
  }

  Widget _buildField({
    required TextEditingController controller,
    required String label,
    required String hint,
    required IconData icon,
    required String? Function(String?) validator,
    TextInputType? keyboardType,
    TextCapitalization textCapitalization = TextCapitalization.none,
    bool obscureText = false,
    Widget? suffix,
  }) {
    return TextFormField(
      controller: controller,
      keyboardType: keyboardType,
      textCapitalization: textCapitalization,
      obscureText: obscureText,
      validator: validator,
      autocorrect: false,
      enableSuggestions: !obscureText,
      decoration: InputDecoration(
        labelText: label,
        hintText: hint,
        prefixIcon: Icon(icon),
        suffixIcon: suffix,
        filled: true,
        fillColor: const Color(0xFFFAFBFE),
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(14),
          borderSide: const BorderSide(color: Color(0xFFD8E1EF)),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(14),
          borderSide: const BorderSide(color: Color(0xFFD8E1EF)),
        ),
        focusedBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(14),
          borderSide: const BorderSide(color: _brandBlue, width: 1.5),
        ),
      ),
    );
  }
}

class _BrandHeader extends StatelessWidget {
  const _BrandHeader();

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        Container(
          width: 64,
          height: 64,
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(20),
            boxShadow: const [
              BoxShadow(
                color: Color(0x331757B8),
                blurRadius: 18,
                offset: Offset(0, 8),
              ),
            ],
          ),
          child: ClipRRect(
            borderRadius: BorderRadius.circular(20),
            child: Image.asset('assets/images/logo.png', fit: BoxFit.cover),
          ),
        ),
        const SizedBox(height: 14),
        const Text(
          'SpaceX-VN Academy',
          textAlign: TextAlign.center,
          style: TextStyle(
            color: _ink,
            fontSize: 24,
            fontWeight: FontWeight.w800,
            letterSpacing: -0.5,
          ),
        ),
        const SizedBox(height: 5),
        const Text(
          'Học trực tuyến, nâng tầm kỹ năng',
          textAlign: TextAlign.center,
          style: TextStyle(color: _muted, fontSize: 14),
        ),
      ],
    );
  }
}

class _OrDivider extends StatelessWidget {
  const _OrDivider();

  @override
  Widget build(BuildContext context) {
    return const Row(
      children: [
        Expanded(child: Divider(color: Color(0xFFE2E8F0))),
        Padding(
          padding: EdgeInsets.symmetric(horizontal: 12),
          child: Text(
            'HOẶC',
            style: TextStyle(
              color: _muted,
              fontSize: 11,
              fontWeight: FontWeight.w600,
              letterSpacing: 1,
            ),
          ),
        ),
        Expanded(child: Divider(color: Color(0xFFE2E8F0))),
      ],
    );
  }
}
