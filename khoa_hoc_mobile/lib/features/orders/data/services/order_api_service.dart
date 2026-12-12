import 'dart:async';
import 'dart:convert';
import 'dart:io';

import '../../../../core/config/app_config.dart';
import '../models/mobile_order.dart';
import '../models/mobile_payment.dart';

class OrderApiException implements Exception {
  const OrderApiException(this.message);

  final String message;
}

class OrderApiService {
  static const _timeout = Duration(seconds: 20);
  final HttpClient _client = HttpClient();

  Future<MobileOrder> createPendingOrder({
    required String accessToken,
    required int courseId,
  }) async {
    final payload = await _send(
      method: 'POST',
      path: '/api/mobile/orders',
      accessToken: accessToken,
      body: {'courseId': courseId},
    );
    try {
      return MobileOrder.fromJson(_readObject(payload));
    } on FormatException {
      throw const OrderApiException(
        'Máy chủ trả về đơn hàng không đúng định dạng.',
      );
    }
  }

  Future<MobilePayment> createPayOSPayment({
    required String accessToken,
    required int courseId,
  }) async {
    final payload = await _send(
      method: 'POST',
      path: '/api/mobile/orders/payos',
      accessToken: accessToken,
      body: {'courseId': courseId},
    );
    try {
      return MobilePayment.fromJson(_readObject(payload));
    } on FormatException {
      throw const OrderApiException(
        'Máy chủ trả về thông tin thanh toán không đúng định dạng.',
      );
    }
  }

  Future<List<MobileOrder>> getMyOrders(String accessToken) async {
    final payload = await _send(
      method: 'GET',
      path: '/api/mobile/orders',
      accessToken: accessToken,
    );
    if (payload is! List<dynamic>) {
      throw const OrderApiException(
        'Máy chủ trả về lịch sử đơn hàng không đúng định dạng.',
      );
    }
    try {
      return payload
          .map((item) => MobileOrder.fromJson(_readObject(item)))
          .toList(growable: false);
    } on FormatException {
      throw const OrderApiException(
        'Máy chủ trả về lịch sử đơn hàng không đúng định dạng.',
      );
    }
  }

  Future<MobileOrder> getOrder(String accessToken, int orderId) async {
    final payload = await _send(
      method: 'GET',
      path: '/api/mobile/orders/$orderId',
      accessToken: accessToken,
    );
    try {
      return MobileOrder.fromJson(_readObject(payload));
    } on FormatException {
      throw const OrderApiException(
        'Máy chủ trả về đơn hàng không đúng định dạng.',
      );
    }
  }

  Future<Object?> _send({
    required String method,
    required String path,
    required String accessToken,
    Map<String, Object>? body,
  }) async {
    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null || baseUri.scheme != 'https' || baseUri.host.isEmpty) {
      throw const OrderApiException(
        'Chưa cấu hình API HTTPS. Hãy chạy app với API_BASE_URL.',
      );
    }

    try {
      final request = method == 'POST'
          ? await _client.postUrl(baseUri.resolve(path)).timeout(_timeout)
          : await _client.getUrl(baseUri.resolve(path)).timeout(_timeout);
      request.headers
        ..set(HttpHeaders.acceptHeader, ContentType.json.mimeType)
        ..set(HttpHeaders.authorizationHeader, 'Bearer $accessToken');
      if (body != null) {
        request.headers.contentType = ContentType.json;
        request.add(utf8.encode(jsonEncode(body)));
      }

      final response = await request.close().timeout(_timeout);
      final responseBody = await response
          .transform(utf8.decoder)
          .join()
          .timeout(_timeout);
      final payload = responseBody.isEmpty ? null : jsonDecode(responseBody);

      if (response.statusCode < 200 || response.statusCode >= 300) {
        throw OrderApiException(
          _readErrorMessage(payload) ?? _statusMessage(response.statusCode),
        );
      }
      return payload;
    } on OrderApiException {
      rethrow;
    } on SocketException {
      throw const OrderApiException(
        'Không kết nối được máy chủ. Kiểm tra website và Cloudflare Tunnel.',
      );
    } on HandshakeException {
      throw const OrderApiException(
        'Không xác thực được chứng chỉ HTTPS của máy chủ.',
      );
    } on TimeoutException {
      throw const OrderApiException(
        'Máy chủ phản hồi quá lâu. Vui lòng thử lại.',
      );
    } on FormatException {
      throw const OrderApiException('Máy chủ trả về dữ liệu không hợp lệ.');
    }
  }

  String _statusMessage(int statusCode) {
    if (statusCode == 401) {
      return 'Phiên đăng nhập đã hết hạn. Hãy đăng nhập lại.';
    }
    return 'Không xử lý được đơn hàng (HTTP $statusCode).';
  }

  String? _readErrorMessage(Object? payload) {
    if (payload is! Map<String, dynamic>) return null;
    for (final key in ['detail', 'message', 'title']) {
      final value = payload[key];
      if (value is String && value.isNotEmpty) return value;
    }
    return null;
  }

  Map<String, dynamic> _readObject(Object? value) {
    if (value is Map<String, dynamic>) return value;
    throw const FormatException('Order response is invalid.');
  }

  void close() {
    _client.close(force: true);
  }
}
