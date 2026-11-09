@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_http.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh màn hình 390x844, sáng + tối, ghi vào `docs/screenshots/phase-6/`.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots
const _out = '../../../docs/screenshots/phase-6';

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(
      WidgetTester tester,
      String name, {
      required TestBackend backend,
      required String location,
    }) async {
      await pumpApp(
        tester,
        backend: backend,
        location: location,
        brightness: brightness,
      );
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/$name-$suffix.png'),
      );
    }

    testWidgets('dang-nhap $suffix', (tester) async {
      await shot(
        tester,
        'dang-nhap',
        backend: TestBackend(),
        location: '/dang-nhap',
      );
    });

    testWidgets('dang-ky $suffix', (tester) async {
      await shot(
        tester,
        'dang-ky',
        backend: TestBackend(),
        location: '/dang-ky',
      );
    });

    testWidgets('khung-chinh $suffix', (tester) async {
      await shot(
        tester,
        'khung-chinh',
        backend: TestBackend(refreshToken: 'rt')
          ..refreshHandler = (o) => jsonBody(authJson()),
        location: '/',
      );
    });

    testWidgets('tai-khoan $suffix', (tester) async {
      await shot(
        tester,
        'tai-khoan',
        backend: TestBackend(refreshToken: 'rt')
          ..refreshHandler = (o) =>
              jsonBody(authJson(roles: ['Student', 'Tutor'])),
        location: '/tai-khoan',
      );
    });
  }
}
