@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';

import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Bước Xem lại có mã giảm giá (390x844, sáng + tối).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots/coupon_screenshots_test.dart
const _out = '../../../docs/screenshots/ma-giam-gia';

final _now = DateTime.utc(2029, 12, 30, 17);

TestBackend _backend() => TestBackend(refreshToken: 'rt')
  ..refreshHandler = ((o) => jsonBody(authJson()))
  ..on('GET /api/tutors/t-1', (_) => jsonBody(tutorDetailJson()))
  ..on('GET /api/tutors/t-1/busy', (_) => jsonBody(<Object?>[]))
  ..on(
    'POST /api/coupons/validate',
    (_) => jsonBody({
      'valid': true,
      'code': 'CHAOBAN10',
      'kind': 'Percent',
      'value': 10,
      'discountAmount': 37500,
      'finalAmount': 337500,
      'reason': null,
      'message': null,
    }),
  );

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    testApp('xem lai co ma $suffix', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(),
        location: '/dat-lich/t-1',
        brightness: dark ? Brightness.dark : Brightness.light,
        extra: [nowProvider.overrideWithValue(() => _now)],
      );
      await tester.tap(find.text('Toán'));
      await tester.tap(find.text('Học online'));
      await tester.pump();
      await tester.tap(find.widgetWithText(FilledButton, 'Tiếp tục'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('19:00'));
      await tester.pump();
      await tester.tap(find.widgetWithText(FilledButton, 'Tiếp tục'));
      await tester.pumpAndSettle();
      await tester.enterText(find.byType(TextField), 'CHAOBAN10');
      await tester.pump();
      await tester.tap(find.widgetWithText(OutlinedButton, 'Áp dụng'));
      await pumpFrames(tester);
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-xem-lai-co-ma-$suffix.png'),
      );
    });
  }
}
