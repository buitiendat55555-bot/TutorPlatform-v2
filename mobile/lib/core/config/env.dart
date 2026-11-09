import 'package:flutter/foundation.dart';

/// Giá trị thô của `--dart-define=API_BASE_URL=...`. Mặc định trỏ tới máy host
/// từ Android emulator (10.0.2.2).
const String _rawApiBaseUrl = String.fromEnvironment(
  'API_BASE_URL',
  defaultValue: 'http://10.0.2.2:5080',
);

/// Kiểm tra base URL. Bản release BẮT BUỘC `https` (token đi qua đây); sai thì
/// dừng sớm với lỗi rõ ràng thay vì chạy với kênh không mã hoá.
String validateApiBaseUrl(String url, {required bool release}) {
  final uri = Uri.tryParse(url);
  if (uri == null || !uri.hasScheme || uri.host.isEmpty) {
    throw StateError('API_BASE_URL không hợp lệ: "$url".');
  }
  if (release && uri.scheme != 'https') {
    throw StateError(
      'Bản release yêu cầu API_BASE_URL dạng https:// (đang là "$url"). '
      'Build lại với --dart-define=API_BASE_URL=https://<host>.',
    );
  }
  return url;
}

/// Base URL của backend, đã kiểm tra (xem [validateApiBaseUrl]).
final String apiBaseUrl = validateApiBaseUrl(
  _rawApiBaseUrl,
  release: kReleaseMode,
);
