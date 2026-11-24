import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/network/auth_interceptor.dart';
import 'package:tutorplatform/features/account/domain/avatar_rules.dart';
import 'package:tutorplatform/features/auth/data/dto/auth_response.dart';
import 'package:tutorplatform/features/auth/data/dto/current_user.dart';
import 'package:tutorplatform/features/auth/domain/auth_repository.dart';

/// Gọi các endpoint `/api/auth/*` và `/api/users/me`.
class AuthApi implements AuthRepository {
  new(this._dio);

  final Dio _dio;

  Future<T> _guard<T>(Future<T> Function() call) async {
    try {
      return await call();
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  Map<String, Object?> _json(Response<Object?> response) =>
      (response.data! as Map).cast<String, Object?>();

  @override
  Future<AuthResponse> login({
    required String email,
    required String password,
  }) => _guard(() async {
    final response = await _dio.post<Object?>(
      '/api/auth/login',
      data: {'email': email, 'password': password},
      options: AuthInterceptor.publicOptions(),
    );
    return AuthResponse.fromJson(_json(response));
  });

  @override
  Future<AuthResponse> loginWithGoogle({
    required String idToken,
    String? role,
  }) => _guard(() async {
    final response = await _dio.post<Object?>(
      '/api/auth/google',
      data: {'idToken': idToken, 'role': role},
      options: AuthInterceptor.publicOptions(),
    );
    return AuthResponse.fromJson(_json(response));
  });

  @override
  Future<bool> register({
    required String email,
    required String password,
    required String fullName,
    required String role,
  }) => _guard(() async {
    final response = await _dio.post<Object?>(
      '/api/auth/register',
      data: {
        'email': email,
        'password': password,
        'fullName': fullName,
        'role': role,
      },
      options: AuthInterceptor.publicOptions(),
    );
    final data = response.data;
    return data is Map && data['emailConfirmed'] == true;
  });

  @override
  Future<void> resendConfirmation(String email) => _guard(() async {
    await _dio.post<Object?>(
      '/api/auth/resend-confirmation',
      data: {'email': email},
      options: AuthInterceptor.publicOptions(),
    );
  });

  @override
  Future<void> forgotPassword(String email) => _guard(() async {
    await _dio.post<Object?>(
      '/api/auth/forgot-password',
      data: {'email': email},
      options: AuthInterceptor.publicOptions(),
    );
  });

  @override
  Future<void> logout(String refreshToken, {String? accessToken}) async {
    try {
      // Bearer gắn tay + skipAuth: interceptor không refresh/thử lại vòng (token
      // trong bộ nhớ đã bị xoá nên không thể để nó tự gắn).
      await _dio.post<Object?>(
        '/api/auth/logout',
        data: {'refreshToken': refreshToken},
        options: AuthInterceptor.publicOptions().copyWith(
          headers: accessToken == null
              ? null
              : <String, Object?>{'Authorization': 'Bearer $accessToken'},
        ),
      );
    } on DioException {
      // Đăng xuất cục bộ vẫn phải thành công khi mất mạng.
    }
  }

  @override
  Future<CurrentUser> me() => _guard(() async {
    final response = await _dio.get<Object?>('/api/users/me');
    return CurrentUser.fromJson(_json(response));
  });

  @override
  Future<String> uploadAvatar(Uint8List bytes, String fileName) =>
      _guard(() async {
        final response = await _dio.put<Object?>(
          '/api/users/me/avatar',
          data: FormData.fromMap({
            'file': MultipartFile.fromBytes(
              bytes,
              filename: fileName,
              contentType: DioMediaType.parse(avatarMimeType(fileName)),
            ),
          }),
        );
        return _json(response)['avatarUrl']! as String;
      });

  @override
  Future<void> deleteAvatar() => _guard(() async {
    await _dio.delete<Object?>('/api/users/me/avatar');
  });
}
