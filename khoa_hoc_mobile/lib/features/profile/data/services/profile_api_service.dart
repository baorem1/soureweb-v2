import 'dart:async';
import 'dart:convert';
import 'dart:io';

import '../../../../core/config/app_config.dart';
import '../models/mobile_profile.dart';

class ProfileApiException implements Exception {
  const ProfileApiException(this.message);

  final String message;
}

class ProfileApiService {
  static const _timeout = Duration(seconds: 20);
  final HttpClient _client = HttpClient();

  Future<MobileProfile> getMyProfile(String accessToken) async {
    final baseUri = _baseUri();
    try {
      final request = await _client
          .getUrl(baseUri.resolve('/api/mobile/profile'))
          .timeout(_timeout);
      request.headers
        ..set(HttpHeaders.acceptHeader, ContentType.json.mimeType)
        ..set(HttpHeaders.authorizationHeader, 'Bearer $accessToken');

      final response = await request.close().timeout(_timeout);
      final responseBody = await response
          .transform(utf8.decoder)
          .join()
          .timeout(_timeout);
      final payload = responseBody.isEmpty ? null : jsonDecode(responseBody);

      if (response.statusCode < 200 || response.statusCode >= 300) {
        throw ProfileApiException(
          _readErrorMessage(payload) ?? _statusMessage(response.statusCode),
        );
      }
      if (payload is! Map<String, dynamic>) {
        throw const ProfileApiException(
          'Máy chủ trả về hồ sơ không đúng định dạng.',
        );
      }
      return MobileProfile.fromJson(payload);
    } on ProfileApiException {
      rethrow;
    } on SocketException {
      throw const ProfileApiException(
        'Không kết nối được máy chủ. Kiểm tra website và Cloudflare Tunnel.',
      );
    } on HandshakeException {
      throw const ProfileApiException(
        'Không xác thực được chứng chỉ HTTPS của máy chủ.',
      );
    } on TimeoutException {
      throw const ProfileApiException(
        'Máy chủ phản hồi quá lâu. Vui lòng thử lại.',
      );
    } on FormatException {
      throw const ProfileApiException('Máy chủ trả về dữ liệu không hợp lệ.');
    }
  }

  Future<MobileProfile> updateMyProfile({
    required String accessToken,
    required String fullName,
    required String phoneNumber,
    required String? birthDate,
    File? avatarFile,
  }) async {
    final baseUri = _baseUri();
    try {
      final boundary = '----dart-form-${DateTime.now().microsecondsSinceEpoch}';
      final request = await _client
          .putUrl(baseUri.resolve('/api/mobile/profile'))
          .timeout(_timeout);
      request.headers
        ..set(HttpHeaders.acceptHeader, ContentType.json.mimeType)
        ..set(HttpHeaders.authorizationHeader, 'Bearer $accessToken')
        ..contentType = ContentType(
          'multipart',
          'form-data',
          parameters: {'boundary': boundary},
        );

      final bytes = <int>[];
      void writeField(String name, String value) {
        bytes.addAll(
          utf8.encode(
            '--$boundary\r\n'
            'Content-Disposition: form-data; name="$name"\r\n\r\n'
            '$value\r\n',
          ),
        );
      }

      writeField('fullName', fullName.trim());
      writeField('phoneNumber', phoneNumber.trim());
      if (birthDate != null) writeField('birthDate', birthDate);
      if (avatarFile != null) {
        final fileBytes = await avatarFile.readAsBytes();
        final fileName = avatarFile.path.split(Platform.pathSeparator).last;
        bytes.addAll(
          utf8.encode(
            '--$boundary\r\n'
            'Content-Disposition: form-data; name="avatar"; '
            'filename="$fileName"\r\n'
            'Content-Type: image/jpeg\r\n\r\n',
          ),
        );
        bytes.addAll(fileBytes);
        bytes.addAll(utf8.encode('\r\n'));
      }
      bytes.addAll(utf8.encode('--$boundary--\r\n'));
      request.add(bytes);

      final response = await request.close().timeout(_timeout);
      final responseBody = await response
          .transform(utf8.decoder)
          .join()
          .timeout(_timeout);
      final payload = responseBody.isEmpty ? null : jsonDecode(responseBody);
      if (response.statusCode < 200 || response.statusCode >= 300) {
        throw ProfileApiException(
          _readErrorMessage(payload) ??
              'Không cập nhật được hồ sơ (HTTP ${response.statusCode}).',
        );
      }
      if (payload is! Map<String, dynamic>) {
        throw const ProfileApiException(
          'Máy chủ trả về hồ sơ không đúng định dạng.',
        );
      }
      return MobileProfile.fromJson(payload);
    } on ProfileApiException {
      rethrow;
    } on SocketException {
      throw const ProfileApiException(
        'Không kết nối được máy chủ. Kiểm tra website và Cloudflare Tunnel.',
      );
    } on HandshakeException {
      throw const ProfileApiException(
        'Không xác thực được chứng chỉ HTTPS của máy chủ.',
      );
    } on TimeoutException {
      throw const ProfileApiException(
        'Máy chủ phản hồi quá lâu. Vui lòng thử lại.',
      );
    } on FormatException {
      throw const ProfileApiException('Máy chủ trả về dữ liệu không hợp lệ.');
    }
  }

  Future<String> changePassword({
    required String accessToken,
    required String currentPassword,
    required String newPassword,
    required String confirmPassword,
  }) async {
    final baseUri = _baseUri();
    try {
      final request = await _client
          .putUrl(baseUri.resolve('/api/mobile/profile/password'))
          .timeout(_timeout);
      request.headers
        ..set(HttpHeaders.acceptHeader, ContentType.json.mimeType)
        ..set(HttpHeaders.authorizationHeader, 'Bearer $accessToken')
        ..contentType = ContentType.json;
      request.write(
        jsonEncode({
          'currentPassword': currentPassword,
          'newPassword': newPassword,
          'confirmPassword': confirmPassword,
        }),
      );

      final response = await request.close().timeout(_timeout);
      final body = await response
          .transform(utf8.decoder)
          .join()
          .timeout(_timeout);
      final payload = body.isEmpty ? null : jsonDecode(body);
      if (response.statusCode < 200 || response.statusCode >= 300) {
        throw ProfileApiException(
          _readErrorMessage(payload) ?? 'Không thể đổi mật khẩu.',
        );
      }
      if (payload is Map<String, dynamic>) {
        final message = payload['message'];
        if (message is String && message.isNotEmpty) return message;
      }
      return 'Đổi mật khẩu thành công.';
    } on ProfileApiException {
      rethrow;
    } on SocketException {
      throw const ProfileApiException(
        'Không kết nối được máy chủ. Kiểm tra website và Cloudflare Tunnel.',
      );
    } on TimeoutException {
      throw const ProfileApiException(
        'Máy chủ phản hồi quá lâu. Vui lòng thử lại.',
      );
    } on FormatException {
      throw const ProfileApiException('Máy chủ trả về dữ liệu không hợp lệ.');
    }
  }

  Uri _baseUri() {
    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null || baseUri.scheme != 'https' || baseUri.host.isEmpty) {
      throw const ProfileApiException(
        'Chưa cấu hình API HTTPS. Hãy chạy app với API_BASE_URL.',
      );
    }
    return baseUri;
  }

  String _statusMessage(int statusCode) {
    if (statusCode == 401) {
      return 'Phiên đăng nhập đã hết hạn. Hãy đăng nhập lại.';
    }
    if (statusCode == 404) return 'Không tìm thấy hồ sơ tài khoản.';
    return 'Không tải được hồ sơ (HTTP $statusCode).';
  }

  String? _readErrorMessage(Object? payload) {
    if (payload is! Map<String, dynamic>) return null;
    for (final key in ['detail', 'message', 'title']) {
      final value = payload[key];
      if (value is String && value.isNotEmpty) return value;
    }
    return null;
  }

  void close() {
    _client.close(force: true);
  }
}
