class MobileOrderItem {
  const MobileOrderItem({
    required this.courseId,
    required this.courseTitle,
    required this.unitPrice,
  });

  final int courseId;
  final String courseTitle;
  final double unitPrice;

  factory MobileOrderItem.fromJson(Map<String, dynamic> json) {
    return MobileOrderItem(
      courseId: _readInt(json, 'courseId'),
      courseTitle: _readString(json, 'courseTitle'),
      unitPrice: _readDouble(json, 'unitPrice'),
    );
  }
}

class MobileOrder {
  const MobileOrder({
    required this.id,
    required this.orderedAt,
    required this.totalAmount,
    required this.statusCode,
    required this.statusLabel,
    required this.paymentMethod,
    required this.note,
    required this.items,
  });

  final int id;
  final DateTime orderedAt;
  final double totalAmount;
  final String statusCode;
  final String statusLabel;
  final String paymentMethod;
  final String? note;
  final List<MobileOrderItem> items;

  factory MobileOrder.fromJson(Map<String, dynamic> json) {
    final itemsJson = json['items'];
    final orderedAtValue = json['orderedAt'];
    if (itemsJson is! List<dynamic> || orderedAtValue is! String) {
      throw const FormatException('Order data is invalid.');
    }

    final orderedAt = DateTime.tryParse(orderedAtValue);
    if (orderedAt == null) {
      throw const FormatException('Order date is invalid.');
    }

    return MobileOrder(
      id: _readInt(json, 'id'),
      orderedAt: orderedAt,
      totalAmount: _readDouble(json, 'totalAmount'),
      statusCode: _readString(json, 'statusCode'),
      statusLabel: _readString(json, 'statusLabel'),
      paymentMethod: _readString(json, 'paymentMethod'),
      note: _readNullableString(json, 'note'),
      items: itemsJson
          .map((item) => MobileOrderItem.fromJson(_readObject(item)))
          .toList(growable: false),
    );
  }
}

Map<String, dynamic> _readObject(Object? value) {
  if (value is Map<String, dynamic>) return value;
  throw const FormatException('Order item is invalid.');
}

int _readInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('Order field "$key" is invalid.');
}

double _readDouble(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is num) return value.toDouble();
  throw FormatException('Order field "$key" is invalid.');
}

String _readString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('Order field "$key" is invalid.');
}

String? _readNullableString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value == null || value is String) return value as String?;
  throw FormatException('Order field "$key" is invalid.');
}
