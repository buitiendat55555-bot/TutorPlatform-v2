@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';

import '../support/fake_ai.dart';
import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh màn gia sư (tổng quan, lịch dạy, chi tiết, rút tiền) và Trợ giảng AI
/// (390x844, sáng + tối).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots
const _out = '../../../docs/screenshots/phase-6';

final _now = DateTime.utc(2030, 1, 6, 12);

Map<String, Object?> _withdrawal({
  String id = 'w-1',
  String status = 'Requested',
  num amount = 200000,
  String? reason,
}) => {
  'id': id,
  'amount': amount,
  'bankName': 'Vietcombank',
  'maskedBankAccount': '******6789',
  'accountHolder': 'NGUYEN THI LAN',
  'status': status,
  'rejectionReason': reason,
  'payoutReference': status == 'Paid' ? 'FT24011800123' : null,
  'createdAt': '2030-01-03T10:00:00Z',
  'processedAt': status == 'Requested' ? null : '2030-01-04T09:00:00Z',
};

TestBackend _backend({bool pendingWithdrawal = false}) {
  final detail = bookingJson(
    status: 'Pending',
    createdAt: DateTime.utc(2030, 1, 5, 9),
  );
  return TestBackend(refreshToken: 'rt', role: 'Tutor')
    ..refreshHandler = ((o) => jsonBody(authJson(roles: ['Tutor'])))
    ..on('GET /api/bookings', (o) {
      final status = o.queryParameters['status']! as String;
      return jsonBody(
        paged(switch (status) {
          'Pending' => [
            bookingSummaryJson(
              status: 'Pending',
              counterpart: 'Nguyễn Minh Anh',
              sessions: 4,
              total: 1500000,
              type: 'Recurring',
            ),
            bookingSummaryJson(
              id: 'b-3',
              status: 'Pending',
              counterpart: 'Phạm Quốc Huy',
              subject: 'Vật lý',
              next: DateTime.utc(2030, 1, 9, 13),
            ),
          ],
          'Confirmed' => [
            bookingSummaryJson(
              id: 'b-2',
              counterpart: 'Trần Văn Bình',
              next: DateTime.utc(2030, 1, 8, 13),
            ),
          ],
          _ => const <Map<String, Object?>>[],
        }),
      );
    })
    // Tab Trợ giảng AI (gia sư cũng dùng được).
    ..on('GET /api/ai/status', (_) => jsonBody(aiStatusJson()))
    ..on(
      'GET /api/ai/conversations',
      (_) => jsonBody(paged([aiConversationJson()])),
    )
    ..on(
      'GET /api/tutors/me/profile',
      (_) => jsonBody({
        'id': 't-1',
        'status': 'Approved',
        'rejectionReason': null,
      }),
    )
    ..on(
      'GET /api/wallet',
      (_) => jsonBody({
        'available': 1250000,
        'escrow': 375000,
        'withdrawalHold': pendingWithdrawal ? 200000 : 0,
      }),
    )
    ..on('GET /api/wallet/transactions', (_) => jsonBody(paged(const [])))
    ..on('GET /api/notifications/unread-count', (_) => jsonBody({'count': 2}))
    ..on(
      'GET /api/withdrawals',
      (_) => jsonBody(
        paged([
          if (pendingWithdrawal) _withdrawal(),
          _withdrawal(id: 'w-2', status: 'Paid', amount: 500000),
          _withdrawal(
            id: 'w-3',
            status: 'Rejected',
            amount: 100000,
            reason: 'Tên chủ tài khoản không khớp',
          ),
        ]),
      ),
    )
    ..on('GET /api/bookings/b-1', (_) => jsonBody(detail));
}

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> open(
      WidgetTester tester,
      String location, {
      bool pendingWithdrawal = false,
    }) => pumpApp(
      tester,
      backend: _backend(pendingWithdrawal: pendingWithdrawal),
      location: location,
      brightness: brightness,
      extra: [nowProvider.overrideWithValue(() => _now)],
    );

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    testApp('gia-su-tong-quan $suffix', (tester) async {
      await open(tester, '/gia-su-cua-toi');
      await shot('gia-su-tong-quan');
    });

    testApp('gia-su-lich-day $suffix', (tester) async {
      await open(tester, '/gia-su-cua-toi/lich-day');
      await shot('gia-su-lich-day');
    });

    testApp('gia-su-chi-tiet $suffix', (tester) async {
      await open(tester, '/bookings/b-1');
      await shot('gia-su-chi-tiet');
    });

    testApp('gia-su-rut-tien $suffix', (tester) async {
      await open(tester, '/vi/rut-tien', pendingWithdrawal: true);
      await shot('gia-su-rut-tien');
    });

    testApp('gia-su-rut-tien-form $suffix', (tester) async {
      await open(tester, '/vi/rut-tien');
      await tester.tap(find.widgetWithText(FilledButton, 'Yêu cầu rút tiền'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Gửi yêu cầu'));
      await tester.pumpAndSettle();
      await shot('gia-su-rut-tien-form');
    });

    testApp('tro-giang $suffix', (tester) async {
      await open(tester, '/tro-giang');
      await shot('tro-giang');
    });
  }
}
