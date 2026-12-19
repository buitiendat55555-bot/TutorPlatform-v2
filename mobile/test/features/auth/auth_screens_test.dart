import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/auth_layout.dart';

import '../../support/fake_http.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

Finder get _fields => find.byType(TextFormField);

Future<void> _enter(WidgetTester tester, Finder field, String text) async {
  await tester.enterText(field, text);
  await tester.pump();
}

Future<void> _tapButton(WidgetTester tester, String label) async {
  final button = find.widgetWithText(FilledButton, label);
  await tester.ensureVisible(button);
  await tester.tap(button);
  await tester.pumpAndSettle();
}

void main() {
  group('Đăng nhập', () {
    testWidgets('khách vào route bảo vệ => màn đăng nhập, next được giữ', (
      tester,
    ) async {
      final backend = TestBackend();
      final c = await pumpApp(tester, backend: backend, location: '/vi');

      expect(currentLocation(c), '/dang-nhap?next=%2Fvi');
      expect(find.text('Đăng nhập'), findsWidgets);
    });

    testWidgets('Đợt 12: tờ giấy form chạm đáy màn hình, không lỗi viền', (
      tester,
    ) async {
      await pumpApp(tester, backend: TestBackend(), location: '/dang-nhap');
      expect(tester.takeException(), isNull);
      final sheet = tester.widget<DecoratedBox>(
        find.byKey(AuthLayout.sheetKey),
      );
      final border = (sheet.decoration as BoxDecoration).border! as Border;
      // Không còn mép dưới cắt ngang; nền màn = màu tờ giấy nên tờ giấy
      // liền tới đáy màn hình.
      expect(border.bottom, BorderSide.none);
      expect(border.left, BorderSide.none);
      final scaffold = tester.widget<Scaffold>(find.byType(Scaffold).first);
      expect(
        scaffold.backgroundColor,
        (sheet.decoration as BoxDecoration).color,
      );
    });

    testWidgets('validate email và mật khẩu trước khi gọi mạng', (
      tester,
    ) async {
      final backend = TestBackend();
      await pumpApp(tester, backend: backend, location: '/dang-nhap');

      await _tapButton(tester, 'Đăng nhập');
      expect(find.text('Vui lòng nhập email.'), findsOneWidget);
      expect(find.text('Vui lòng nhập mật khẩu.'), findsOneWidget);

      await _enter(tester, _fields.at(0), 'khong-phai-email');
      await _tapButton(tester, 'Đăng nhập');
      expect(find.text('Email chưa đúng định dạng.'), findsOneWidget);
      expect(
        backend.api.requests.where((r) => r.path.startsWith('/api/auth')),
        isEmpty,
      );
    });

    testWidgets('đăng nhập đúng => lưu tp.rt và vào trang chủ theo vai trò', (
      tester,
    ) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/login',
          (o) => jsonBody(authJson(refresh: 'rt-x', roles: ['Tutor'])),
        );
      final c = await pumpApp(tester, backend: backend, location: '/dang-nhap');

      await _enter(tester, _fields.at(0), 'gia.su@vidu.vn');
      await _enter(tester, _fields.at(1), 'Matkhau1');
      await _tapButton(tester, 'Đăng nhập');

      expect(backend.store.refreshToken, 'rt-x');
      expect(currentLocation(c), '/gia-su-cua-toi');
    });

    testWidgets('đăng nhập từ route bảo vệ => quay lại đúng next', (
      tester,
    ) async {
      final backend = TestBackend()
        ..on('POST /api/auth/login', (o) => jsonBody(authJson()));
      final c = await pumpApp(tester, backend: backend, location: '/tin-nhan');
      expect(currentLocation(c), startsWith('/dang-nhap?next='));

      await _enter(tester, _fields.at(0), 'a@b.vn');
      await _enter(tester, _fields.at(1), 'Matkhau1');
      await _tapButton(tester, 'Đăng nhập');

      expect(currentLocation(c), '/tin-nhan');
    });

    testWidgets('sai mật khẩu => thông báo tiếng Việt, ở lại màn đăng nhập', (
      tester,
    ) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/login',
          (o) => problemBody(401, code: 'auth.invalid_credentials'),
        );
      final c = await pumpApp(tester, backend: backend, location: '/dang-nhap');

      await _enter(tester, _fields.at(0), 'a@b.vn');
      await _enter(tester, _fields.at(1), 'sai-mat-khau');
      await _tapButton(tester, 'Đăng nhập');

      expect(find.text('Email hoặc mật khẩu không đúng.'), findsOneWidget);
      expect(currentLocation(c), '/dang-nhap');
      expect(backend.store.refreshToken, isNull);
    });

    testWidgets('chưa xác nhận email => nút gửi lại email', (tester) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/login',
          (o) => problemBody(403, code: 'auth.email_not_confirmed'),
        )
        ..on(
          'POST /api/auth/resend-confirmation',
          (o) => jsonBody(null, status: 204),
        );
      await pumpApp(tester, backend: backend, location: '/dang-nhap');

      await _enter(tester, _fields.at(0), 'a@b.vn');
      await _enter(tester, _fields.at(1), 'Matkhau1');
      await _tapButton(tester, 'Đăng nhập');

      final resend = find.widgetWithText(
        OutlinedButton,
        'Gửi lại email xác nhận',
      );
      expect(resend, findsOneWidget);
      await tester.tap(resend);
      await tester.pumpAndSettle();

      expect(backend.api.requests.last.path, '/api/auth/resend-confirmation');
      expect(backend.api.requests.last.data, {'email': 'a@b.vn'});
      expect(find.textContaining('Đã gửi lại email xác nhận'), findsOneWidget);
    });

    testWidgets('mất mạng => câu thông báo mất kết nối', (tester) async {
      final backend = TestBackend()
        ..on('POST /api/auth/login', (o) => throw connectionError(o));
      await pumpApp(tester, backend: backend, location: '/dang-nhap');

      await _enter(tester, _fields.at(0), 'a@b.vn');
      await _enter(tester, _fields.at(1), 'Matkhau1');
      await _tapButton(tester, 'Đăng nhập');

      expect(find.textContaining('Không kết nối được máy chủ'), findsOneWidget);
    });

    testWidgets('nút hiện/ẩn mật khẩu hoạt động', (tester) async {
      await pumpApp(tester, backend: TestBackend(), location: '/dang-nhap');

      EditableText field() => tester.widget<EditableText>(
        find.descendant(of: _fields.at(1), matching: find.byType(EditableText)),
      );
      expect(field().obscureText, isTrue);
      await tester.tap(find.byTooltip('Hiện mật khẩu'));
      await tester.pump();
      expect(field().obscureText, isFalse);
    });

    testWidgets('phiên hết hạn giữa chừng => thông báo ở màn đăng nhập', (
      tester,
    ) async {
      final backend = TestBackend(refreshToken: 'rt-old')
        ..refreshHandler = (o) => jsonBody(
          authJson(expiresIn: const Duration(seconds: 5), roles: ['Student']),
        );
      final c = await pumpApp(tester, backend: backend, location: '/tai-khoan');
      expect(currentLocation(c), '/tai-khoan');

      backend.refreshHandler = (o) => problemBody(401);
      await tester.runAsync(() => c.read(tokenRefresherProvider).refresh());
      await tester.pumpAndSettle();

      expect(currentLocation(c), startsWith('/dang-nhap'));
      expect(find.textContaining('Phiên đăng nhập đã hết hạn'), findsOneWidget);
    });
  });
}
