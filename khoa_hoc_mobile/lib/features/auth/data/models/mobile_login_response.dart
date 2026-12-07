class MobileLoginResponse {
  const MobileLoginResponse({
    required this.accessToken,
    required this.tokenType,
    required this.expiresAt,
    required this.fullName,
  });

  final String accessToken;
  final String tokenType;
  final DateTime expiresAt;
  final String fullName;

  factory MobileLoginResponse.fromJson(Map<String, dynamic> json) {
    final accessToken = json['accessToken'];
    final tokenType = json['tokenType'];
    final expiresAt = json['expiresAt'];
    final fullName = json['fullName'];

    if (accessToken is! String ||
        tokenType is! String ||
        expiresAt is! String ||
        fullName is! String) {
      throw const FormatException('Phản hồi đăng nhập không hợp lệ.');
    }

    final parsedExpiry = DateTime.tryParse(expiresAt);
    if (parsedExpiry == null) {
      throw const FormatException('Thời hạn đăng nhập không hợp lệ.');
    }

    return MobileLoginResponse(
      accessToken: accessToken,
      tokenType: tokenType,
      expiresAt: parsedExpiry,
      fullName: fullName,
    );
  }
}
