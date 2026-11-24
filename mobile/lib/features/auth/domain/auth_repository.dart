import 'dart:typed_data';

import 'package:tutorplatform/features/auth/data/dto/auth_response.dart';
import 'package:tutorplatform/features/auth/data/dto/current_user.dart';

/// Các thao tác xác thực với backend. Mọi lỗi được ném dưới dạng
/// `AppException`.
abstract class AuthRepository {
  Future<AuthResponse> login({required String email, required String password});

  /// Trả `true` nếu máy chủ đã tự xác nhận email (chưa cấu hình gửi email).
  Future<bool> register({
    required String email,
    required String password,
    required String fullName,
    required String role,
  });

  /// `POST /api/auth/google`: tài khoản mới nhận [role] (Student/Tutor), tài
  /// khoản đã có giữ nguyên vai trò.
  Future<AuthResponse> loginWithGoogle({required String idToken, String? role});

  Future<void> resendConfirmation(String email);

  Future<void> forgotPassword(String email);

  /// Thu hồi chuỗi refresh token ở server (endpoint yêu cầu Bearer nên cần
  /// [accessToken]); lỗi mạng bị nuốt.
  Future<void> logout(String refreshToken, {String? accessToken});

  Future<CurrentUser> me();

  /// `PUT /api/users/me/avatar` (multipart `file`); trả `avatarUrl` mới.
  Future<String> uploadAvatar(Uint8List bytes, String fileName);

  /// `DELETE /api/users/me/avatar`.
  Future<void> deleteAvatar();
}
