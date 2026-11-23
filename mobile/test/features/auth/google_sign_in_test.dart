import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/features/auth/data/google_id_token_source.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/auth_layout.dart';

import '../../support/fake_http.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

class _FakeGoogle implements GoogleIdTokenSource {
  new({this.enabled = true, this.token = 'google-id-token'});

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

    testWidgets(
      'lỗi mạng => báo mất kết nối, nút dùng lại được, thử lại thành công',
      (tester) async {
        var fail = true;
        final backend = TestBackend()
          ..on('POST /api/auth/google', (o) {
            if (fail) throw connectionError(o);
            return jsonBody(authJson(refresh: 'rt-g2'));
          });
        final c = await pumpApp(
          tester,
          backend: backend,
          location: '/dang-nhap',
          extra: [googleIdTokenSourceProvider.overrideWithValue(_FakeGoogle())],
        );

        await _tapGoogle(tester);
        expect(find.byType(FormAlert), findsOneWidget);
        expect(
          tester.widget<OutlinedButton>(find.byType(OutlinedButton)).onPressed,
          isNotNull,
        );
        expect(backend.store.refreshToken, isNull);

        fail = false;
        await _tapGoogle(tester);
        expect(find.byType(FormAlert), findsNothing);
        expect(backend.store.refreshToken, 'rt-g2');
        expect(currentLocation(c), '/');
      },
    );

    testWidgets('429 => thông báo thao tác quá nhanh, không lưu phiên', (
      tester,
    ) async {
      final backend = TestBackend()
        ..on('POST /api/auth/google', (o) => problemBody(429));
      await pumpApp(
        tester,
        backend: backend,
        location: '/dang-nhap',
        extra: [googleIdTokenSourceProvider.overrideWithValue(_FakeGoogle())],
      );

      await _tapGoogle(tester);

      expect(find.text(ErrorMessages.tooManyRequests), findsOneWidget);
      expect(backend.store.refreshToken, isNull);
    });

    testWidgets(
      'nguồn token ném lỗi (cấu hình sai) => hiện lỗi, không gọi API',
      (tester) async {
        final backend = TestBackend();
        await pumpApp(
          tester,
          backend: backend,
          location: '/dang-nhap',
          extra: [
            googleIdTokenSourceProvider.overrideWithValue(_ThrowingGoogle()),
          ],
        );

        await _tapGoogle(tester);

        expect(find.byType(FormAlert), findsOneWidget);
        expect(
          backend.api.requests.where((r) => r.path == '/api/auth/google'),
          isEmpty,
        );
      },
    );
  });

  group('GoogleSignInTokenSource', () {
    test('không có client id => enabled=false và không mở hộp thoại', () async {
      final source = GoogleSignInTokenSource();
      expect(source.enabled, isFalse);
      expect(await source.obtainIdToken(), isNull);
    });

    test('có client id => enabled=true', () {
      final source = GoogleSignInTokenSource(serverClientId: 'x.apps.google');
      expect(source.enabled, isTrue);
    });
  });
}

class _ThrowingGoogle implements GoogleIdTokenSource {
  new();

  @override
  bool get enabled => true;

  @override
  Future<String?> obtainIdToken() async => throw StateError('no id token');
}
