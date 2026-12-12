import '../config/app_config.dart';

abstract final class ImageUrlResolver {
  static String? resolve(String? path) {
    final value = path?.trim();
    if (value == null || value.isEmpty) return null;

    final baseUri = Uri.tryParse(AppConfig.apiBaseUrl.trim());
    if (baseUri == null) return null;

    final imageUri = Uri.tryParse(value);
    if (imageUri == null) return null;

    if (!imageUri.hasScheme) {
      return baseUri.resolveUri(imageUri).toString();
    }

    final host = imageUri.host.toLowerCase();
    final isLocalBackend =
        host == 'localhost' || host == '127.0.0.1' || host == '::1';
    if (isLocalBackend) {
      return baseUri
          .resolve(imageUri.path)
          .replace(query: imageUri.query.isEmpty ? null : imageUri.query)
          .toString();
    }

    return imageUri.toString();
  }
}
