import 'dart:async';
import 'dart:convert';
import 'dart:io';

import '../../../../core/config/app_config.dart';
import '../models/course_catalog.dart';
import '../models/course_detail.dart';

class CourseApiException implements Exception {
  const CourseApiException(this.message);

  final String message;
}

class CourseApiService {
  static const _timeout = Duration(seconds: 20);
  static const _catalogPath = '/api/mobile/courses';

  final HttpClient _client = HttpClient();

  Future<CourseCatalog> getCatalog({
    String? search,
    int? categoryId,
    int? level,
    String? priceFilter,
    int page = 1,
  }) async {
    final queryParameters = <String, String>{'page': '$page', 'pageSize': '20'};
    if (search != null && search.trim().isNotEmpty) {
      queryParameters['search'] = search.trim();
    }
    if (categoryId != null) queryParameters['categoryId'] = '$categoryId';
    if (level != null) queryParameters['level'] = '$level';
    if (priceFilter != null) queryParameters['priceFilter'] = priceFilter;

    final payload = await _getJson(
      Uri(path: _catalogPath, queryParameters: queryParameters),
    );
    try {
      return CourseCatalog.fromJson(payload);
    } on FormatException {
      throw const CourseApiException(
        'Máy chủ trả về danh sách khóa học không hợp lệ.',
      );
    }
  }

  Future<CourseDetail> getCourse(int id) async {
    final payload = await _getJson(Uri(path: '$_catalogPath/$id'));
    try {
      return CourseDetail.fromJson(payload);
    } on FormatException {
      throw const CourseApiException(
        'Máy chủ trả về thông tin khóa học không hợp lệ.',
      );
    }
  }

  Future<Map<String, dynamic>> getLearning({
    required int courseId,
    required String accessToken,
  }) async {
    final payload = await _getJson(
      Uri(path: '$_catalogPath/$courseId/learning'),
      accessToken: accessToken,
    );
    return payload;
  }

  Future<List<Map<String, dynamic>>> getOwnedCourses({
    required String accessToken,
  }) async {
    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null || baseUri.scheme != 'https' || baseUri.host.isEmpty) {
      throw const CourseApiException(
        'Chưa cấu hình API HTTPS. Hãy chạy app với API_BASE_URL.',
      );
    }
    try {
      final request = await _client
          .getUrl(baseUri.resolveUri(Uri(path: '$_catalogPath/owned')))
          .timeout(_timeout);
      request.headers.set(HttpHeaders.acceptHeader, ContentType.json.mimeType);
      request.headers.set(
        HttpHeaders.authorizationHeader,
        'Bearer $accessToken',
      );
      final response = await request.close().timeout(_timeout);
      final body = await response
          .transform(utf8.decoder)
          .join()
          .timeout(_timeout);
      final payload = body.isEmpty ? null : jsonDecode(body);
      if (response.statusCode < 200 || response.statusCode >= 300) {
        throw const CourseApiException('Không tải được khóa học của bạn.');
      }
      if (payload is! List<dynamic>) {
        throw const CourseApiException(
          'Máy chủ trả về danh sách khóa học không hợp lệ.',
        );
      }
      return payload
          .whereType<Map>()
          .map((item) => Map<String, dynamic>.from(item))
          .toList(growable: false);
    } on CourseApiException {
      rethrow;
    } on SocketException {
      throw const CourseApiException(
        'Không kết nối được máy chủ. Kiểm tra website và Cloudflare Tunnel.',
      );
    } on TimeoutException {
      throw const CourseApiException(
        'Máy chủ phản hồi quá lâu. Vui lòng thử lại.',
      );
    } on FormatException {
      throw const CourseApiException(
        'Máy chủ trả về dữ liệu khóa học không hợp lệ.',
      );
    }
  }

  Future<List<Map<String, dynamic>>> getCertificates({
    required String accessToken,
  }) async {
    final payload = await _getListJson(
      Uri(path: '$_catalogPath/certificates'),
      accessToken: accessToken,
    );
    return payload;
  }

  Future<Map<String, dynamic>> getCertificate({
    required int courseId,
    required String accessToken,
  }) async {
    return _getJson(
      Uri(path: '$_catalogPath/$courseId/certificate'),
      accessToken: accessToken,
    );
  }

  Future<void> completeLesson({
    required int courseId,
    required int lessonId,
    required String accessToken,
  }) async {
    await _postJson(
      Uri(path: '$_catalogPath/$courseId/lessons/$lessonId/complete'),
      accessToken: accessToken,
    );
  }

  Future<List<Map<String, dynamic>>> _getListJson(
    Uri endpoint, {
    required String accessToken,
  }) async {
    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null || baseUri.scheme != 'https' || baseUri.host.isEmpty) {
      throw const CourseApiException(
        'Chưa cấu hình API HTTPS. Hãy chạy app với API_BASE_URL.',
      );
    }
    try {
      final request = await _client
          .getUrl(baseUri.resolveUri(endpoint))
          .timeout(_timeout);
      request.headers
        ..set(HttpHeaders.acceptHeader, ContentType.json.mimeType)
        ..set(HttpHeaders.authorizationHeader, 'Bearer $accessToken');
      final response = await request.close().timeout(_timeout);
      final body = await response
          .transform(utf8.decoder)
          .join()
          .timeout(_timeout);
      final payload = body.isEmpty ? null : jsonDecode(body);
      if (response.statusCode < 200 || response.statusCode >= 300) {
        throw const CourseApiException('Không tải được danh sách chứng nhận.');
      }
      if (payload is! List<dynamic>) {
        throw const CourseApiException(
          'Máy chủ trả về danh sách chứng nhận không hợp lệ.',
        );
      }
      return payload
          .whereType<Map>()
          .map((item) => Map<String, dynamic>.from(item))
          .toList(growable: false);
    } on CourseApiException {
      rethrow;
    } on SocketException {
      throw const CourseApiException(
        'Không kết nối được máy chủ. Kiểm tra website và Cloudflare Tunnel.',
      );
    } on TimeoutException {
      throw const CourseApiException(
        'Máy chủ phản hồi quá lâu. Vui lòng thử lại.',
      );
    } on FormatException {
      throw const CourseApiException('Máy chủ trả về dữ liệu không hợp lệ.');
    }
  }

  Future<Map<String, dynamic>> _getJson(
    Uri endpoint, {
    String? accessToken,
  }) async {
    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null || baseUri.scheme != 'https' || baseUri.host.isEmpty) {
      throw const CourseApiException(
        'Chưa cấu hình API HTTPS. Hãy chạy app với API_BASE_URL.',
      );
    }

    try {
      final request = await _client
          .getUrl(baseUri.resolveUri(endpoint))
          .timeout(_timeout);
      request.headers.set(HttpHeaders.acceptHeader, ContentType.json.mimeType);
      if (accessToken != null) {
        request.headers.set(
          HttpHeaders.authorizationHeader,
          'Bearer $accessToken',
        );
      }

      final response = await request.close().timeout(_timeout);
      final responseBody = await response
          .transform(utf8.decoder)
          .join()
          .timeout(_timeout);
      final payload = responseBody.isEmpty ? null : jsonDecode(responseBody);

      if (response.statusCode < 200 || response.statusCode >= 300) {
        throw CourseApiException(
          _readErrorMessage(payload) ??
              'Không tải được dữ liệu khóa học (HTTP ${response.statusCode}).',
        );
      }

      if (payload is! Map<String, dynamic>) {
        throw const CourseApiException(
          'Máy chủ trả về dữ liệu khóa học không hợp lệ.',
        );
      }
      return payload;
    } on CourseApiException {
      rethrow;
    } on SocketException {
      throw const CourseApiException(
        'Không kết nối được máy chủ. Kiểm tra website và Cloudflare Tunnel.',
      );
    } on HandshakeException {
      throw const CourseApiException(
        'Không xác thực được chứng chỉ HTTPS của máy chủ.',
      );
    } on TimeoutException {
      throw const CourseApiException(
        'Máy chủ phản hồi quá lâu. Vui lòng thử lại.',
      );
    } on FormatException {
      throw const CourseApiException(
        'Máy chủ trả về dữ liệu không hợp lệ. Hãy kiểm tra API đang chạy.',
      );
    }
  }

  Future<void> _postJson(Uri endpoint, {required String accessToken}) async {
    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null || baseUri.scheme != 'https' || baseUri.host.isEmpty) {
      throw const CourseApiException(
        'Chưa cấu hình API HTTPS. Hãy chạy app với API_BASE_URL.',
      );
    }

    try {
      final request = await _client
          .postUrl(baseUri.resolveUri(endpoint))
          .timeout(_timeout);
      request.headers.set(
        HttpHeaders.authorizationHeader,
        'Bearer $accessToken',
      );
      request.headers.set(HttpHeaders.acceptHeader, ContentType.json.mimeType);
      final response = await request.close().timeout(_timeout);
      if (response.statusCode < 200 || response.statusCode >= 300) {
        await response.drain<void>();
        throw CourseApiException(
          'Không thể lưu tiến độ bài học (HTTP ${response.statusCode}).',
        );
      }
      await response.drain<void>();
    } on CourseApiException {
      rethrow;
    } on SocketException {
      throw const CourseApiException(
        'Không kết nối được máy chủ. Kiểm tra website và Cloudflare Tunnel.',
      );
    } on HandshakeException {
      throw const CourseApiException(
        'Không xác thực được chứng chỉ HTTPS của máy chủ.',
      );
    } on TimeoutException {
      throw const CourseApiException(
        'Máy chủ phản hồi quá lâu. Vui lòng thử lại.',
      );
    }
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
