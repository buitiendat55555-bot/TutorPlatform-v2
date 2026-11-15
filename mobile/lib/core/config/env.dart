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
    throw StateError('API_BASE_URL is invalid: "$url".');
  }
  if (release && uri.scheme != 'https') {
    throw StateError(
      'Release builds require an https:// API_BASE_URL (got "$url"). '
      'Rebuild with --dart-define=API_BASE_URL=https://<host>.',
    );
  }
  return url;
}

/// Base URL của backend, đã kiểm tra (xem [validateApiBaseUrl]).
final String apiBaseUrl = validateApiBaseUrl(
  _rawApiBaseUrl,
  release: kReleaseMode,
);

/// Ghép đường dẫn tương đối của API (vd. `/api/tutors/{id}/avatar?v=3`) với
/// base URL; URL tuyệt đối được giữ nguyên.
String resolveApiUrl(String path) {
  final uri = Uri.tryParse(path);
  if (uri != null && uri.hasScheme) return path;
  final base = apiBaseUrl.endsWith('/')
      ? apiBaseUrl.substring(0, apiBaseUrl.length - 1)
      : apiBaseUrl;
  return path.startsWith('/') ? '$base$path' : '$base/$path';
}

/// OAuth client ID loại **Web** của Google (id công khai, không phải bí mật):
/// `--dart-define=GOOGLE_SERVER_CLIENT_ID=...`. Để trống thì ẩn nút
/// "Đăng nhập bằng Google". Android còn cần OAuth client loại Android khai
/// đúng package + SHA-1 của khoá ký (xem docs/VIEC-CUA-TOI.md).
const String googleServerClientId = String.fromEnvironment(
  'GOOGLE_SERVER_CLIENT_ID',
);
