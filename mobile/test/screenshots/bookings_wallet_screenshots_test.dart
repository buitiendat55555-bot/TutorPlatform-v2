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

/// Ảnh Lịch học, chi tiết lịch, hộp thoại huỷ và Ví (390x844, sáng + tối).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots
const _out = '../../../docs/screenshots/phase-6';

/// 30 phút trước giờ học buổi 2 (thứ Hai 07/01/2030 19:00 VN).
final _now = DateTime.utc(2030, 1, 7, 11, 50);

Map<String, Object?> _session(
  int i, {
  required DateTime start,
  String status = 'Scheduled',
  String payout = 'Held',
  DateTime? releaseAfter,
}) => {
  'id': 'ss-$i',
  'startsAt': start.toIso8601String(),
  'endsAt': start.add(const Duration(minutes: 90)).toIso8601String(),
  'durationMinutes': 90,
  'amount': 375000.0,
  'status': status,
  'payoutStatus': payout,
  'releaseAfter': releaseAfter?.toIso8601String(),
  'completedAt': null,
  'completedAutomatically': false,
};

Map<String, Object?> _detail() {
  final week1 = DateTime.utc(2029, 12, 31, 12);
  // Giờ đặt cố định: ô "Đặt lúc" không đổi theo giờ máy.
  return bookingJson(
      status: 'Confirmed',
      sessions: 3,
      createdAt: DateTime.utc(2029, 12, 20, 10),
    )
    ..['studentId'] = testUserId
    ..['totalAmount'] = 1125000.0
    ..['sessions'] = [
      _session(
        0,
        start: week1,
        status: 'Completed',
        payout: 'ReleasePending',
        releaseAfter: DateTime.utc(2030, 1, 8, 10),
      ),
      _session(1, start: week1.add(const Duration(days: 7))),
      _session(2, start: week1.add(const Duration(days: 14))),
    ];
}

TestBackend _backend() => TestBackend(refreshToken: 'rt')
  ..refreshHandler = ((o) => jsonBody(authJson()))
  ..on('GET /api/bookings', (o) {
    final status = o.queryParameters['status'];
    return jsonBody(
      paged(switch (status) {
        'Confirmed' => [
          bookingSummaryJson(
            type: 'Recurring',
            sessions: 3,
            total: 1125000.0,
            next: DateTime.utc(2030, 1, 7, 12),
          ),
          bookingSummaryJson(
            id: 'b-2',
            counterpart: 'Trần Văn Nam',
            subject: 'Vật lý',
            mode: 'Offline',
            next: DateTime.utc(2030, 1, 10, 13),
          ),
          bookingSummaryJson(
            id: 'b-3',
            counterpart: 'Lê Thu Hà',
            subject: 'Tiếng Anh',
            next: DateTime.utc(2030, 1, 14, 11),
          ),
        ],
        'Completed' => [
          bookingSummaryJson(id: 'b-4', status: 'Completed'),
          bookingSummaryJson(
            id: 'b-5',
            status: 'Completed',
            hasReview: true,
            counterpart: 'Trần Văn Nam',
            subject: 'Vật lý',
          ),
        ],
        _ => <Map<String, Object?>>[],
      }),
    );
  })
  ..on('GET /api/bookings/b-1', (_) => jsonBody(_detail()))
  ..on(
    'GET /api/wallet',
    (_) => jsonBody({
      'available': 1250000.0,
      'escrow': 750000.0,
      'withdrawalHold': 0.0,
    }),
  )
  ..on(
    'GET /api/wallet/transactions',
    (_) => jsonBody(
      paged([
        walletTxJson(
          id: '1',
          journalType: 'Release',
          account: 'Available',
          amount: 300000,
          balanceAfter: 1250000,
          description: 'Giải ngân buổi học Toán · THPT',
          createdAt: '2030-01-06T09:00:00Z',
        ),
        walletTxJson(
          id: '2',
          journalType: 'Refund',
          account: 'Available',
          amount: 375000,
          balanceAfter: 950000,
          description: 'Hoàn tiền huỷ lịch Vật lý',
          createdAt: '2030-01-04T09:00:00Z',
        ),
        walletTxJson(
          id: '3',
          journalType: 'WalletPayment',
          account: 'Available',
          amount: -750000,
          balanceAfter: 575000,
          description: 'Thanh toán lịch Toán (3 buổi)',
          createdAt: '2029-12-30T09:00:00Z',
        ),
        walletTxJson(
          id: '4',
          journalType: 'WalletPayment',
          amount: 750000,
          balanceAfter: 750000,
          description: 'Giữ tiền buổi học Toán',
          createdAt: '2029-12-30T09:00:00Z',
        ),
      ]),
    ),
  );

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> open(WidgetTester tester, String location) => pumpApp(
      tester,
      backend: _backend(),
      location: location,
      brightness: brightness,
      extra: [nowProvider.overrideWithValue(() => _now)],
    ).then((_) {});

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    testApp('lich-hoc $suffix', (tester) async {
      await open(tester, '/hoc-vien/lich-hoc');
      await shot('lich-hoc');
    });

    testApp('lich-hoc-da-xong $suffix', (tester) async {
      await open(tester, '/hoc-vien/lich-hoc');
      await tester.tap(find.widgetWithText(Tab, 'Đã xong'));
      await tester.pumpAndSettle();
      await shot('lich-hoc-da-xong');
    });

    testApp('chi-tiet-lich $suffix', (tester) async {
      await open(tester, '/bookings/b-1');
      await shot('chi-tiet-lich');
    });

    testApp('chi-tiet-lich-cuon $suffix', (tester) async {
      await open(tester, '/bookings/b-1');
      await tester.drag(find.byType(ListView).first, const Offset(0, -600));
      await tester.pumpAndSettle();
      await shot('chi-tiet-lich-cuon');
    });

    testApp('huy-lich $suffix', (tester) async {
      // 3 ngày trước buổi kế tiếp để còn huỷ được.
      await pumpApp(
        tester,
        backend: _backend(),
        location: '/bookings/b-1',
        brightness: brightness,
        extra: [
          nowProvider.overrideWithValue(() => DateTime.utc(2029, 12, 31, 8)),
        ],
      );
      await tester.tap(find.widgetWithText(OutlinedButton, 'Huỷ lịch'));
      await tester.pumpAndSettle();
      await shot('huy-lich');
    });

    testApp('vi $suffix', (tester) async {
      await open(tester, '/vi');
      await shot('vi');
    });
  }
}
