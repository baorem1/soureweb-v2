class MobileCourse {
  const MobileCourse({
    required this.id,
    required this.title,
    required this.shortDescription,
    required this.coverImage,
    required this.categoryName,
    required this.instructorName,
    required this.price,
    required this.originalPrice,
    required this.isFree,
    required this.level,
    required this.durationMinutes,
    required this.rating,
    required this.reviewCount,
    required this.isFeatured,
  });

  final int id;
  final String title;
  final String shortDescription;
  final String? coverImage;
  final String categoryName;
  final String instructorName;
  final double price;
  final double originalPrice;
  final bool isFree;
  final int level;
  final int durationMinutes;
  final double rating;
  final int reviewCount;
  final bool isFeatured;

  factory MobileCourse.fromJson(Map<String, dynamic> json) {
    return MobileCourse(
      id: _readInt(json, 'id'),
      title: _readString(json, 'title'),
      shortDescription: _readString(json, 'shortDescription'),
      coverImage: json['coverImage'] as String?,
      categoryName: _readString(json, 'categoryName'),
      instructorName: _readString(json, 'instructorName'),
      price: _readDouble(json, 'price'),
      originalPrice: _readDouble(json, 'originalPrice'),
      isFree: _readBool(json, 'isFree'),
      level: _readInt(json, 'level'),
      durationMinutes: _readInt(json, 'durationMinutes'),
      rating: _readDouble(json, 'rating'),
      reviewCount: _readInt(json, 'reviewCount'),
      isFeatured: _readBool(json, 'isFeatured'),
    );
  }
}

int _readInt(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is int) return value;
  throw FormatException('Course field "$key" is invalid.');
}

double _readDouble(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is num) return value.toDouble();
  throw FormatException('Course field "$key" is invalid.');
}

String _readString(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is String) return value;
  throw FormatException('Course field "$key" is invalid.');
}

bool _readBool(Map<String, dynamic> json, String key) {
  final value = json[key];
  if (value is bool) return value;
  throw FormatException('Course field "$key" is invalid.');
}
