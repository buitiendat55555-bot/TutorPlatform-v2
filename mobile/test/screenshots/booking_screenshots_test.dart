@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/features/payments/data/payments_api.dart';

import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh đặt lịch (3 bước), thanh toán và kết quả (390x844, sáng + tối).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots
const _out = '../../../docs/screenshots/phase-6';

/// Thứ Hai 31/12/2029 00:00 giờ VN.
final _now = DateTime.utc(2029, 12, 30, 17);

TestBackend _backend({
  String paymentStatus = 'Succeeded',
}) => TestBackend(refreshToken: 'rt')
  ..refreshHandler = ((o) => jsonBody(authJson()))
  ..on(
    'GET /api/tutors/t-1',
    (_) => jsonBody(
      tutorDetailJson(
        availability: [
          {
            'dayOfWeek': 'Monday',
            'startTime': '17:00:00',
            'endTime': '21:30:00',
          },
          {
            'dayOfWeek': 'Wednesday',
            'startTime': '18:00:00',
            'endTime': '21:00:00',
          },
          {
            'dayOfWeek': 'Saturday',
            'startTime': '08:00:00',
            'endTime': '11:30:00',
          },
        ],
      ),
    ),
  )
  ..on(
    'GET /api/tutors/t-1/busy',
    (_) => jsonBody([
      {'startsAt': '2029-12-31T12:30:00Z', 'endsAt': '2029-12-31T13:30:00Z'},
    ]),
  )
  ..on(
    'GET /api/bookings/b-1',
    (_) => jsonBody(
      bookingJson(
        createdAt: _now.subtract(const Duration(minutes: 3, seconds: 10)),
      ),
    ),
  )
  ..on(
    'GET /api/wallet',
    (_) =>
        jsonBody({'available': 500000.0, 'escrow': 0.0, 'withdrawalHold': 0.0}),
  )
  ..on(
    'GET /api/payments/TXN1',
    (_) => jsonBody(paymentJson(status: paymentStatus)),
  );

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> open(WidgetTester tester, TestBackend b, String location) =>
        pumpApp(
          tester,
          backend: b,
          location: location,
          brightness: brightness,
          settle: false,
          extra: [
            nowProvider.overrideWithValue(() => _now),
            paymentApiBaseProvider.overrideWithValue(
              Uri.parse('http://api.test'),
            ),
          ],
        ).then((_) {});

    Future<void> shot(WidgetTester tester, String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    Future<void> next(WidgetTester tester) async {
      await tester.tap(find.widgetWithText(FilledButton, 'Tiếp tục'));
      await pumpFrames(tester);
    }

    testApp('dat-lich-1-mon $suffix', (tester) async {
      await open(tester, _backend(), '/dat-lich/t-1');
      await tester.tap(find.text('Toán'));
      await tester.tap(find.text('Học online'));
      await pumpFrames(tester, 2);
      await shot(tester, 'dat-lich-1-mon');
    });

    testApp('dat-lich-2-gio $suffix', (tester) async {
      await open(tester, _backend(), '/dat-lich/t-1');
      await tester.tap(find.text('Toán'));
      await tester.tap(find.text('Học online'));
      await pumpFrames(tester, 2);
      await next(tester);
      await tester.tap(find.text('18:00'));
      await pumpFrames(tester, 2);
      await shot(tester, 'dat-lich-2-gio');
    });

    testApp('dat-lich-3-xem-lai $suffix', (tester) async {
      await open(tester, _backend(), '/dat-lich/t-1');
      await tester.tap(find.text('Toán'));
      await tester.tap(find.text('Học online'));
      await pumpFrames(tester, 2);
      await next(tester);
      await tester.tap(find.text('18:00'));
      await pumpFrames(tester, 2);
      await next(tester);
      await shot(tester, 'dat-lich-3-xem-lai');
    });

    testApp('thanh-toan $suffix', (tester) async {
      await open(tester, _backend(), '/bookings/b-1/thanh-toan');
      await shot(tester, 'thanh-toan');
    });

    testApp('ket-qua-thanh-cong $suffix', (tester) async {
      await open(tester, _backend(), '/payments/result?txnRef=TXN1');
      await shot(tester, 'ket-qua-thanh-cong');
    });

    testApp('ket-qua-dang-cho $suffix', (tester) async {
      await open(
        tester,
        _backend(paymentStatus: 'Pending'),
        '/payments/result?txnRef=TXN1',
      );
      await shot(tester, 'ket-qua-dang-cho');
    });
  }
}
