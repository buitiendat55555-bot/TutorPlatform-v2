import 'package:flutter/foundation.dart';
import 'package:google_sign_in/google_sign_in.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/config/env.dart';

part 'google_id_token_source.g.dart';

/// Lấy Google ID token để gửi `POST /api/auth/google`. Tách thành interface để
/// test thay bằng bản giả (không gọi Google thật).
abstract class GoogleIdTokenSource {
  /// Có cấu hình `GOOGLE_SERVER_CLIENT_ID` hay không; không thì ẩn nút.
  bool get enabled;

  /// Mở hộp thoại chọn tài khoản. Trả `null` nếu người dùng đóng hộp thoại;
  /// ném lỗi khi cấu hình sai hoặc không lấy được token.
  Future<String?> obtainIdToken();
}

class GoogleSignInTokenSource implements GoogleIdTokenSource {
  new({this.serverClientId = googleServerClientId});

  final String serverClientId;
  Future<void>? _init;

  @override
  bool get enabled => serverClientId.isNotEmpty;

  @override
  Future<String?> obtainIdToken() async {
    if (!enabled) return null;
    _init ??= GoogleSignIn.instance.initialize(serverClientId: serverClientId);
    await _init;
    try {
      final account = await GoogleSignIn.instance.authenticate();
      final idToken = account.authentication.idToken;
      if (idToken == null || idToken.isEmpty) {
        throw StateError('Google returned no ID token.');
      }
      return idToken;
    } on GoogleSignInException catch (e) {
      if (e.code == GoogleSignInExceptionCode.canceled ||
          e.code == GoogleSignInExceptionCode.interrupted) {
        return null;
      }
      debugPrint('Google sign-in failed: ${e.code}');
      rethrow;
    }
  }
}

@Riverpod(keepAlive: true)
GoogleIdTokenSource googleIdTokenSource(Ref ref) => GoogleSignInTokenSource();
