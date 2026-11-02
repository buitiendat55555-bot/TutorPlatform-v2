/// Base URL của backend, truyền qua
/// `--dart-define=API_BASE_URL=...`. Mặc định trỏ tới máy host từ Android
/// emulator (10.0.2.2).
const String apiBaseUrl = String.fromEnvironment(
  'API_BASE_URL',
  defaultValue: 'http://10.0.2.2:5080',
);
