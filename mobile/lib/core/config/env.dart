import 'package:flutter/foundation.dart';

/// Giá trị thô của `--dart-define=API_BASE_URL=...`. Mặc định trỏ tới máy host
/// từ Android emulator (10.0.2.2).
const String _rawApiBaseUrl = String.fromEnvironment(
  'API_BASE_URL',
  defaultValue: 'http://10.0.2.2:5080',
);

/// Bản release **thử trong mạng LAN** (`--dart-define=LAN_TEST=true`, Đợt 13):
/// cho phép `http` nhưng CHỈ tới IP nội bộ (máy chủ demo trong cùng Wi-Fi).
/// Bản release thường (trỏ cloud) không bật cờ này.
const bool lanTestBuild = bool.fromEnvironment('LAN_TEST');

/// IPv4 nội bộ (RFC 1918) hoặc địa chỉ host của máy ảo Android (10.0.2.2).
bool isPrivateLanHost(String host) {
  final parts = host.split('.');
  if (parts.length != 4) return false;
  final n = parts.map(int.tryParse).toList();
  if (n.any((p) => p == null || p < 0 || p > 255)) return false;
  final a = n[0]!;
  final b = n[1]!;
  return a == 10 || (a == 172 && b >= 16 && b <= 31) || (a == 192 && b == 168);
}

/// Kiểm tra base URL. Bản release BẮT BUỘC `https` (token đi qua đây); sai thì
/// dừng sớm với lỗi rõ ràng thay vì chạy với kênh không mã hoá. Ngoại lệ duy
/// nhất: bản thử LAN ([lanTest]) được dùng `http` tới IP nội bộ.
String validateApiBaseUrl(
  String url, {
  required bool release,
  bool lanTest = false,
}) {
  final uri = Uri.tryParse(url);
  if (uri == null || !uri.hasScheme || uri.host.isEmpty) {
    throw StateError('API_BASE_URL is invalid: "$url".');
  }
  final lanHttp = lanTest && uri.scheme == 'http' && isPrivateLanHost(uri.host);
  if (release && uri.scheme != 'https' && !lanHttp) {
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
  // Giá trị đến từ --dart-define nên không thừa dù mặc định là false.
  // ignore: avoid_redundant_argument_values
  lanTest: lanTestBuild,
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
