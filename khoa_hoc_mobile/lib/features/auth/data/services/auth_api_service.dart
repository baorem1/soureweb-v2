import 'dart:async';
import 'dart:convert';
import 'dart:io';

import '../../../../core/config/app_config.dart';
import '../models/mobile_login_request.dart';
import '../models/mobile_login_response.dart';
import '../models/mobile_register_request.dart';
import '../models/mobile_register_response.dart';

class AuthApiException implements Exception {
  const AuthApiException(this.message);

  final String message;
}

class AuthApiService {
  static const _timeout = Duration(seconds: 20);
  static const _loginPath = '/api/mobile/auth/login';
  static const _googleLoginPath = '/api/mobile/auth/google';
  static const _registerPath = '/api/mobile/auth/register';
  static const _forgotPasswordPath = '/api/mobile/auth/forgot-password';
  static const _resetPasswordPath = '/api/mobile/auth/reset-password';

  final HttpClient _client = HttpClient();

  Future<MobileRegisterResponse> register(
    MobileRegisterRequest registration,
  ) async {
    final payload = await _postJson(
      _registerPath,
      registration.toJson(),
      expectedStatusCode: HttpStatus.accepted,
      fallbackErrorMessage: 'Đăng ký chưa thành công. Vui lòng thử lại.',
    );
    try {
      return MobileRegisterResponse.fromJson(payload);
    } on FormatException {
      throw const AuthApiException(
        'Máy chủ trả về kết quả đăng ký không hợp lệ.',
      );
    }
  }

  Future<MobileLoginResponse> login(MobileLoginRequest credentials) async {
    final payload = await _postJson(
      _loginPath,
      credentials.toJson(),
      expectedStatusCode: HttpStatus.ok,
      fallbackErrorMessage: 'Đăng nhập chưa thành công. Vui lòng thử lại.',
    );
    try {
      return MobileLoginResponse.fromJson(payload);
    } on FormatException {
      throw const AuthApiException(
        'Máy chủ trả về kết quả đăng nhập không hợp lệ.',
      );
    }
  }

  Future<MobileLoginResponse> loginWithGoogleIdToken(String idToken) async {
    final payload = await _postJson(
      _googleLoginPath,
      {'idToken': idToken},
      expectedStatusCode: HttpStatus.ok,
      fallbackErrorMessage:
          'Đăng nhập Google chưa thành công. Vui lòng thử lại.',
    );
    try {
      return MobileLoginResponse.fromJson(payload);
    } on FormatException {
      throw const AuthApiException(
        'Máy chủ trả về kết quả đăng nhập Google không hợp lệ.',
      );
    }
  }

  Future<String> requestPasswordResetCode(String email) async {
    final payload = await _postJson(
      _forgotPasswordPath,
      {'email': email},
      expectedStatusCode: HttpStatus.ok,
      fallbackErrorMessage: 'Chưa gửi được mã khôi phục. Vui lòng thử lại.',
    );
    return _readMessage(payload, 'Máy chủ chưa gửi được mã khôi phục.');
  }

  Future<String> resetPassword({
    required String email,
    required String code,
    required String newPassword,
  }) async {
    final payload = await _postJson(
      _resetPasswordPath,
      {'email': email, 'code': code, 'newPassword': newPassword},
      expectedStatusCode: HttpStatus.ok,
      fallbackErrorMessage: 'Chưa đổi được mật khẩu. Vui lòng thử lại.',
    );
    return _readMessage(payload, 'Máy chủ chưa đổi được mật khẩu.');
  }

  Future<Map<String, dynamic>> _postJson(
    String path,
    Map<String, Object> body, {
    required int expectedStatusCode,
    required String fallbackErrorMessage,
  }) async {
    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null || baseUri.scheme != 'https' || baseUri.host.isEmpty) {
      throw const AuthApiException(
        'Chưa cấu hình API HTTPS của website. Hãy chạy app với API_BASE_URL.',
      );
    }

    try {
      final request = await _client
          .postUrl(baseUri.resolve(path))
          .timeout(_timeout);
      request.headers.contentType = ContentType.json;
      request.headers.set(HttpHeaders.acceptHeader, ContentType.json.mimeType);
      request.write(jsonEncode(body));

      final response = await request.close().timeout(_timeout);
      final responseBody = await response
          .transform(utf8.decoder)
          .join()
          .timeout(_timeout);
      final payload = responseBody.isEmpty ? null : jsonDecode(responseBody);

      if (response.statusCode != expectedStatusCode) {
        throw AuthApiException(
          _readErrorMessage(payload) ?? fallbackErrorMessage,
        );
      }

      if (payload is! Map<String, dynamic>) {
        throw const AuthApiException('Máy chủ trả về dữ liệu không hợp lệ.');
      }
      return payload;
    } on SocketException {
      throw const AuthApiException(
        'Không kết nối được máy chủ. Kiểm tra website và đường truyền mạng.',
      );
    } on HandshakeException {
      throw const AuthApiException(
        'Không xác thực được chứng chỉ HTTPS của máy chủ.',
      );
    } on TimeoutException {
      throw const AuthApiException(
        'Máy chủ phản hồi quá lâu. Vui lòng thử lại.',
      );
    } on FormatException {
      throw const AuthApiException(
        'Máy chủ trả về dữ liệu không hợp lệ. Vui lòng thử lại sau.',
      );
    }
  }

  void close() {
    _client.close(force: true);
  }

  String? _readErrorMessage(Object? payload) {
    if (payload is! Map<String, dynamic>) return null;

    for (final key in ['detail', 'message', 'title']) {
      final value = payload[key];
      if (value is String && value.isNotEmpty) return value;
    }

    final errors = payload['errors'];
    if (errors is Map<String, dynamic>) {
      final messages = errors.values
          .whereType<List<dynamic>>()
          .expand((messages) => messages.whereType<String>())
          .toList();
      if (messages.isNotEmpty) return messages.join('\n');
    }

    return null;
  }

  String _readMessage(Map<String, dynamic> payload, String fallback) {
    final message = payload['message'];
    if (message is String && message.isNotEmpty) return message;
    throw AuthApiException(fallback);
  }
}
