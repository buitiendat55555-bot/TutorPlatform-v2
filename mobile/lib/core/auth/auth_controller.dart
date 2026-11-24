import 'dart:async';
import 'dart:typed_data';

import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/push/push_registration.dart';
import 'package:tutorplatform/features/auth/data/auth_providers.dart';
import 'package:tutorplatform/features/auth/data/dto/auth_response.dart';
import 'package:tutorplatform/features/auth/data/dto/auth_user.dart';
import 'package:tutorplatform/features/auth/data/google_id_token_source.dart';

part 'auth_controller.g.dart';

/// Phiên đăng nhập của ứng dụng (ADR 0011).
///
/// Access token chỉ ở bộ nhớ (trong `TokenRefresher`), refresh token ở secure
/// storage. Provider dữ liệu của người dùng nên `ref.watch` id người dùng từ
/// controller này để tự làm mới khi đổi tài khoản.
@Riverpod(keepAlive: true)
class AuthController extends _$AuthController {
  @override
  AuthState build() {
    // Chạy sau khi provider khởi tạo xong để được phép ghi `state`.
    unawaited(Future<void>.microtask(restore));
    return const AuthUnknown();
  }

  /// Khôi phục phiên lúc khởi động: có `tp.rt` ⇒ refresh (lấy luôn thông tin
  /// người dùng trong phản hồi). Lỗi mạng giữ nguyên token.
  Future<void> restore() async {
    final store = ref.read(tokenStoreProvider);
    final refreshToken = await store.readRefreshToken();
    if (refreshToken == null) {
      state = const AuthAnonymous();
      return;
    }
    state = const AuthUnknown();
    try {
      final token = await ref.read(tokenRefresherProvider).refresh();
      if (token == null && state is! AuthAnonymous) {
        state = const AuthAnonymous();
      }
    } on AppException {
      state = const AuthUnknown(offline: true);
    }
  }

  Future<void> login(String email, String password) async {
    final auth = await ref
        .read(authRepositoryProvider)
        .login(email: email, password: password);
    await ref.read(tokenRefresherProvider).setSession(auth);
    await _apply(auth.user);
  }

  /// Đăng nhập bằng Google. Trả `false` khi người dùng đóng hộp thoại chọn
  /// tài khoản (không phải lỗi). [role] chỉ dùng khi Google tạo tài khoản mới.
  Future<bool> loginWithGoogle({AppRole? role}) async {
    final idToken = await ref.read(googleIdTokenSourceProvider).obtainIdToken();
    if (idToken == null) return false;
    final auth = await ref
        .read(authRepositoryProvider)
        .loginWithGoogle(idToken: idToken, role: role?.wireName);
    await ref.read(tokenRefresherProvider).setSession(auth);
    await _apply(auth.user);
    return true;
  }

  Future<bool> register({
    required String email,
    required String password,
    required String fullName,
    required AppRole role,
  }) => ref
      .read(authRepositoryProvider)
      .register(
        email: email,
        password: password,
        fullName: fullName,
        role: role.wireName,
      );

  Future<void> resendConfirmation(String email) =>
      ref.read(authRepositoryProvider).resendConfirmation(email);

  Future<void> forgotPassword(String email) =>
      ref.read(authRepositoryProvider).forgotPassword(email);

  /// Gọi bởi `TokenRefresher` sau mỗi lần refresh thành công.
  Future<void> onSessionRefreshed(AuthResponse auth) {
    final current = state;
    // Phản hồi refresh không kèm ảnh: giữ ảnh đã biết của cùng người dùng.
    final keep = current is AuthAuthenticated && current.user.id == auth.user.id
        ? current.user.avatarUrl
        : null;
    return _apply(auth.user.copyWith(avatarUrl: auth.user.avatarUrl ?? keep));
  }

  /// Đổi ảnh đại diện (PNG/JPEG/WebP <= 2 MB; server kiểm lại); lỗi ném ra.
  Future<void> changeAvatar(Uint8List bytes, String fileName) async {
    final url = await ref
        .read(authRepositoryProvider)
        .uploadAvatar(bytes, fileName);
    _setAvatar(url);
  }

  Future<void> removeAvatar() async {
    await ref.read(authRepositoryProvider).deleteAvatar();
    _setAvatar(null);
  }

  void _setAvatar(String? url) {
    final current = state;
    if (current is! AuthAuthenticated) return;
    state = AuthAuthenticated(
      user: current.user.copyWith(avatarUrl: url),
      activeRole: current.activeRole,
    );
  }

  /// Gọi bởi `TokenRefresher` khi refresh token bị từ chối.
  void onRefreshRejected() {
    state = AuthAnonymous(sessionExpired: state is AuthAuthenticated);
  }

  /// Đăng xuất: xoá cục bộ trước (giao diện đổi ngay), rồi thu hồi ở server.
  Future<void> signOut() async {
    // Gỡ token đẩy khi còn phiên (cần Bearer); lỗi bị nuốt, tối đa 3 giây.
    await ref.read(pushRegistrationProvider).stop();
    final store = ref.read(tokenStoreProvider);
    final refresher = ref.read(tokenRefresherProvider);
    // Lấy access token còn hạn TRƯỚC khi xoá (logout cần Bearer). Refresh lỗi
    // hoặc chậm thì dùng token hiện có; không chặn việc đăng xuất cục bộ.
    String? accessToken;
    try {
      accessToken = await refresher.validAccessToken().timeout(
        const Duration(seconds: 3),
      );
    } on Object {
      accessToken = refresher.accessToken;
    }
    final refreshToken = await store.readRefreshToken();
    refresher.clearMemory();
    await store.clearRefreshToken();
    state = const AuthAnonymous();
    if (refreshToken != null) {
      await ref
          .read(authRepositoryProvider)
          .logout(refreshToken, accessToken: accessToken);
    }
  }

  /// Đổi vai trò đang dùng (người có nhiều vai trò).
  Future<void> switchRole(AppRole role) async {
    final current = state;
    if (current is! AuthAuthenticated || !current.roles.contains(role)) return;
    await ref.read(tokenStoreProvider).writeRole(role.wireName);
    state = AuthAuthenticated(user: current.user, activeRole: role);
  }

  /// Làm mới thông tin người dùng từ `GET /api/users/me`; lỗi bị bỏ qua.
  Future<void> refreshProfile() async {
    final current = state;
    if (current is! AuthAuthenticated) return;
    try {
      final me = await ref.read(authRepositoryProvider).me();
      if (state is! AuthAuthenticated) return;
      await _apply(
        AuthUser(
          id: me.id,
          email: me.email,
          fullName: me.fullName,
          roles: me.roles,
          avatarUrl: me.avatarUrl,
        ),
      );
    } on AppException {
      // Giữ thông tin cũ.
    }
  }

  Future<void> _apply(AuthUser user) async {
    final roles = user.roles
        .map(AppRole.tryParse)
        .whereType<AppRole>()
        .toList();
    if (roles.isEmpty) {
      await signOut();
      return;
    }
    final current = state;
    var active =
        current is AuthAuthenticated && roles.contains(current.activeRole)
        ? current.activeRole
        : null;
    if (active == null) {
      final stored = AppRole.tryParse(
        await ref.read(tokenStoreProvider).readRole(),
      );
      active = stored != null && roles.contains(stored)
          ? stored
          // Ưu tiên Admin > Tutor > Student khi chưa chọn (như web).
          : (roles.contains(AppRole.admin)
                ? AppRole.admin
                : roles.contains(AppRole.tutor)
                ? AppRole.tutor
                : roles.first);
    }
    state = AuthAuthenticated(user: user, activeRole: active);
  }
}
