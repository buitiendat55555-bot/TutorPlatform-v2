@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh Đợt 17 (390x844, sáng + tối): hướng dẫn nhanh lần đầu mở app (3 trang).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/dot17_screenshots_test.dart
const _out = '../../../docs/screenshots/dot-17';

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';

    testWidgets('01-huong-dan-lan-dau $suffix', (tester) async {
      final backend = TestBackend()..onboardingStore.value = false;
      await pumpApp(
        tester,
        backend: backend,
        brightness: dark ? Brightness.dark : Brightness.light,
      );
      for (var page = 1; page <= 3; page++) {
        await expectLater(
          find.byType(MaterialApp),
          matchesGoldenFile('$_out/01-huong-dan-$page-$suffix.png'),
        );
        if (page < 3) {
          await tester.tap(find.text('Tiếp'));
          await tester.pumpAndSettle();
        }
      }
    });
  }
}
