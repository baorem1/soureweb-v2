import 'package:material_ui/material_ui.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:khoa_hoc_mobile/app.dart';
import 'package:khoa_hoc_mobile/features/auth/data/models/mobile_login_request.dart';
import 'package:khoa_hoc_mobile/features/auth/data/models/mobile_login_response.dart';
import 'package:khoa_hoc_mobile/features/auth/data/services/auth_api_service.dart';
import 'package:khoa_hoc_mobile/features/auth/presentation/pages/auth_page.dart';

void main() {
  testWidgets('shows login form by default', (WidgetTester tester) async {
    await tester.pumpWidget(const KhoaHocMobileApp());

    expect(find.text('SpaceX-VN Academy'), findsOneWidget);
    expect(find.text('Email'), findsOneWidget);
    expect(find.text('Mật khẩu'), findsOneWidget);
    expect(find.text('Quên mật khẩu?'), findsOneWidget);
  });

  testWidgets('switches to registration form', (WidgetTester tester) async {
    await tester.pumpWidget(const KhoaHocMobileApp());

    await tester.tap(find.byKey(const ValueKey('register-tab')));
    await tester.pumpAndSettle();

    expect(find.text('Họ và tên'), findsOneWidget);
    expect(find.text('Số điện thoại'), findsOneWidget);
    expect(find.text('Xác nhận mật khẩu'), findsOneWidget);
    expect(find.text('Tôi đồng ý với điều khoản sử dụng.'), findsOneWidget);
  });

  testWidgets('validates required login fields', (WidgetTester tester) async {
    await tester.pumpWidget(const KhoaHocMobileApp());

    final loginButton = find.text('Đăng nhập').last;
    await tester.ensureVisible(loginButton);
    await tester.tap(loginButton);
    await tester.pumpAndSettle();

    expect(find.text('Vui lòng nhập email.'), findsOneWidget);
    expect(find.text('Vui lòng nhập mật khẩu.'), findsOneWidget);
  });

  testWidgets('opens the home page after successful login', (
    WidgetTester tester,
  ) async {
    final apiService = _FakeAuthApiService();
    await tester.pumpWidget(
      MaterialApp(home: AuthPage(authApiService: apiService)),
    );

    await tester.enterText(
      find.byType(TextFormField).at(0),
      'student@test.com',
    );
    await tester.enterText(find.byType(TextFormField).at(1), 'password123');
    final submitButton = find.byKey(const ValueKey('auth-submit'));
    await tester.ensureVisible(submitButton);
    await tester.tap(submitButton);
    await tester.pumpAndSettle();

    expect(apiService.receivedEmail, 'student@test.com');
    expect(apiService.receivedPassword, 'password123');
    expect(find.text('Xin chào, Test Learner 👋'), findsOneWidget);
  });

  testWidgets('sends an OTP and submits a password reset', (
    WidgetTester tester,
  ) async {
    final apiService = _FakeAuthApiService();
    await tester.pumpWidget(
      MaterialApp(home: AuthPage(authApiService: apiService)),
    );

    await tester.tap(find.text('Quên mật khẩu?'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextFormField).last, 'student@test.com');
    await tester.tap(find.text('Gửi mã OTP'));
    await tester.pumpAndSettle();

    expect(apiService.requestedResetEmail, 'student@test.com');
    expect(find.text('Xác minh mã OTP'), findsOneWidget);

    final resetFields = find.descendant(
      of: find.byType(AlertDialog),
      matching: find.byType(TextFormField),
    );
    await tester.enterText(resetFields.at(0), '123456');
    await tester.enterText(resetFields.at(1), 'newpass123');
    await tester.enterText(resetFields.at(2), 'newpass123');
    await tester.tap(find.text('Đặt lại mật khẩu'));
    await tester.pumpAndSettle();

    expect(apiService.resetEmail, 'student@test.com');
    expect(apiService.resetCode, '123456');
    expect(apiService.resetPasswordValue, 'newpass123');
    expect(find.text('Mật khẩu đã được cập nhật.'), findsOneWidget);
  });
}

class _FakeAuthApiService extends AuthApiService {
  String? receivedEmail;
  String? receivedPassword;
  String? requestedResetEmail;
  String? resetEmail;
  String? resetCode;
  String? resetPasswordValue;

  @override
  Future<MobileLoginResponse> login(MobileLoginRequest credentials) async {
    receivedEmail = credentials.email;
    receivedPassword = credentials.password;
    return MobileLoginResponse(
      accessToken: 'test-token',
      tokenType: 'Bearer',
      expiresAt: DateTime.utc(2026, 12, 4, 22),
      fullName: 'Test Learner',
    );
  }

  @override
  Future<String> requestPasswordResetCode(String email) async {
    requestedResetEmail = email;
    return 'Nếu email đã đăng ký, mã khôi phục sẽ được gửi đến hộp thư.';
  }

  @override
  Future<String> resetPassword({
    required String email,
    required String code,
    required String newPassword,
  }) async {
    resetEmail = email;
    resetCode = code;
    resetPasswordValue = newPassword;
    return 'Mật khẩu đã được cập nhật.';
  }

  @override
  void close() {}
}
