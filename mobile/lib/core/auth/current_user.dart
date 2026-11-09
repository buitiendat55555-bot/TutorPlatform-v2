import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';

/// Id người dùng đang đăng nhập (`null` nếu chưa). Mọi provider giữ dữ liệu
/// theo người dùng PHẢI `ref.watch` provider này để tự bỏ cache khi đổi tài
/// khoản (không lộ dữ liệu sang người đăng nhập sau, bài học S-M1 của web).
final currentUserIdProvider = Provider<String?>((ref) {
  final auth = ref.watch(authControllerProvider);
  return auth is AuthAuthenticated ? auth.user.id : null;
});
