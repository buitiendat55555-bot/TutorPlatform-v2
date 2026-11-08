import 'package:flutter/foundation.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/features/auth/data/dto/auth_user.dart';

/// Trạng thái phiên của ứng dụng.
@immutable
sealed class AuthState {
  const new();
}

/// Đang khôi phục phiên lúc khởi động. [offline] = refresh gặp lỗi mạng, phiên
/// vẫn được giữ và người dùng có thể thử lại.
class AuthUnknown extends AuthState {
  const new({this.offline = false});

  final bool offline;

  @override
  bool operator ==(Object other) =>
      other is AuthUnknown && other.offline == offline;

  @override
  int get hashCode => Object.hash(AuthUnknown, offline);
}

/// Khách. [sessionExpired] = vừa bị đăng xuất vì phiên hết hạn.
class AuthAnonymous extends AuthState {
  const new({this.sessionExpired = false});

  final bool sessionExpired;

  @override
  bool operator ==(Object other) =>
      other is AuthAnonymous && other.sessionExpired == sessionExpired;

  @override
  int get hashCode => Object.hash(AuthAnonymous, sessionExpired);
}

class AuthAuthenticated extends AuthState {
  const new({required this.user, required this.activeRole});

  final AuthUser user;

  /// Vai trò đang dùng; luôn thuộc [roles].
  final AppRole activeRole;

  List<AppRole> get roles =>
      user.roles.map(AppRole.tryParse).whereType<AppRole>().toList();

  @override
  bool operator ==(Object other) =>
      other is AuthAuthenticated &&
      other.user == user &&
      other.activeRole == activeRole;

  @override
  int get hashCode => Object.hash(user, activeRole);
}
