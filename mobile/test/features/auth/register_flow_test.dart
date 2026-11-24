import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_http.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

Finder get _fields => find.byType(TextFormField);

Future<void> _enter(WidgetTester tester, int index, String text) async {
  await tester.enterText(_fields.at(index), text);
  await tester.pump();
}

Future<void> _submit(WidgetTester tester, String label) async {
  final button = find.widgetWithText(FilledButton, label);
  await tester.ensureVisible(button);
  await tester.tap(button);
  await tester.pumpAndSettle();
}

void main() {
  group('Đăng ký', () {
    testWidgets('validate: họ tên, email, mật khẩu theo chính sách', (
      tester,
    ) async {
      final backend = TestBackend();
      await pumpApp(tester, backend: backend, location: '/dang-ky');

      await _submit(tester, 'Tạo tài khoản');
      expect(find.text('Họ và tên cần từ 2 đến 100 ký tự.'), findsOneWidget);
      expect(find.text('Vui lòng nhập email.'), findsOneWidget);
      expect(find.text('Vui lòng nhập mật khẩu.'), findsOneWidget);

      await _enter(tester, 2, 'matkhaudai');
      await _submit(tester, 'Tạo tài khoản');
      expect(find.text('Mật khẩu cần có ít nhất một chữ số.'), findsOneWidget);
      await _enter(tester, 2, 'ab1');
      await _submit(tester, 'Tạo tài khoản');
      expect(find.text('Mật khẩu cần ít nhất 8 ký tự.'), findsOneWidget);
      expect(
        backend.api.requests.where((r) => r.path.startsWith('/api/auth')),
        isEmpty,
      );
    });

    testWidgets('thành công => gửi đúng vai trò, sang màn kiểm tra email', (
      tester,
    ) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/register',
          (o) => jsonBody({'id': 'x'}, status: 201),
        );
      final c = await pumpApp(tester, backend: backend, location: '/dang-ky');

      await tester.tap(find.text('Tôi muốn dạy'));
      await tester.pump();
      await _enter(tester, 0, 'Trần Văn Hùng');
      await _enter(tester, 1, 'hung@vidu.vn');
      await _enter(tester, 2, 'Matkhau123');
      await _submit(tester, 'Tạo tài khoản');

      expect(
        backend.api.requests
            .where((r) => r.path.startsWith('/api/auth'))
            .single
            .data,
        {
          'email': 'hung@vidu.vn',
          'password': 'Matkhau123',
          'fullName': 'Trần Văn Hùng',
          'role': 'Tutor',
        },
      );
      expect(currentLocation(c), startsWith('/kiem-tra-email'));
      expect(find.textContaining('hung@vidu.vn'), findsOneWidget);
    });

    testWidgets('server đã tự xác nhận email => màn "Tài khoản đã sẵn sàng"', (
      tester,
    ) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/register',
          (o) => jsonBody({'id': 'x', 'emailConfirmed': true}, status: 201),
        );
      final c = await pumpApp(tester, backend: backend, location: '/dang-ky');

      await _enter(tester, 0, 'Trần Văn Hùng');
      await _enter(tester, 1, 'hung@vidu.vn');
      await _enter(tester, 2, 'Matkhau123');
      await _submit(tester, 'Tạo tài khoản');

      expect(currentLocation(c), contains('confirmed=1'));
      expect(find.text('Tài khoản đã sẵn sàng'), findsOneWidget);
      expect(find.textContaining('Kiểm tra email'), findsNothing);
    });

    testWidgets('lỗi server theo trường đổ vào đúng ô', (tester) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/register',
          (o) => problemBody(
            400,
            errors: {
              'Password': ['Mật khẩu quá yếu từ server'],
            },
          ),
        );
      final c = await pumpApp(tester, backend: backend, location: '/dang-ky');

      await _enter(tester, 0, 'Trần Văn Hùng');
      await _enter(tester, 1, 'hung@vidu.vn');
      await _enter(tester, 2, 'Matkhau123');
      await _submit(tester, 'Tạo tài khoản');

      expect(find.text('Mật khẩu quá yếu từ server'), findsOneWidget);
      expect(currentLocation(c), '/dang-ky');
    });

    testWidgets('email đã dùng => báo ngay ở ô email', (tester) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/register',
          (o) => problemBody(409, code: 'auth.email_taken'),
        );
      await pumpApp(tester, backend: backend, location: '/dang-ky');

      await _enter(tester, 0, 'Trần Văn Hùng');
      await _enter(tester, 1, 'hung@vidu.vn');
      await _enter(tester, 2, 'Matkhau123');
      await _submit(tester, 'Tạo tài khoản');

      expect(find.text('Email này đã được dùng để đăng ký.'), findsOneWidget);
    });
  });

  group('Kiểm tra email', () {
    testWidgets('gửi lại email xác nhận', (tester) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/resend-confirmation',
          (o) => jsonBody(null, status: 204),
        );
      await pumpApp(
        tester,
        backend: backend,
        location: '/kiem-tra-email?email=a%40b.vn',
      );

      final resend = find.widgetWithText(OutlinedButton, 'Gửi lại email');
      await tester.ensureVisible(resend);
      await tester.tap(resend);
      await tester.pumpAndSettle();

      expect(
        backend.api.requests
            .where((r) => r.path.startsWith('/api/auth'))
            .single
            .data,
        {'email': 'a@b.vn'},
      );
      expect(find.text('Đã gửi lại email xác nhận.'), findsOneWidget);
    });
  });

  group('Quên mật khẩu', () {
    testWidgets('gửi email => màn xác nhận đã gửi', (tester) async {
      final backend = TestBackend()
        ..on(
          'POST /api/auth/forgot-password',
          (o) => jsonBody(null, status: 204),
        );
      await pumpApp(tester, backend: backend, location: '/quen-mat-khau');

      await _submit(tester, 'Gửi liên kết');
      expect(find.text('Vui lòng nhập email.'), findsOneWidget);

      await _enter(tester, 0, 'a@b.vn');
      await _submit(tester, 'Gửi liên kết');

      expect(
        backend.api.requests
            .where((r) => r.path.startsWith('/api/auth'))
            .single
            .data,
        {'email': 'a@b.vn'},
      );
      expect(find.text('Đã gửi hướng dẫn'), findsOneWidget);
    });

    testWidgets('429 => thông báo thao tác quá nhanh', (tester) async {
      final backend = TestBackend()
        ..on('POST /api/auth/forgot-password', (o) => problemBody(429));
      await pumpApp(tester, backend: backend, location: '/quen-mat-khau');

      await _enter(tester, 0, 'a@b.vn');
      await _submit(tester, 'Gửi liên kết');

      expect(find.textContaining('Thao tác quá nhanh'), findsOneWidget);
    });
  });
}
