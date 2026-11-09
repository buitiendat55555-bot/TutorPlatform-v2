@Tags(['contract'])
library;

import 'dart:io';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/config/env.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/auth/data/auth_api.dart';

/// Contract test đăng xuất với **backend thật**: logout có Bearer phải thu hồi
/// refresh token ở server (refresh bằng token cũ ⇒ 401).
///
/// Chạy: DEMO_PASSWORD=... flutter test --run-skipped --tags contract \
///   --dart-define=API_BASE_URL=http://localhost:5080 test/contract
final String _email =
    Platform.environment['DEMO_STUDENT'] ??
    'minhanh.nguyen@demo.tutorplatform.local';

void main() {
  setUpAll(() => HttpOverrides.global = null);

  late Dio dio;
  late AuthApi api;
  late String password;

  setUp(() {
    dio = Dio(BaseOptions(baseUrl: apiBaseUrl));
    api = AuthApi(dio);
    final p = Platform.environment['DEMO_PASSWORD'];
    expect(p, isNotNull, reason: 'Đặt biến môi trường DEMO_PASSWORD');
    password = p!;
  });

  Future<int?> refreshStatus(String refreshToken) async {
    try {
      await dio.post<Object?>(
        '/api/auth/refresh',
        data: {'refreshToken': refreshToken},
      );
      return 200;
    } on DioException catch (e) {
      return AppException.from(e).status;
    }
  }

  test('logout có Bearer ⇒ refresh token cũ bị thu hồi (401)', () async {
    final auth = await api.login(email: _email, password: password);
    expect(
      await refreshStatus(auth.refreshToken),
      200,
      reason: 'sanity: refresh dùng được trước khi đăng xuất',
    );
    // Refresh xoay vòng ⇒ lấy bản mới nhất để đăng xuất.
    final fresh = await api.login(email: _email, password: password);

    await api.logout(fresh.refreshToken, accessToken: fresh.accessToken);

    expect(await refreshStatus(fresh.refreshToken), 401);
  });

  test('logout KHÔNG Bearer bị từ chối ⇒ token vẫn sống (lỗi cũ)', () async {
    final auth = await api.login(email: _email, password: password);

    await api.logout(auth.refreshToken); // không accessToken

    expect(
      await refreshStatus(auth.refreshToken),
      200,
      reason:
          'không Bearer ⇒ server không thu hồi (endpoint RequireAuthorization)',
    );
    // Dọn: thu hồi đúng cách.
    final again = await api.login(email: _email, password: password);
    await api.logout(again.refreshToken, accessToken: again.accessToken);
  });
}
