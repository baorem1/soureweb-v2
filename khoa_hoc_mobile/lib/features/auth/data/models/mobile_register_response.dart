class MobileRegisterResponse {
  const MobileRegisterResponse({
    required this.message,
    required this.emailConfirmationRequired,
  });

  final String message;
  final bool emailConfirmationRequired;

  factory MobileRegisterResponse.fromJson(Map<String, dynamic> json) {
    final message = json['message'];
    final confirmationRequired = json['emailConfirmationRequired'];
    if (message is! String || confirmationRequired is! bool) {
      throw const FormatException('Phản hồi đăng ký không hợp lệ.');
    }

    return MobileRegisterResponse(
      message: message,
      emailConfirmationRequired: confirmationRequired,
    );
  }
}
