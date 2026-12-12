@Tags(['screenshots'])
library;

import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Màn khởi động (đang khôi phục phiên) — màn đầu tiên hội đồng thấy khi mở
/// app. Ghi `docs/screenshots/dot-10/mobile-khoi-dong-<sang|toi>-<stage>.png`.
///
///   flutter test --run-skipped --tags screenshots --update-goldens \
///     --dart-define=SHOT_STAGE=truoc test/screenshots/khoi_dong_screenshots_test.dart
const _out = '../../../docs/screenshots/dot-10';
const _stage = String.fromEnvironment('SHOT_STAGE', defaultValue: 'sau');

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';

    testWidgets('khoi-dong $suffix', (tester) async {
      // Refresh treo ⇒ app đứng ở màn khởi động.
      final pending = Completer<Never>();
      await pumpApp(
        tester,
        backend: TestBackend(refreshToken: 'rt')
          ..refreshHandler = (_) => pending.future,
        location: '/',
        brightness: dark ? Brightness.dark : Brightness.light,
        settle: false,
      );
      await tester.pump(const Duration(milliseconds: 300));
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-khoi-dong-$suffix-$_stage.png'),
      );
    });
  }
}
