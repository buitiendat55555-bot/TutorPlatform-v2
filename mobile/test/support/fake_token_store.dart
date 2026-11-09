import 'package:tutorplatform/core/auth/token_store.dart';

/// `TokenStore` trong bộ nhớ cho test (thay `flutter_secure_storage`).
class FakeTokenStore implements TokenStore {
  new({this.refreshToken, this.role});

  String? refreshToken;
  String? role;

  @override
  Future<String?> readRefreshToken() async => refreshToken;

  @override
  Future<void> writeRefreshToken(String token) async => refreshToken = token;

  @override
  Future<String?> readRole() async => role;

  @override
  Future<void> writeRole(String value) async => role = value;

  @override
  Future<void> clearRefreshToken() async => refreshToken = null;
}
