@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/classroom_harness.dart';
import '../support/fake_http.dart';
import '../support/fonts.dart';
import '../support/live_quiz_fixtures.dart';
import '../support/pump_app.dart';

/// Ảnh Đợt 16 — gia sư bấm "Mời khách (mã QR)" trong lớp (390x844, sáng +
/// tối): mã QR trên thẻ giấy trắng, mã 6 số, giờ hết hạn, khách đã vào.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/moi_khach_screenshots_test.dart
const _out = '../../../docs/screenshots/dot-16';

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';

    testApp('20-moi-khach-qr $suffix', (tester) async {
      final h = await enterRoom(
        tester,
        role: 'Tutor',
        group: true,
        brightness: dark ? Brightness.dark : Brightness.light,
      );
      h.backend.on(
        'GET /api/classroom/sessions/s-1/guest-invite',
        (_) => jsonBody({
          'sessionId': 's-1',
          'code': '482913',
          'joinPath': '/khach/482913',
          'joinUrl': 'http://192.168.1.5:5173/khach/482913',
          'presentUrl':
              'http://192.168.1.5:5173/trinh-chieu/482913#k=K7QM2XDP',
          'expiresAt': DateTime.utc(2030, 1, 7, 5, 30).toIso8601String(),
          'maxGuests': 10,
          'guests': ['Cô Lan', 'Thầy Minh', 'Chị Hà'],
        }),
      );
      await openClassTool(tester, 'Mời khách (mã QR)');
      await pumpFrames(tester, 8);
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/20-moi-khach-qr-$suffix.png'),
      );
    });
  }
}
