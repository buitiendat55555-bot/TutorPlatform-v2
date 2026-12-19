import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/features/account/presentation/account_screen.dart';
import 'package:tutorplatform/features/account/presentation/widgets/role_switcher.dart';

import '../../support/fake_http.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

TestBackend _signedIn(List<String> roles, {String? role}) =>
    TestBackend(refreshToken: 'rt-old', role: role)
      ..on('POST /api/auth/logout', (o) => jsonBody(null, status: 204))
      ..refreshHandler = (o) => jsonBody(authJson(roles: roles));

void main() {
  testWidgets('khôi phục phiên lúc khởi động => vào thẳng trang chủ', (
    tester,
  ) async {
    final c = await pumpApp(tester, backend: _signedIn(['Student']));
    expect(c.read(authControllerProvider), isA<AuthAuthenticated>());
    expect(currentLocation(c), '/');
  });

  testWidgets('không có tp.rt => khách ở trang chủ, có nút đăng nhập', (
    tester,
  ) async {
    final c = await pumpApp(tester, backend: TestBackend());
    expect(c.read(authControllerProvider), isA<AuthAnonymous>());
    expect(find.widgetWithText(FilledButton, 'Đăng nhập'), findsOneWidget);
  });

  testWidgets('mất mạng lúc khởi động => màn thử lại, giữ phiên', (
    tester,
  ) async {
    final backend = TestBackend(refreshToken: 'rt-old')
      ..refreshHandler = (o) => throw connectionError(o);
    final c = await pumpApp(tester, backend: backend);

    expect(find.text('Chưa kết nối được máy chủ'), findsOneWidget);
    expect(backend.store.refreshToken, 'rt-old');

    backend.refreshHandler = (o) => jsonBody(authJson());
    await tester.tap(find.text('Thử lại'));
    await tester.pumpAndSettle();
    expect(c.read(authControllerProvider), isA<AuthAuthenticated>());
    expect(currentLocation(c), '/');
  });

  group('Tài khoản', () {
    testWidgets('hiện thông tin; học viên một vai trò không có đổi vai trò', (
      tester,
    ) async {
      await pumpApp(
        tester,
        backend: _signedIn(['Student']),
        location: '/tai-khoan',
      );

      expect(find.text('Nguyễn Minh Anh'), findsOneWidget);
      // Đợt 17: email hiển thị có ký tự ngắt dòng vô hình (breakableEmail).
      expect(find.text(breakableEmail('minh@vidu.vn')), findsOneWidget);
      // Đợt 12: vai trò là nhãn trong đầu trang, không phải thẻ như ô nhập.
      expect(
        find.descendant(
          of: find.byType(RoleChip),
          matching: find.text('Học viên'),
        ),
        findsOneWidget,
      );
      expect(find.byType(RoleSwitcher), findsNothing);
      expect(find.text('Đổi vai trò'), findsNothing);
    });

    testWidgets('đăng xuất => xoá tp.rt, về màn đăng nhập', (tester) async {
      final backend = _signedIn(['Student']);
      final c = await pumpApp(tester, backend: backend, location: '/tai-khoan');

      // Trang tài khoản dài hơn màn hình (thêm mục Lớp học nhóm): cuộn tới nút.
      await tester.ensureVisible(find.text('Đăng xuất'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Đăng xuất'));
      await tester.pumpAndSettle();

      expect(backend.store.refreshToken, isNull);
      expect(c.read(authControllerProvider), isA<AuthAnonymous>());
      expect(currentLocation(c), '/dang-nhap');
      expect(
        backend.api.requests.any((r) => r.path == '/api/auth/logout'),
        isTrue,
      );
    });

    testWidgets('nhiều vai trò: đổi sang Gia sư => tab và trang chủ gia sư', (
      tester,
    ) async {
      final backend = _signedIn(['Student', 'Tutor'], role: 'Student');
      final c = await pumpApp(tester, backend: backend, location: '/tai-khoan');

      expect(find.text('Khám phá'), findsOneWidget);
      expect(find.text('Đổi vai trò'), findsOneWidget);

      await tester.tap(find.text('Gia sư').last);
      await tester.pumpAndSettle();

      expect(backend.store.role, 'Tutor');
      expect(currentLocation(c), '/gia-su-cua-toi');
      expect(
        (c.read(authControllerProvider) as AuthAuthenticated).activeRole,
        AppRole.tutor,
      );
      expect(find.text('Tổng quan'), findsWidgets);
      expect(find.text('Lịch dạy'), findsWidgets);
    });
  });

  group('Khung chính theo vai trò', () {
    testWidgets('học viên: 5 tab', (tester) async {
      await pumpApp(tester, backend: _signedIn(['Student']));
      for (final label in [
        'Khám phá',
        'Lịch học',
        'Tin nhắn',
        'Ví',
        'Tài khoản',
      ]) {
        expect(
          find.descendant(
            of: find.byType(NavigationBar),
            matching: find.text(label),
          ),
          findsOneWidget,
          reason: label,
        );
      }
    });

    testWidgets('gia sư: tab gia sư', (tester) async {
      final c = await pumpApp(tester, backend: _signedIn(['Tutor']));
      expect(currentLocation(c), '/gia-su-cua-toi');
      for (final label in [
        'Tổng quan',
        'Lịch dạy',
        'Tin nhắn',
        'Ví',
        'Tài khoản',
      ]) {
        expect(
          find.descendant(
            of: find.byType(NavigationBar),
            matching: find.text(label),
          ),
          findsOneWidget,
          reason: label,
        );
      }
    });

    testWidgets('chạm tab Ví => đổi tab', (tester) async {
      final c = await pumpApp(tester, backend: _signedIn(['Student']));
      await tester.tap(
        find.descendant(
          of: find.byType(NavigationBar),
          matching: find.text('Ví'),
        ),
      );
      await tester.pumpAndSettle();
      expect(currentLocation(c), '/vi');
    });

    testWidgets('học viên mở route gia sư => màn không có quyền', (
      tester,
    ) async {
      final c = await pumpApp(
        tester,
        backend: _signedIn(['Student']),
        location: '/gia-su-cua-toi',
      );
      expect(currentLocation(c), '/khong-co-quyen');
      expect(find.text('Bạn không có quyền xem trang này'), findsOneWidget);
    });

    testWidgets('quản trị => màn dùng trên web + đăng xuất', (tester) async {
      final c = await pumpApp(tester, backend: _signedIn(['Admin']));
      expect(currentLocation(c), '/quan-tri');
      expect(find.text('Quản trị dùng trên web'), findsOneWidget);
      expect(find.byType(NavigationBar), findsNothing);
      expect(find.text('Đăng xuất'), findsOneWidget);
    });
  });
}
