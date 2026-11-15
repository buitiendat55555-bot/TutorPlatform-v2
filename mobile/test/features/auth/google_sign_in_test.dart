import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/auth/data/google_id_token_source.dart';

import '../../support/fake_http.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

class _FakeGoogle implements GoogleIdTokenSource {
  _FakeGoogle({this.enabled = true, this.token = 'google-id-token'});

  @override
  final bool enabled;
  final String? token;
  int calls = 0;

  @override
  Future<String?> obtainIdToken() async {
    calls++;
    return token;
  }
}

Future<void> _tapGoogle(WidgetTester tester) async {
  final button = find.widgetWithText(OutlinedButton, 'Tiếp tục với Google');
  await tester.ensureVisible(button);
  await tester.tap(button);
  await tester.pumpAndSettle();
}

void main() {
  group('Đăng nhập bằng Google', () {
    testWidgets('chưa cấu hình client id => không hiện nút', (tester) async {
      await pumpApp(
        tester,
        backend: TestBackend(),
        location: '/dang-nhap',
        extra: [
          googleIdTokenSourceProvider.overrideWithValue(
            _FakeGoogle(enabled: false),
          ),
        ],
      );
      expect(find.text('Tiếp tục với Google'), findsNothing);
    });

    testWidgets('đăng nhập: gửi ID token, vào trang chủ theo vai trò', (
      tester,
    ) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/google',
          (o) => jsonBody(authJson(refresh: 'rt-g', roles: ['Tutor'])),
        );
      final google = _FakeGoogle();
      final c = await pumpApp(
        tester,
        backend: backend,
        location: '/dang-nhap',
        extra: [googleIdTokenSourceProvider.overrideWithValue(google)],
      );

      await _tapGoogle(tester);

      final request = backend.api.requests.singleWhere(
        (r) => r.path == '/api/auth/google',
      );
      expect(request.data, {'idToken': 'google-id-token', 'role': null});
      expect(backend.store.refreshToken, 'rt-g');
      expect(currentLocation(c), '/gia-su-cua-toi');
    });

    testWidgets('đóng hộp thoại chọn tài khoản => không gọi API, không lỗi', (
      tester,
    ) async {
      final backend = TestBackend();
      await pumpApp(
        tester,
        backend: backend,
        location: '/dang-nhap',
        extra: [
          googleIdTokenSourceProvider.overrideWithValue(
            _FakeGoogle(token: null),
          ),
        ],
      );

      await _tapGoogle(tester);

      expect(
        backend.api.requests.where((r) => r.path == '/api/auth/google'),
        isEmpty,
      );
      expect(find.text('Không xác minh được tài khoản Google.'), findsNothing);
    });

    testWidgets('server từ chối token => hiện thông báo tiếng Việt', (
      tester,
    ) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/google',
          (o) => problemBody(401, code: 'auth.invalid_google_token'),
        );
      await pumpApp(
        tester,
        backend: backend,
        location: '/dang-nhap',
        extra: [googleIdTokenSourceProvider.overrideWithValue(_FakeGoogle())],
      );

      await _tapGoogle(tester);

      expect(
        find.text('Không xác minh được tài khoản Google.'),
        findsOneWidget,
      );
    });

    testWidgets('màn đăng ký: gửi vai trò đã chọn cho tài khoản mới', (
      tester,
    ) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/google',
          (o) => jsonBody(authJson(refresh: 'rt-g', roles: ['Tutor'])),
        );
      await pumpApp(
        tester,
        backend: backend,
        location: '/dang-ky',
        extra: [googleIdTokenSourceProvider.overrideWithValue(_FakeGoogle())],
      );

      await tester.tap(find.text('Tôi muốn dạy'));
      await tester.pump();
      await _tapGoogle(tester);

      final request = backend.api.requests.singleWhere(
        (r) => r.path == '/api/auth/google',
      );
      expect((request.data as Map)['role'], 'Tutor');
    });
  });
}
