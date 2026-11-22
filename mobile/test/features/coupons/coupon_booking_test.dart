import 'dart:async';
import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';
import 'package:tutorplatform/features/coupons/data/coupons_api.dart';
import 'package:tutorplatform/features/payments/data/dto/payment.dart';
import 'package:tutorplatform/features/payments/data/payments_api.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

/// Thứ Hai 31/12/2029 00:00 giờ VN; buổi 90 phút giá 250.000/giờ = 375.000.
final _now = DateTime.utc(2029, 12, 30, 17);

Map<String, Object?> _ok({
  String code = 'CHAOBAN10',
  int discount = 37500,
  int amount = 375000,
}) => {
  'valid': true,
  'code': code,
  'kind': 'Percent',
  'value': 10,
  'discountAmount': discount,
  'finalAmount': amount - discount,
  'reason': null,
  'message': null,
};

Map<String, Object?> _bad(String reason, String message) => {
  'valid': false,
  'code': 'HETHAN',
  'kind': null,
  'value': null,
  'discountAmount': null,
  'finalAmount': null,
  'reason': reason,
  'message': message,
};

Map<String, Object?> _body(RequestOptions o) =>
    (o.data is String ? jsonDecode(o.data as String) : o.data)!
        as Map<String, Object?>;

TestBackend _backend({
  FutureOr<ResponseBody> Function(RequestOptions)? validate,
  FutureOr<ResponseBody> Function(RequestOptions)? create,
}) => TestBackend(refreshToken: 'rt')
  ..refreshHandler = ((o) => jsonBody(authJson()))
  ..on('GET /api/tutors/t-1', (_) => jsonBody(tutorDetailJson()))
  ..on('GET /api/tutors/t-1/busy', (_) => jsonBody(<Object?>[]))
  ..on('POST /api/coupons/validate', validate ?? (_) => jsonBody(_ok()))
  ..on(
    'POST /api/bookings',
    create ?? (_) => jsonBody(bookingJson(createdAt: _now, discount: 37500)),
  )
  ..on(
    'GET /api/bookings/b-1',
    (_) => jsonBody(bookingJson(createdAt: _now, discount: 37500)),
  )
  ..on(
    'GET /api/wallet',
    (_) => jsonBody({'available': 0.0, 'escrow': 0.0, 'withdrawalHold': 0.0}),
  );

Future<void> _toReview(WidgetTester tester, TestBackend b) async {
  await pumpApp(
    tester,
    backend: b,
    location: '/dat-lich/t-1',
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
}

Future<void> _apply(WidgetTester tester, String code) async {
  await tester.enterText(find.byType(TextField), code);
  await tester.pump();
  await tester.tap(find.widgetWithText(OutlinedButton, 'Áp dụng'));
  await pumpFrames(tester);
}

void main() {
  group('DTO có mã giảm giá', () {
    test('API cũ không trả trường mới ⇒ mặc định an toàn', () {
      final b = Booking.fromJson(bookingJson());
      expect(b.discountAmount, 0);
      expect(b.couponCode, isNull);
      expect(b.payableAmount, b.totalAmount);
      expect(b.sessions.single.discountAmount, 0);
      final s = BookingSummary.fromJson(bookingSummaryJson());
      expect(s.payableAmount, s.totalAmount);
      expect(Payment.fromJson(paymentJson()).discountAmount, 0);
    });

    test('đọc discountAmount, couponCode, payableAmount', () {
      final b = Booking.fromJson(bookingJson(discount: 37500));
      expect(b.discountAmount, 37500);
      expect(b.couponCode, 'CHAOBAN10');
      expect(b.payableAmount, 337500);
      expect(b.totalAmount, 375000);
      expect(b.sessions.single.discountAmount, 37500);
      final s = BookingSummary.fromJson(bookingSummaryJson(discount: 37500));
      expect(s.payableAmount, 337500);
      final p = Payment.fromJson(paymentJson(discount: 37500));
      expect(p.couponCode, 'CHAOBAN10');
      expect(p.amount, 337500);
    });
  });

  group('CouponsApi', () {
    test('validate gửi code + amount, đọc kết quả', () async {
      final b = _backend();
      final dio = Dio(BaseOptions(baseUrl: 'http://api.test'))
        ..httpClientAdapter = b.api;
      final r = await CouponsApi(dio).validate('CHAOBAN10', amount: 375000);
      expect(r.valid, isTrue);
      expect(r.discountAmount, 37500);
      expect(r.finalAmount, 337500);
      final req = b.api.requests.firstWhere(
        (o) => o.path == '/api/coupons/validate',
      );
      expect(_body(req), {'code': 'CHAOBAN10', 'amount': 375000});
    });
  });

  group('Bước Xem lại: mã giảm giá', () {
    testApp('áp mã hợp lệ ⇒ dòng giảm, Phải trả, gỡ được', (tester) async {
      final b = _backend();
      await _toReview(tester, b);
      expect(find.text('Mã giảm giá'), findsOneWidget);
      expect(find.text('Phải trả'), findsNothing);

      await _apply(tester, 'chaoban10');
      final req = b.api.requests.firstWhere(
        (o) => o.path == '/api/coupons/validate',
      );
      expect(_body(req)['amount'], 375000);
      expect(find.text('Đã áp mã CHAOBAN10: giảm 37.500 ₫'), findsOneWidget);
      expect(find.text('Học phí'), findsOneWidget);
      expect(find.text('Giảm giá (CHAOBAN10)'), findsOneWidget);
      expect(find.text('-37.500 ₫'), findsOneWidget);
      expect(find.text('Phải trả'), findsWidgets);
      expect(find.text('337.500 ₫'), findsWidgets);

      await tester.tap(find.text('Gỡ mã'));
      await tester.pump();
      expect(find.text('Phải trả'), findsNothing);
      expect(find.text('Tổng cộng'), findsWidgets);
      expect(find.text('Áp dụng'), findsOneWidget);
    });

    testApp('mã không dùng được ⇒ hiện message của server, không áp', (
      tester,
    ) async {
      final b = _backend(
        validate: (_) => jsonBody(_bad('coupon.expired', 'Mã đã hết hạn.')),
      );
      await _toReview(tester, b);
      await _apply(tester, 'HETHAN');
      expect(find.text('Mã đã hết hạn.'), findsOneWidget);
      expect(find.text('Phải trả'), findsNothing);
    });

    testApp('429 ⇒ câu thân thiện, vẫn thử lại được', (tester) async {
      final b = _backend(validate: (_) => problemBody(429));
      await _toReview(tester, b);
      await _apply(tester, 'CHAOBAN10');
      expect(find.textContaining('Chờ một phút rồi thử lại'), findsOneWidget);
      expect(find.text('Phải trả'), findsNothing);
      final button = tester.widget<OutlinedButton>(
        find.widgetWithText(OutlinedButton, 'Áp dụng'),
      );
      expect(button.onPressed, isNotNull);
    });

    testApp('đổi thời lượng ⇒ kết quả mã cũ bị xoá', (tester) async {
      final b = _backend();
      await _toReview(tester, b);
      await _apply(tester, 'CHAOBAN10');
      expect(find.text('Phải trả'), findsWidgets);

      // Về bước chọn giờ, đổi thời lượng ⇒ mã đã áp mất hiệu lực.
      await tester.tap(find.byTooltip('Quay lại'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('2 giờ'));
      await tester.pump();
      await tester.tap(find.text('19:00'));
      await tester.pump();
      await tester.tap(find.widgetWithText(FilledButton, 'Tiếp tục'));
      await tester.pumpAndSettle();
      expect(find.text('Phải trả'), findsNothing);
      expect(find.textContaining('Đã áp mã'), findsNothing);
      expect(find.widgetWithText(OutlinedButton, 'Áp dụng'), findsOneWidget);
    });

    testApp('đặt lịch gửi couponCode đã áp; sang thanh toán số phải trả', (
      tester,
    ) async {
      final b = _backend();
      await _toReview(tester, b);
      await _apply(tester, 'CHAOBAN10');
      await tester.tap(find.widgetWithText(FilledButton, 'Đặt lịch'));
      await tester.pump();
      await pumpFrames(tester);
      final post = b.api.requests.firstWhere(
        (r) => r.method == 'POST' && r.path == '/api/bookings',
      );
      expect(post.path, '/api/bookings');
      expect(_body(post)['couponCode'], 'CHAOBAN10');
      expect(find.text('Thanh toán 337.500 ₫'), findsOneWidget);
      expect(find.text('Giảm giá (CHAOBAN10)'), findsOneWidget);
    });

    testApp('chưa áp mã ⇒ couponCode null', (tester) async {
      final b = _backend(create: (_) => jsonBody(bookingJson(createdAt: _now)));
      await _toReview(tester, b);
      await tester.tap(find.widgetWithText(FilledButton, 'Đặt lịch'));
      await tester.pump();
      await pumpFrames(tester);
      final post = b.api.requests.firstWhere(
        (r) => r.method == 'POST' && r.path == '/api/bookings',
      );
      expect(_body(post)['couponCode'], isNull);
    });

    testApp('lỗi coupon.* khi tạo lịch ⇒ hiện ở ô mã, giữ lựa chọn', (
      tester,
    ) async {
      final b = _backend(
        create: (_) => problemBody(409, code: 'coupon.exhausted'),
      );
      await _toReview(tester, b);
      await _apply(tester, 'CHAOBAN10');
      await tester.tap(find.widgetWithText(FilledButton, 'Đặt lịch'));
      await tester.pumpAndSettle();
      expect(find.text('Xem lại lịch của bạn'), findsOneWidget);
      expect(find.text('Mã giảm giá đã hết lượt sử dụng.'), findsOneWidget);
      expect(find.textContaining('Đã áp mã'), findsNothing);
      // Lịch đã chọn còn nguyên.
      expect(find.textContaining('Thứ hai, 31/12'), findsOneWidget);
    });
  });

  group('Hiển thị số phải trả', () {
    testApp('chi tiết lịch (học viên): Học phí, Giảm giá, Phải trả', (
      tester,
    ) async {
      final b = _backend()
        ..on(
          'GET /api/bookings/b-1',
          (_) => jsonBody(
            bookingJson(status: 'Pending', createdAt: _now, discount: 37500)
              ..['studentId'] = testUserId,
          ),
        );
      await pumpApp(
        tester,
        backend: b,
        location: '/bookings/b-1',
        extra: [nowProvider.overrideWithValue(() => _now)],
      );
      expect(find.text('Giảm giá (CHAOBAN10)'), findsOneWidget);
      expect(find.text('Phải trả'), findsOneWidget);
      expect(find.text('337.500 ₫'), findsWidgets);
    });

    testApp('chi tiết lịch (gia sư): giữ tổng gross, không dòng giảm giá', (
      tester,
    ) async {
      final b = _backend()
        ..on(
          'GET /api/bookings/b-1',
          (_) => jsonBody(
            bookingJson(status: 'Pending', createdAt: _now, discount: 37500)
              ..['studentId'] = 'someone-else'
              ..['tutorId'] = testUserId,
          ),
        );
      await pumpApp(
        tester,
        backend: b,
        location: '/bookings/b-1',
        extra: [nowProvider.overrideWithValue(() => _now)],
      );
      expect(find.textContaining('Giảm giá'), findsNothing);
      expect(find.text('Phải trả'), findsNothing);
      expect(find.text('337.500 ₫'), findsNothing);
    });

    testApp('kết quả thanh toán: số đã trả + câu về mã', (tester) async {
      final b = _backend()
        ..on(
          'GET /api/payments/TXN1',
          (_) => jsonBody(
            paymentJson(
              status: 'Succeeded',
              outcome: 'BookingPaid',
              discount: 37500,
            ),
          ),
        );
      await pumpApp(
        tester,
        backend: b,
        location: '/payments/result?txnRef=TXN1',
        settle: false,
        extra: [
          paymentApiBaseProvider.overrideWithValue(
            Uri.parse('http://api.test'),
          ),
        ],
      );
      expect(find.textContaining('Đã nhận 337.500 ₫'), findsOneWidget);
      expect(
        find.textContaining('Đã áp mã CHAOBAN10, giảm 37.500 ₫'),
        findsOneWidget,
      );
    });
  });
}
