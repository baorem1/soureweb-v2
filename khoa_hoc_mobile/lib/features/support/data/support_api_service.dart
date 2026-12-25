import 'dart:async';
import 'dart:convert';
import 'dart:io';

import '../../../core/config/app_config.dart';

class SupportApiException implements Exception {
  const SupportApiException(this.message);

  final String message;
}

class MobileSupportMessage {
  const MobileSupportMessage({
    required this.id,
    required this.senderRole,
    required this.content,
    required this.sentAt,
  });

  final int id;
  final String senderRole;
  final String content;
  final DateTime sentAt;

  factory MobileSupportMessage.fromJson(Map<String, dynamic> json) {
    final sentAtValue = json['sentAt'];
    if (sentAtValue is! String) {
      throw const FormatException('Support message time is invalid.');
    }
    final sentAt = DateTime.tryParse(sentAtValue);
    if (sentAt == null) {
      throw const FormatException('Support message time is invalid.');
    }
    return MobileSupportMessage(
      id: _readInt(json, 'id'),
      senderRole: _readString(json, 'senderRole'),
      content: _readString(json, 'content'),
      sentAt: sentAt,
    );
  }
}

class MobileSupportConversation {
  const MobileSupportConversation({
    required this.id,
    required this.status,
    required this.messages,
  });

  final int id;
  final String status;
  final List<MobileSupportMessage> messages;

  factory MobileSupportConversation.fromJson(Map<String, dynamic> json) {
    final messages = json['messages'];
    if (messages is! List<dynamic>) {
      throw const FormatException('Support conversation messages are invalid.');
    }
    return MobileSupportConversation(
      id: _readInt(json, 'id'),
      status: _readString(json, 'status'),
      messages: messages
          .map((message) => MobileSupportMessage.fromJson(_readObject(message)))
          .toList(growable: false),
    );
  }
}

class MobileBugReport {
  const MobileBugReport({required this.id, required this.statusLabel});

  final int id;
  final String statusLabel;

  factory MobileBugReport.fromJson(Map<String, dynamic> json) {
    return MobileBugReport(
      id: _readInt(json, 'id'),
      statusLabel: _readString(json, 'statusLabel'),
    );
  }
}

class SupportApiService {
  static const _timeout = Duration(seconds: 20);
  static const _supportPath = '/api/mobile/support';

  HttpClient? _client;

  Future<MobileSupportConversation> getConversation(String accessToken) async {
    final payload = await _requestJson(
      'GET',
      '$_supportPath/conversation',
      accessToken: accessToken,
    );
    try {
      return MobileSupportConversation.fromJson(payload);
    } on FormatException {
      throw const SupportApiException(
        'Máy chủ trả về hội thoại không đúng định dạng.',
      );
    }
  }

  Future<List<MobileSupportMessage>> getNewMessages({
    required String accessToken,
    required int conversationId,
    required int? afterId,
  }) async {
    final query = afterId == null ? '' : '?afterId=$afterId';
    final payload = await _requestJson(
      'GET',
      '$_supportPath/conversation/$conversationId/messages$query',
      accessToken: accessToken,
    );
    if (payload is! List<dynamic>) {
      throw const SupportApiException(
        'Máy chủ trả về danh sách tin nhắn không đúng định dạng.',
      );
    }
    try {
      return payload
          .map((message) => MobileSupportMessage.fromJson(_readObject(message)))
          .toList(growable: false);
    } on FormatException {
      throw const SupportApiException(
        'Máy chủ trả về tin nhắn không đúng định dạng.',
      );
    }
  }

  Future<MobileSupportMessage> sendMessage({
    required String accessToken,
    required int conversationId,
    required String message,
  }) async {
    final payload = await _requestJson(
      'POST',
      '$_supportPath/conversation/$conversationId/messages',
      accessToken: accessToken,
      body: {'message': message},
    );
    try {
      return MobileSupportMessage.fromJson(payload);
    } on FormatException {
      throw const SupportApiException(
        'Máy chủ trả về tin nhắn không đúng định dạng.',
      );
    }
  }

  Future<MobileBugReport> createBugReport({
    required String accessToken,
    required String category,
    required String description,
  }) async {
    final payload = await _requestJson(
      'POST',
      '$_supportPath/bug-reports',
      accessToken: accessToken,
      body: {
        'category': category,
        'description': description,
        'pageUrl': 'Ứng dụng mobile',
      },
      expectedStatusCode: HttpStatus.accepted,
    );
    try {
      return MobileBugReport.fromJson(payload);
    } on FormatException {
      throw const SupportApiException(
        'Máy chủ trả về báo cáo lỗi không đúng định dạng.',
      );
    }
  }

  Future<dynamic> _requestJson(
    String method,
    String path, {
    required String accessToken,
    Map<String, String>? body,
    int expectedStatusCode = HttpStatus.ok,
  }) async {
    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null || baseUri.scheme != 'https' || baseUri.host.isEmpty) {
      throw const SupportApiException(
        'Chưa cấu hình API HTTPS. Hãy chạy app với API_BASE_URL.',
      );
    }

    try {
      final request = await (_client ??= HttpClient())
          .openUrl(method, baseUri.resolve(path))
          .timeout(_timeout);
      request.headers
        ..set(HttpHeaders.acceptHeader, ContentType.json.mimeType)
        ..set(HttpHeaders.authorizationHeader, 'Bearer $accessToken');
      if (body != null) {
        request.headers.contentType = ContentType.json;
        request.write(jsonEncode(body));
      }

      final response = await request.close().timeout(_timeout);
      final responseBody = await response
          .transform(utf8.decoder)
          .join()
          .timeout(_timeout);
      final payload = responseBody.isEmpty ? null : jsonDecode(responseBody);
      if (response.statusCode != expectedStatusCode) {
        throw SupportApiException(
          _readError(payload) ??
              'Không hoàn tất được yêu cầu hỗ trợ (HTTP ${response.statusCode}).',
        );
      }
      if (payload is! Map<String, dynamic> && payload is! List<dynamic>) {
        throw const SupportApiException(
          'Máy chủ trả về dữ liệu không đúng định dạng.',
        );
      }
      return payload;
    } on SupportApiException {
      rethrow;
    } on SocketException {
      throw const SupportApiException(
        'Không kết nối được máy chủ. Kiểm tra website và Cloudflare Tunnel.',
      );
    } on HandshakeException {
      throw const SupportApiException(
        'Không xác thực được chứng chỉ HTTPS của máy chủ.',
      );
    } on TimeoutException {
      throw const SupportApiException(
        'Máy chủ phản hồi quá lâu. Vui lòng thử lại.',
      );
    } on FormatException {
      throw const SupportApiException('Máy chủ trả về dữ liệu không hợp lệ.');
    }
  }

  void close() {
    _client?.close(force: true);
    _client = null;
  }

  String? _readError(Object? payload) {
    if (payload is! Map<String, dynamic>) return null;
    for (final key in ['detail', 'message', 'title']) {
      final value = payload[key];
      if (value is String && value.isNotEmpty) return value;
    }
    final errors = payload['errors'];
    if (errors is Map<String, dynamic>) {
      final messages = errors.values
          .whereType<List<dynamic>>()
          .expand((items) => items.whereType<String>())
          .toList(growable: false);
      if (messages.isNotEmpty) return messages.join('\n');
    }
    return null;
  }
}

Map<String, dynamic> _readObject(Object? value) {
  if (value is Map<String, dynamic>) return value;
  throw const FormatException('Support data is invalid.');
}

int _readInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('Support field "$key" is invalid.');
}

String _readString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('Support field "$key" is invalid.');
}
