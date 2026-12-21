import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/pump_app.dart';
import '../support/test_backend.dart';

void main() {
  testWidgets('khởi động: có tên app, lời giới thiệu và trạng thái phiên', (
    tester,
  ) async {
    final pending = Completer<Never>();
    await pumpApp(
      tester,
      backend: TestBackend(refreshToken: 'rt')
        ..refreshHandler = (_) => pending.future,
      location: '/',
      settle: false,
    );
    await tester.pump(const Duration(milliseconds: 300));
    expect(find.text('Gia Sư Việt'), findsOneWidget);
    expect(find.textContaining('trợ giảng AI chạy cục bộ'), findsOneWidget);
    expect(find.text('Đang kiểm tra phiên đăng nhập…'), findsOneWidget);
    expect(find.byType(LinearProgressIndicator), findsOneWidget);
  });
}
