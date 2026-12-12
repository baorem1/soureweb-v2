class MobilePayment {
  const MobilePayment({
    required this.orderId,
    required this.amount,
    required this.checkoutUrl,
    required this.statusCode,
    required this.statusLabel,
  });

  final int orderId;
  final double amount;
  final String checkoutUrl;
  final String statusCode;
  final String statusLabel;

  factory MobilePayment.fromJson(Map<String, dynamic> json) {
    return MobilePayment(
      orderId: _readInt(json, 'orderId'),
      amount: _readDouble(json, 'amount'),
      checkoutUrl: _readString(json, 'checkoutUrl'),
      statusCode: _readString(json, 'statusCode'),
      statusLabel: _readString(json, 'statusLabel'),
    );
  }
}

int _readInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('Payment field "$key" is invalid.');
}

double _readDouble(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is num) return value.toDouble();
  throw FormatException('Payment field "$key" is invalid.');
}

String _readString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('Payment field "$key" is invalid.');
}
