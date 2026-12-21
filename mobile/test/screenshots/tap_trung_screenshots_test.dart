@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_ai.dart';
import '../support/focus_fixtures.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';

/// Ảnh Đợt 4 — học tập trung (390x844, sáng + tối): màn đầu có vườn, cây
/// đang lớn (giữa phiên, gần xong), xong phiên +XP, cây héo vì rời app.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/tap_trung_screenshots_test.dart
const _out = '../../../docs/screenshots/dot-4-tap-trung';

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    Future<FocusRig> open(WidgetTester tester) async {
      final r = FocusRig(
        repository: FakeFocusRepository(
          garden: sampleGarden(),
          completedToday: 2,
          xpLeft: 2,
        ),
      );
      r.repository
        ..totalMinutes = 125
        ..totalXp = 75;
      await pumpApp(
        tester,
        backend: aiBackend(),
        location: '/tap-trung',
        extra: r.overrides,
        brightness: brightness,
      );
      return r;
    }

    Future<FocusRig> grow(WidgetTester tester, Duration elapsed) async {
      final rig = await open(tester);
      await tester.tap(find.text('Bắt đầu 25 phút'));
      await tester.pump();
      rig.clock.advance(elapsed);
      await tester.pump(const Duration(seconds: 1));
      return rig;
    }

    testApp('man-dau $suffix', (tester) async {
      await open(tester);
      await shot('man-dau');
    });

    testApp('dang-lon $suffix', (tester) async {
      await grow(tester, const Duration(minutes: 11, seconds: 18));
      await shot('dang-lon');
      await tester.tap(find.text('Bỏ cuộc'));
      await tester.pumpAndSettle();
    });

    testApp('gan-xong $suffix', (tester) async {
      await grow(tester, const Duration(minutes: 24, seconds: 12));
      await shot('gan-xong');
    });

    testApp('xong $suffix', (tester) async {
      final rig = await grow(tester, const Duration(minutes: 24));
      rig.clock.advance(const Duration(minutes: 1));
      await tester.pump(const Duration(seconds: 1));
      await tester.pumpAndSettle();
      await shot('xong');
    });

    testApp('heo $suffix', (tester) async {
      final rig = await grow(tester, const Duration(minutes: 14));
      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.paused);
      rig.clock.advance(const Duration(seconds: 47));
      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.resumed);
      await tester.pumpAndSettle();
      await shot('heo');
    });
  }
}
