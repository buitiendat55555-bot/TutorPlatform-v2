import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

TestBackend _backend({String role = 'Student'}) =>
    TestBackend(refreshToken: 'rt', role: role)
      ..refreshHandler = ((o) => jsonBody(authJson(roles: [role])))
      ..on('GET /api/catalog/subjects', (_) => jsonBody(<Object?>[]))
      ..on('GET /api/catalog/grade-levels', (_) => jsonBody(<Object?>[]))
      ..on('GET /api/tutors', (_) => jsonBody(paged(const [])));

/// Màn giữ chỗ không gọi API; chỉ còn các request của trang chủ lúc khởi động.
void _expectNoAiCalls(TestBackend b) {
  const home = {
    '/api/catalog/subjects',
    '/api/catalog/grade-levels',
    '/api/tutors',
    '/api/notifications/unread-count',
  };
  expect(
    b.api.requests.map((r) => r.path).where((p) => !home.contains(p)),
    isEmpty,
  );
}

void main() {
  testApp('thẻ Trợ giảng AI ở Khám phá mở màn "sắp ra mắt"', (tester) async {
    final b = _backend();
    await pumpApp(tester, backend: b, location: '/');
    expect(find.text('Trợ giảng AI'), findsOneWidget);
    expect(find.text('Sắp ra mắt'), findsOneWidget);

    final before = b.api.requests.length;
    await tester.ensureVisible(find.text('Trợ giảng AI'));
    await tester.tap(find.text('Trợ giảng AI'));
    await tester.pumpAndSettle();

    expect(find.text('Trợ giảng AI đang được chuẩn bị'), findsOneWidget);
    expect(find.text('Hỏi đáp từng bước'), findsOneWidget);
    expect(find.text('Hỏi bằng giọng nói'), findsOneWidget);
    // Không có request mạng nào (nhất là tới AI) khi mở màn.
    expect(b.api.requests.length, before);
    expect(b.api.requests.any((r) => r.path.contains('ai')), isFalse);
  });

  testApp('/tro-giang không gọi API nào', (tester) async {
    final b = _backend();
    await pumpApp(tester, backend: b, location: '/tro-giang');
    expect(find.text('Trợ giảng AI đang được chuẩn bị'), findsOneWidget);
    _expectNoAiCalls(b);
  });

  testApp('khách (chưa đăng nhập) cũng xem được màn giữ chỗ', (tester) async {
    final b = TestBackend();
    await pumpApp(tester, backend: b, location: '/tro-giang');
    expect(find.text('Trợ giảng AI đang được chuẩn bị'), findsOneWidget);
    _expectNoAiCalls(b);
  });

  testApp('chế độ tối dựng không lỗi', (tester) async {
    await pumpApp(
      tester,
      backend: _backend(),
      location: '/tro-giang',
      brightness: Brightness.dark,
    );
    expect(tester.takeException(), isNull);
    await tester.scrollUntilVisible(find.text('Tìm gia sư trong lúc chờ'), 200);
    expect(find.text('Tìm gia sư trong lúc chờ'), findsOneWidget);
  });
}
