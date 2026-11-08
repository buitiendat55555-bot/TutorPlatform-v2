import 'dart:async';

import 'package:dio/dio.dart';
import 'package:tutorplatform/core/auth/token_store.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/auth/data/dto/auth_response.dart';

/// Giữ access token trong bộ nhớ và làm mới nó (ADR 0011, tương đương W2 web).
///
/// - **Single-flight**: mọi lời gọi [refresh] đồng thời dùng chung một Future.
/// - Gọi `/api/auth/refresh` bằng [Dio] riêng, không interceptor (tránh đệ quy).
/// - Chỉ 400/401/403 nghĩa là refresh token không còn dùng được ⇒ xoá phiên và
///   gọi [onRejected]. Lỗi mạng/5xx/429 ném [AppException] và GIỮ refresh token.
class TokenRefresher {
  new({
    required this._dio,
    required this._store,
    DateTime Function()? clock,
    this.proactiveWindow = const Duration(seconds: 60),
  }) : _clock = clock ?? DateTime.now;

  final Dio _dio;
  final TokenStore _store;
  final DateTime Function() _clock;

  /// Làm mới chủ động khi access token còn ít hơn khoảng này.
  final Duration proactiveWindow;

  /// Gọi sau mỗi lần refresh thành công (để cập nhật người dùng).
  FutureOr<void> Function(AuthResponse response)? onRefreshed;

  /// Gọi khi máy chủ từ chối refresh token (phiên hết hạn/bị thu hồi).
  void Function()? onRejected;

  String? _accessToken;
  DateTime? _expiresAt;
  Future<String?>? _inflight;

  String? get accessToken => _accessToken;

  /// Lưu phiên mới (đăng nhập hoặc refresh thành công).
  Future<void> setSession(AuthResponse auth) async {
    _accessToken = auth.accessToken;
    _expiresAt = auth.accessTokenExpiresAt;
    await _store.writeRefreshToken(auth.refreshToken);
  }

  /// Quên access token (đăng xuất); không đụng tới storage.
  void clearMemory() {
    _accessToken = null;
    _expiresAt = null;
  }

  bool get _isFresh {
    final expires = _expiresAt;
    if (_accessToken == null || expires == null) return false;
    return expires.difference(_clock().toUtc()) > proactiveWindow;
  }

  /// Access token còn dùng được; làm mới nếu sắp hết hạn và còn refresh token.
  /// `null` nếu chưa đăng nhập.
  Future<String?> validAccessToken() async {
    if (_isFresh) return _accessToken;
    if (_accessToken == null && await _store.readRefreshToken() == null) {
      return null;
    }
    return await refresh();
  }

  /// Làm mới nếu token đã gửi lên ([usedToken]) vẫn là token hiện hành; nếu
  /// một request khác vừa làm mới xong thì dùng luôn token mới.
  Future<String?> refreshIfStale(String? usedToken) {
    final current = _accessToken;
    if (current != null && current != usedToken && _isFresh) {
      return Future.value(current);
    }
    return refresh();
  }

  /// Làm mới (single-flight). Trả access token mới, `null` nếu bị từ chối
  /// hoặc không có refresh token. Ném [AppException] khi lỗi tạm thời.
  Future<String?> refresh() {
    final running = _inflight;
    if (running != null) return running;
    final future = _doRefresh().whenComplete(() => _inflight = null);
    _inflight = future;
    return future;
  }

  Future<String?> _doRefresh() async {
    final refreshToken = await _store.readRefreshToken();
    if (refreshToken == null) return null;
    try {
      final response = await _dio.post<Object?>(
        '/api/auth/refresh',
        data: {'refreshToken': refreshToken},
      );
      final auth = AuthResponse.fromJson(
        (response.data! as Map).cast<String, Object?>(),
      );
      await setSession(auth);
      await onRefreshed?.call(auth);
      return auth.accessToken;
    } on DioException catch (e) {
      final error = AppException.from(e);
      if (error.status == 400 || error.status == 401 || error.status == 403) {
        clearMemory();
        await _store.clearRefreshToken();
        onRejected?.call();
        return null;
      }
      throw error;
    }
  }
}
