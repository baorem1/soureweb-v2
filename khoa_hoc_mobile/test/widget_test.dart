import 'package:material_ui/material_ui.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

import 'package:khoa_hoc_mobile/app.dart';
import 'package:khoa_hoc_mobile/features/auth/data/models/mobile_login_request.dart';
import 'package:khoa_hoc_mobile/features/auth/data/models/mobile_login_response.dart';
import 'package:khoa_hoc_mobile/features/auth/data/services/auth_api_service.dart';
import 'package:khoa_hoc_mobile/features/auth/presentation/pages/auth_page.dart';
import 'package:khoa_hoc_mobile/features/courses/data/models/course_catalog.dart';
import 'package:khoa_hoc_mobile/features/courses/data/models/course_category.dart';
import 'package:khoa_hoc_mobile/features/courses/data/models/course_detail.dart';
import 'package:khoa_hoc_mobile/features/courses/data/models/mobile_course.dart';
import 'package:khoa_hoc_mobile/features/courses/data/services/course_api_service.dart';
import 'package:khoa_hoc_mobile/features/courses/presentation/pages/course_explore_page.dart';
import 'package:khoa_hoc_mobile/features/home/presentation/pages/home_page.dart';
import 'package:khoa_hoc_mobile/features/orders/data/models/mobile_order.dart';
import 'package:khoa_hoc_mobile/features/orders/data/services/order_api_service.dart';
import 'package:khoa_hoc_mobile/features/orders/presentation/pages/course_checkout_page.dart';
import 'package:khoa_hoc_mobile/features/orders/presentation/pages/order_history_page.dart';
import 'package:khoa_hoc_mobile/features/profile/data/models/mobile_profile.dart';
import 'package:khoa_hoc_mobile/features/profile/data/services/profile_api_service.dart';
import 'package:khoa_hoc_mobile/features/support/data/support_api_service.dart';
import 'package:khoa_hoc_mobile/features/profile/presentation/pages/profile_page.dart';

void main() {
  setUp(() {
    SharedPreferences.setMockInitialValues({});
  });

  testWidgets('shows login form by default', (WidgetTester tester) async {
    await tester.pumpWidget(const KhoaHocMobileApp());
    await tester.pumpAndSettle();

    expect(find.text('SpaceX-VN Academy'), findsOneWidget);
    expect(find.text('Email'), findsOneWidget);
    expect(find.text('Mật khẩu'), findsOneWidget);
    expect(find.text('Quên mật khẩu?'), findsOneWidget);
  });

  testWidgets('switches to registration form', (WidgetTester tester) async {
    await tester.pumpWidget(const KhoaHocMobileApp());
    await tester.pumpAndSettle();

    await tester.tap(find.byKey(const ValueKey('register-tab')));
    await tester.pumpAndSettle();

    expect(find.text('Họ và tên'), findsOneWidget);
    expect(find.text('Số điện thoại'), findsOneWidget);
    expect(find.text('Xác nhận mật khẩu'), findsOneWidget);
    expect(find.text('Tôi đồng ý với điều khoản sử dụng.'), findsOneWidget);
  });

  testWidgets('validates required login fields', (WidgetTester tester) async {
    await tester.pumpWidget(const KhoaHocMobileApp());
    await tester.pumpAndSettle();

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

  testWidgets('opens the home page after successful Google login', (
    WidgetTester tester,
  ) async {
    final apiService = _FakeAuthApiService();
    await tester.pumpWidget(
      MaterialApp(
        home: AuthPage(
          authApiService: apiService,
          googleIdTokenProvider: () async => 'google-id-token',
        ),
      ),
    );

    final googleLoginButton = find.byKey(const ValueKey('google-login'));
    await tester.ensureVisible(googleLoginButton);
    await tester.tap(googleLoginButton);
    await tester.pumpAndSettle();

    expect(apiService.receivedGoogleIdToken, 'google-id-token');
    expect(find.text('Xin chào, Test Learner 👋'), findsOneWidget);
  });

  testWidgets('opens the profile from bottom navigation', (
    WidgetTester tester,
  ) async {
    final profileApiService = _FakeProfileApiService();
    await tester.pumpWidget(
      MaterialApp(
        home: HomePage(
          fullName: 'Test Learner',
          accessToken: 'test-token',
          profileApiService: profileApiService,
        ),
      ),
    );

    await tester.tap(find.byKey(const ValueKey('home-tab-profile')));
    await tester.pumpAndSettle();

    expect(profileApiService.requestedToken, 'test-token');
    expect(find.text('student@test.com'), findsOneWidget);
    expect(find.text('Học Viên'), findsOneWidget);
    expect(find.text('Thành tích học tập'), findsOneWidget);

    await tester.tap(find.text('Hồ sơ cá nhân'));
    await tester.pumpAndSettle();
    expect(find.text('0901234567'), findsOneWidget);
  });

  testWidgets('opens report form and support chat from the profile menu', (
    WidgetTester tester,
  ) async {
    final supportApiService = _FakeSupportApiService();
    await tester.pumpWidget(
      MaterialApp(
        home: ProfilePage(
          accessToken: 'test-token',
          onLogout: () {},
          apiService: _FakeProfileApiService(),
          orderApiService: _FakeOrderApiService(),
          supportApiService: supportApiService,
        ),
      ),
    );
    await tester.pumpAndSettle();

    await tester.drag(find.byType(ListView), const Offset(0, -700));
    await tester.pumpAndSettle();
    await tester.ensureVisible(find.text('Báo lỗi / Góp ý'));
    await tester.tap(find.text('Báo lỗi / Góp ý'));
    await tester.pumpAndSettle();

    expect(find.text('Báo lỗi / Góp ý'), findsOneWidget);
    await tester.enterText(find.byType(TextFormField), 'Treo');
    await tester.tap(find.text('Gửi báo cáo'));
    await tester.pumpAndSettle();
    expect(supportApiService.reportDescription, isNull);
    expect(find.text('Mô tả cần tối thiểu 10 ký tự.'), findsOneWidget);

    await tester.enterText(
      find.byType(TextFormField),
      'Ứng dụng bị treo khi mở khóa học.',
    );
    await tester.tap(find.text('Gửi báo cáo'));
    await tester.pumpAndSettle();
    expect(supportApiService.reportDescription, contains('khóa học'));

    await tester.drag(find.byType(ListView), const Offset(0, -500));
    await tester.pumpAndSettle();
    await tester.ensureVisible(find.text('Chat với CSKH'));
    await tester.tap(find.text('Chat với CSKH'));
    await tester.pumpAndSettle();
    expect(find.text('Chat với CSKH'), findsOneWidget);
    expect(supportApiService.requestedConversation, isTrue);
    await tester.enterText(find.byType(TextField), 'Nhờ CSKH hỗ trợ');
    await tester.testTextInput.receiveAction(TextInputAction.done);
    await tester.pumpAndSettle();
    expect(supportApiService.sentMessage, 'Nhờ CSKH hỗ trợ');
    expect(find.text('Nhờ CSKH hỗ trợ'), findsOneWidget);
  });

  testWidgets('refreshes home study stats when returning to the home tab', (
    WidgetTester tester,
  ) async {
    final profileApiService = _FakeProfileApiService();
    await tester.pumpWidget(
      MaterialApp(
        home: HomePage(
          fullName: 'Test Learner',
          accessToken: 'test-token',
          profileApiService: profileApiService,
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('2'), findsOneWidget);
    expect(find.text('7'), findsOneWidget);
    expect(find.textContaining('40% đến cấp độ tiếp theo'), findsOneWidget);

    profileApiService.profile = const MobileProfile(
      fullName: 'Test Learner',
      email: 'student@test.com',
      phoneNumber: '0901234567',
      avatarUrl: null,
      birthDate: '2000-01-02',
      roleName: 'Học Viên',
      completedLessons: 8,
      ownedCourses: 3,
      level: 2,
      levelName: 'Tân Binh',
      levelProgress: 60,
    );
    await tester.tap(find.byKey(const ValueKey('home-tab-home')));
    await tester.pumpAndSettle();

    expect(find.text('3'), findsOneWidget);
    expect(find.text('8'), findsOneWidget);
    expect(find.textContaining('60% đến cấp độ tiếp theo'), findsOneWidget);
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

  testWidgets('explores a course and opens its detail', (
    WidgetTester tester,
  ) async {
    final apiService = _FakeCourseApiService();
    await tester.pumpWidget(
      MaterialApp(home: CourseExplorePage(apiService: apiService)),
    );
    await tester.pumpAndSettle();

    expect(find.text('Lập trình căn bản'), findsOneWidget);
    final courseTitle = find.text('Lập trình căn bản');
    await tester.drag(find.byType(ListView).first, const Offset(0, -250));
    await tester.pumpAndSettle();
    await tester.tap(courseTitle);
    await tester.pumpAndSettle();

    expect(apiService.requestedCourseId, 42);
    expect(find.textContaining('Bắt đầu với Dart'), findsOneWidget);
  });

  testWidgets('combines course category, level, price, and search filters', (
    WidgetTester tester,
  ) async {
    final apiService = _FakeCourseApiService();
    await tester.pumpWidget(
      MaterialApp(home: CourseExplorePage(apiService: apiService)),
    );
    await tester.pumpAndSettle();

    await tester.tap(find.widgetWithText(ChoiceChip, 'Lập trình'));
    await tester.pumpAndSettle();
    await tester.tap(find.byTooltip('Bộ lọc'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Trung cấp'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(ChoiceChip, 'Miễn phí'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Áp dụng'));
    await tester.pumpAndSettle();

    expect(apiService.lastCategoryId, 7);
    expect(apiService.lastLevel, 1);
    expect(apiService.lastPriceFilter, 'free');

    await tester.enterText(find.byType(TextField).first, 'Dart nâng cao');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();

    expect(apiService.lastSearch, 'Dart nâng cao');
    expect(apiService.lastCategoryId, 7);
    expect(apiService.lastLevel, 1);
    expect(apiService.lastPriceFilter, 'free');
  });

  testWidgets('shows real PayOS payment information', (
    WidgetTester tester,
  ) async {
    final orderApiService = _FakeOrderApiService();
    await tester.pumpWidget(
      MaterialApp(
        home: CourseCheckoutPage(
          course: const MobileCourse(
            id: 42,
            title: 'Lập trình căn bản',
            shortDescription: 'Làm quen với lập trình qua Dart.',
            coverImage: null,
            categoryName: 'Lập trình',
            instructorName: 'Nguyễn An',
            price: 199000,
            originalPrice: 299000,
            isFree: false,
            level: 1,
            durationMinutes: 120,
            rating: 4.8,
            reviewCount: 12,
            isFeatured: false,
          ),
          accessToken: 'test-token',
          orderApiService: orderApiService,
        ),
      ),
    );

    expect(find.text('VietQR (PayOS)'), findsOneWidget);
    expect(find.textContaining('Không cấp quyền học'), findsOneWidget);
    expect(find.text('Thanh toán bằng PayOS'), findsOneWidget);
  });

  testWidgets('shows manually reviewed orders in order history', (
    WidgetTester tester,
  ) async {
    await tester.pumpWidget(
      MaterialApp(
        home: OrderHistoryPage(
          accessToken: 'test-token',
          apiService: _FakeOrderApiService(),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Đơn #00123'), findsOneWidget);
    expect(find.text('Chờ thanh toán'), findsOneWidget);
    expect(find.text('VietQR (PayOS)'), findsOneWidget);
  });
}

class _FakeAuthApiService extends AuthApiService {
  String? receivedEmail;
  String? receivedPassword;
  String? receivedGoogleIdToken;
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
  Future<MobileLoginResponse> loginWithGoogleIdToken(String idToken) async {
    receivedGoogleIdToken = idToken;
    return MobileLoginResponse(
      accessToken: 'google-test-token',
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

class _FakeCourseApiService extends CourseApiService {
  final course = const MobileCourse(
    id: 42,
    title: 'Lập trình căn bản',
    shortDescription: 'Làm quen với lập trình qua Dart.',
    coverImage: null,
    categoryName: 'Lập trình',
    instructorName: 'Nguyễn An',
    price: 0,
    originalPrice: 0,
    isFree: true,
    level: 1,
    durationMinutes: 120,
    rating: 4.8,
    reviewCount: 12,
    isFeatured: false,
  );

  int? requestedCourseId;
  String? lastSearch;
  int? lastCategoryId;
  int? lastLevel;
  String? lastPriceFilter;

  @override
  Future<CourseCatalog> getCatalog({
    String? search,
    int? categoryId,
    int? level,
    String? priceFilter,
    int page = 1,
  }) async {
    lastSearch = search;
    lastCategoryId = categoryId;
    lastLevel = level;
    lastPriceFilter = priceFilter;
    return CourseCatalog(
      courses: [course],
      categories: const [
        CourseCategory(id: 7, name: 'Lập trình', courseCount: 1),
      ],
      page: page,
      pageSize: 20,
      totalCount: 1,
    );
  }

  @override
  Future<CourseDetail> getCourse(int id) async {
    requestedCourseId = id;
    return CourseDetail(
      course: course,
      description: 'Khóa học dành cho người mới bắt đầu.',
      chapters: const [
        CourseChapter(
          title: 'Bắt đầu với Dart',
          lessonTitles: ['Cài đặt môi trường', 'Biến và kiểu dữ liệu'],
        ),
      ],
    );
  }

  @override
  void close() {}
}

class _FakeProfileApiService extends ProfileApiService {
  String? requestedToken;
  MobileProfile profile = const MobileProfile(
    fullName: 'Test Learner',
    email: 'student@test.com',
    phoneNumber: '0901234567',
    avatarUrl: null,
    birthDate: '2000-01-02',
    roleName: 'Học Viên',
    completedLessons: 7,
    ownedCourses: 2,
    level: 2,
    levelName: 'Tân Binh',
    levelProgress: 40,
  );

  @override
  Future<MobileProfile> getMyProfile(String accessToken) async {
    requestedToken = accessToken;
    return profile;
  }

  @override
  void close() {}
}

class _FakeOrderApiService extends OrderApiService {
  int? createdCourseId;

  final order = MobileOrder(
    id: 123,
    orderedAt: DateTime(2026, 12, 9, 15),
    totalAmount: 199000,
    statusCode: 'pendingPayment',
    statusLabel: 'Chờ thanh toán',
    paymentMethod: 'VietQR (PayOS)',
    note: 'Thanh toán PayOS',
    items: const [
      MobileOrderItem(
        courseId: 42,
        courseTitle: 'Lập trình căn bản',
        unitPrice: 199000,
      ),
    ],
  );

  @override
  Future<MobileOrder> createPendingOrder({
    required String accessToken,
    required int courseId,
  }) async {
    createdCourseId = courseId;
    return order;
  }

  @override
  Future<List<MobileOrder>> getMyOrders(String accessToken) async => [order];

  @override
  void close() {}
}

class _FakeSupportApiService extends SupportApiService {
  bool requestedConversation = false;
  String? reportDescription;
  String? sentMessage;

  @override
  Future<MobileSupportConversation> getConversation(String accessToken) async {
    requestedConversation = true;
    return const MobileSupportConversation(id: 8, status: 'open', messages: []);
  }

  @override
  Future<List<MobileSupportMessage>> getNewMessages({
    required String accessToken,
    required int conversationId,
    required int? afterId,
  }) async {
    return const [];
  }

  @override
  Future<MobileSupportMessage> sendMessage({
    required String accessToken,
    required int conversationId,
    required String message,
  }) async {
    sentMessage = message;
    return MobileSupportMessage(
      id: 1,
      senderRole: 'customer',
      content: message,
      sentAt: DateTime.utc(2026, 12, 9),
    );
  }

  @override
  Future<MobileBugReport> createBugReport({
    required String accessToken,
    required String category,
    required String description,
  }) async {
    reportDescription = description;
    return const MobileBugReport(id: 1, statusLabel: 'Mới tiếp nhận');
  }

  @override
  void close() {}
}
