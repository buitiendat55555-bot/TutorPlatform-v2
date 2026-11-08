import 'package:flutter/foundation.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

/// Nơi lưu phần phiên cần bền qua lần mở app (ADR 0011): refresh token
/// (`tp.rt`) và vai trò đang dùng (`tp.role`, chỉ là tiện lợi giao diện).
/// Access token KHÔNG bao giờ được lưu, chỉ nằm trong bộ nhớ.
abstract class TokenStore {
  Future<String?> readRefreshToken();
  Future<void> writeRefreshToken(String token);
  Future<String?> readRole();
  Future<void> writeRole(String role);

  /// Xoá refresh token (đăng xuất / phiên bị từ chối). Giữ lại vai trò.
  Future<void> clearRefreshToken();
}

/// Cài đặt bằng `flutter_secure_storage` (Keystore/Keychain). Mọi thao tác bọc
/// try/catch: keystore hỏng (vd. sau khi khôi phục máy) ⇒ coi như chưa đăng
/// nhập, không làm app chết.
class SecureTokenStore implements TokenStore {
  new([FlutterSecureStorage? storage])
    : _storage =
          storage ??
          const FlutterSecureStorage(
            iOptions: IOSOptions(
              accessibility: KeychainAccessibility.first_unlock_this_device,
            ),
          );

  static const refreshTokenKey = 'tp.rt';
  static const roleKey = 'tp.role';

  final FlutterSecureStorage _storage;

  Future<String?> _read(String key) async {
    try {
      return await _storage.read(key: key);
    } on Object catch (e) {
      debugPrint('TokenStore: không đọc được $key (${e.runtimeType})');
      return null;
    }
  }

  Future<void> _write(String key, String value) async {
    try {
      await _storage.write(key: key, value: value);
    } on Object catch (e) {
      debugPrint('TokenStore: không ghi được $key (${e.runtimeType})');
    }
  }

  @override
  Future<String?> readRefreshToken() => _read(refreshTokenKey);

  @override
  Future<void> writeRefreshToken(String token) =>
      _write(refreshTokenKey, token);

  @override
  Future<String?> readRole() => _read(roleKey);

  @override
  Future<void> writeRole(String role) => _write(roleKey, role);

  @override
  Future<void> clearRefreshToken() async {
    try {
      await _storage.delete(key: refreshTokenKey);
    } on Object catch (e) {
      debugPrint('TokenStore: không xoá được token (${e.runtimeType})');
    }
  }
}
