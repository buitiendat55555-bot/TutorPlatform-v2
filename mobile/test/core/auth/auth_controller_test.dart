import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';

import '../../support/fake_http.dart';
import '../../support/test_backend.dart';

ProviderContainer _container(TestBackend backend) {
  final c = ProviderContainer(overrides: backend.overrides);
  addTearDown(c.dispose);
  return c;
}

/// Đọc controller và chờ phiên khôi phục xong (rời `AuthUnknown`).
Future<AuthState> _settled(ProviderContainer c) async {
  c.read(authControllerProvider);
  for (var i = 0; i < 50; i++) {
    await Future<void>.delayed(Duration.zero);
    final s = c.read(authControllerProvider);
    if (s is! AuthUnknown || s.offline) return s;
  }
  final last = c.read(authControllerProvider);
  return last;
}

void main() {
  group('khôi phục phiên lúc khởi động', () {
    test('không có tp.rt => khách, không gọi mạng', () async {
      final backend = TestBackend();
      final c = _container(backend);

      expect(await _settled(c), const AuthAnonymous());
      expect(backend.refresh.requests, isEmpty);
    });

    test(
      'có tp.rt => refresh, vào trạng thái đăng nhập, xoay vòng token',
      () async {
        final backend = TestBackend(refreshToken: 'rt-old')
          ..refreshHandler = (o) => jsonBody(
            authJson(access: 'a1', refresh: 'rt-new', roles: ['Tutor']),
          );
        final c = _container(backend);

        final state = await _settled(c);

        expect(state, isA<AuthAuthenticated>());
        expect((state as AuthAuthenticated).activeRole, AppRole.tutor);
        expect(backend.store.refreshToken, 'rt-new');
        expect(c.read(tokenRefresherProvider).accessToken, 'a1');
      },
    );

    test('refresh bị từ chối => khách, tp.rt bị xoá', () async {
      final backend = TestBackend(refreshToken: 'rt-old')
        ..refreshHandler = (o) => problemBody(401);
      final c = _container(backend);

      expect(await _settled(c), isA<AuthAnonymous>());
      expect(backend.store.refreshToken, isNull);
    });

    test('mất mạng => vẫn giữ tp.rt, báo offline để thử lại', () async {
      final backend = TestBackend(refreshToken: 'rt-old')
        ..refreshHandler = (o) => throw connectionError(o);
      final c = _container(backend);

      final state = await _settled(c);

      expect(state, const AuthUnknown(offline: true));
      expect(backend.store.refreshToken, 'rt-old');

      // Có mạng lại => thử lại thành công.
      backend.refreshHandler = (o) => jsonBody(authJson());
      await c.read(authControllerProvider.notifier).restore();
      expect(c.read(authControllerProvider), isA<AuthAuthenticated>());
    });
  });

  group('đăng nhập', () {
    test('thành công lưu tp.rt và vào đúng vai trò', () async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/login',
          (o) => jsonBody(authJson(refresh: 'rt-login', roles: ['Student'])),
        );
      final c = _container(backend);
      await _settled(c);

      await c.read(authControllerProvider.notifier).login('a@b.vn', 'Matkhau1');

      final state = c.read(authControllerProvider) as AuthAuthenticated;
      expect(state.activeRole, AppRole.student);
      expect(state.user.fullName, 'Nguyễn Minh Anh');
      expect(backend.store.refreshToken, 'rt-login');
      expect(c.read(tokenRefresherProvider).accessToken, 'access-1');
      expect(backend.api.requests.single.data, {
        'email': 'a@b.vn',
        'password': 'Matkhau1',
      });
    });

    test(
      'sai mật khẩu => AppException auth.invalid_credentials, vẫn là khách',
      () async {
        final backend = TestBackend()
          ..on(
            'POST /api/auth/login',
            (o) => problemBody(401, code: 'auth.invalid_credentials'),
          );
        final c = _container(backend);
        await _settled(c);

        await expectLater(
          c.read(authControllerProvider.notifier).login('a@b.vn', 'sai'),
          throwsA(
            isA<AppException>().having(
              (e) => e.code,
              'code',
              'auth.invalid_credentials',
            ),
          ),
        );
        expect(c.read(authControllerProvider), isA<AuthAnonymous>());
        expect(backend.store.refreshToken, isNull);
        // Đăng nhập sai không được kích hoạt refresh.
        expect(backend.refresh.requests, isEmpty);
      },
    );

    test(
      'nhiều vai trò: ưu tiên vai trò đã chọn lần trước (tp.role)',
      () async {
        final backend = TestBackend(role: 'Student')
          ..on(
            'POST /api/auth/login',
            (o) => jsonBody(authJson(roles: ['Student', 'Tutor'])),
          );
        final c = _container(backend);
        await _settled(c);

        await c.read(authControllerProvider.notifier).login('a@b.vn', 'x');

        expect(
          (c.read(authControllerProvider) as AuthAuthenticated).activeRole,
          AppRole.student,
        );
      },
    );

    test('nhiều vai trò, chưa chọn: Tutor trước Student', () async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/login',
          (o) => jsonBody(authJson(roles: ['Student', 'Tutor'])),
        );
      final c = _container(backend);
      await _settled(c);

      await c.read(authControllerProvider.notifier).login('a@b.vn', 'x');

      expect(
        (c.read(authControllerProvider) as AuthAuthenticated).activeRole,
        AppRole.tutor,
      );
    });
  });

  test('đổi vai trò lưu vào tp.role; vai trò không có thì bị bỏ qua', () async {
    final backend = TestBackend()
      ..on(
        'POST /api/auth/login',
        (o) => jsonBody(authJson(roles: ['Student', 'Tutor'])),
      );
    final c = _container(backend);
    await _settled(c);
    final controller = c.read(authControllerProvider.notifier);
    await controller.login('a@b.vn', 'x');

    await controller.switchRole(AppRole.student);
    expect(
      (c.read(authControllerProvider) as AuthAuthenticated).activeRole,
      AppRole.student,
    );
    expect(backend.store.role, 'Student');

    await controller.switchRole(AppRole.admin);
    expect(
      (c.read(authControllerProvider) as AuthAuthenticated).activeRole,
      AppRole.student,
    );
  });

  group('đăng xuất', () {
    test('xoá tp.rt và access token, gọi logout ở server', () async {
      final backend = TestBackend(refreshToken: 'rt-old')
        ..on('POST /api/auth/logout', (o) => jsonBody(null, status: 204))
        ..refreshHandler = (o) => jsonBody(authJson(refresh: 'rt-1'));
      final c = _container(backend);
      await _settled(c);

      await c.read(authControllerProvider.notifier).signOut();

      expect(c.read(authControllerProvider), const AuthAnonymous());
      expect(backend.store.refreshToken, isNull);
      expect(c.read(tokenRefresherProvider).accessToken, isNull);
      expect(backend.api.requests.last.data, {'refreshToken': 'rt-1'});
    });

    test(
      'logout gửi kèm Authorization Bearer của access token còn hạn',
      () async {
        final backend = TestBackend(refreshToken: 'rt-old')
          ..on('POST /api/auth/logout', (o) => jsonBody(null, status: 204))
          ..refreshHandler = (o) =>
              jsonBody(authJson(access: 'acc-live', refresh: 'rt-1'));
        final c = _container(backend);
        await _settled(c);

        await c.read(authControllerProvider.notifier).signOut();

        final logout = backend.api.requests.last;
        expect(logout.path, '/api/auth/logout');
        expect(logout.headers['Authorization'], 'Bearer acc-live');
        // Không refresh thêm vòng nào cho riêng logout.
        expect(backend.refresh.requests, hasLength(1));
      },
    );

    test('refresh đang chạy khi đăng xuất không làm phiên sống lại', () async {
      final backend = TestBackend(refreshToken: 'rt-old')
        ..on('POST /api/auth/logout', (o) => jsonBody(null, status: 204))
        ..refreshHandler = (o) => jsonBody(authJson(refresh: 'rt-1'));
      final c = _container(backend);
      await _settled(c);

      final gate = Completer<void>();
      backend.refreshHandler = (o) async {
        await gate.future;
        return jsonBody(authJson(access: 'zombie', refresh: 'rt-zombie'));
      };
      final refresher = c.read(tokenRefresherProvider);
      final inflight = refresher.refresh();
      await Future<void>.delayed(Duration.zero);

      await c.read(authControllerProvider.notifier).signOut();
      gate.complete();
      expect(await inflight, isNull);

      expect(c.read(authControllerProvider), const AuthAnonymous());
      expect(refresher.accessToken, isNull);
      expect(backend.store.refreshToken, isNull);
    });

    test('mất mạng khi gọi logout vẫn đăng xuất được', () async {
      final backend = TestBackend(refreshToken: 'rt-old')
        ..on('POST /api/auth/logout', (o) => throw connectionError(o))
        ..refreshHandler = (o) => jsonBody(authJson());
      final c = _container(backend);
      await _settled(c);

      await c.read(authControllerProvider.notifier).signOut();

      expect(c.read(authControllerProvider), const AuthAnonymous());
      expect(backend.store.refreshToken, isNull);
    });
  });

  test('refresh bị từ chối giữa phiên => khách kèm cờ phiên hết hạn', () async {
    final backend = TestBackend(refreshToken: 'rt-old')
      ..on('GET /api/users/me', (o) => problemBody(401))
      ..refreshHandler = (o) =>
          jsonBody(authJson(expiresIn: const Duration(seconds: 5)));
    final c = _container(backend);
    await _settled(c);
    backend.refreshHandler = (o) => problemBody(401);

    await expectLater(
      c.read(apiDioProvider).get<Object?>('/api/users/me'),
      throwsA(anything),
    );

    expect(
      c.read(authControllerProvider),
      const AuthAnonymous(sessionExpired: true),
    );
  });

  test('refreshProfile cập nhật vai trò từ /api/users/me', () async {
    final backend = TestBackend(refreshToken: 'rt-old')
      ..on(
        'GET /api/users/me',
        (o) => jsonBody({
          'id': '11111111-1111-1111-1111-111111111111',
          'email': 'minh@vidu.vn',
          'fullName': 'Tên mới',
          'roles': ['Student', 'Tutor'],
          'emailConfirmed': true,
          'createdAt': '2026-01-01T00:00:00Z',
        }),
      )
      ..refreshHandler = (o) => jsonBody(authJson(roles: ['Student']));
    final c = _container(backend);
    await _settled(c);

    await c.read(authControllerProvider.notifier).refreshProfile();

    final state = c.read(authControllerProvider) as AuthAuthenticated;
    expect(state.user.fullName, 'Tên mới');
    expect(state.roles, [AppRole.student, AppRole.tutor]);
  });
}
