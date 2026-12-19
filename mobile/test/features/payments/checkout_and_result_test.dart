import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/features/payments/data/payments_api.dart';
import 'package:tutorplatform/features/payments/presentation/payment_poll_controller.dart';

import '../../support/fake_http.dart';
import '../../support/fake_web_view.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

// Kiểu suy ra từ Uri.parse.
// ignore: specify_nonobvious_property_types
final _api = Uri.parse('http://api.test');

TestBackend _backend({
  String bookingStatus = 'AwaitingPayment',
  DateTime? createdAt,
  DateTime? paymentExpiresAt,
  num walletAvailable = 100000,
  String paymentUrl = 'http://api.test/api/payments/simulator?vnp_TxnRef=TXN1',
  FutureOr<ResponseBody> Function(RequestOptions)? payment,
}) {
  return TestBackend(refreshToken: 'rt')
    ..refreshHandler = ((o) => jsonBody(authJson()))
    ..on(
      'GET /api/bookings/b-1',
      (_) => jsonBody(
        bookingJson(
          status: bookingStatus,
          createdAt: createdAt,
          paymentExpiresAt: paymentExpiresAt,
        ),
      ),
    )
    ..on(
      'GET /api/wallet',
      (_) => jsonBody({
        'available': walletAvailable,
        'escrow': 0.0,
        'withdrawalHold': 0.0,
      }),
    )
    ..on(
      'POST /api/bookings/b-1/payments',
      (_) => jsonBody({
        'paymentUrl': paymentUrl,
        'txnRef': 'TXN1',
        'expiresAt': DateTime.now()
            .toUtc()
            .add(const Duration(minutes: 15))
            .toIso8601String(),
      }),
    )
    ..on(
      'POST /api/bookings/b-1/pay-with-wallet',
      (_) => jsonBody(bookingJson(status: 'Pending')),
    )
    ..on('GET /api/payments/TXN1', payment ?? (_) => jsonBody(paymentJson()));
}

Future<void> _checkout(
  WidgetTester tester,
  TestBackend b, {
  FakeWebViewHost? web,
  DateTime Function()? now,
  Uri? apiBase,
}) async {
  await pumpApp(
    tester,
    backend: b,
    location: '/bookings/b-1/thanh-toan',
    settle: false,
    extra: [
      paymentApiBaseProvider.overrideWithValue(apiBase ?? _api),
      ?web?.override,
      if (now != null) nowProvider.overrideWithValue(now),
    ],
  );
}

void main() {
  group('Thanh toán (checkout)', () {
    testApp('ví không đủ ⇒ thẻ ví bị khoá và nêu số còn thiếu', (tester) async {
      await _checkout(tester, _backend());

      expect(find.textContaining('Thiếu 275.000 ₫'), findsOneWidget);
      await tester.tap(find.textContaining('Ví Gia Sư Việt'));
      await tester.pump();
      // Vẫn đang chọn VNPay: nút thanh toán ghi đủ số tiền, bấm sẽ gọi cổng.
      expect(find.text('Thanh toán 375.000 ₫'), findsOneWidget);
    });

    testApp('trả bằng ví ⇒ POST pay-with-wallet, báo thành công, làm mới ví', (
      tester,
    ) async {
      final b = _backend(walletAvailable: 500000);
      await _checkout(tester, b);

      await tester.tap(find.textContaining('Ví Gia Sư Việt'));
      await tester.pump();
      await tester.tap(find.text('Thanh toán 375.000 ₫'));
      await pumpFrames(tester);

      expect(b.api.count('/api/bookings/b-1/pay-with-wallet'), 1);
      expect(find.text('Thanh toán thành công'), findsOneWidget);
      expect(find.textContaining('Đã trừ 375.000 ₫'), findsOneWidget);
    });

    testApp('VNPay ⇒ mở WebView với URL hợp lệ', (tester) async {
      final web = FakeWebViewHost();
      final b = _backend();
      await _checkout(tester, b, web: web);

      await tester.tap(find.text('Thanh toán 375.000 ₫'));
      await pumpFrames(tester);

      expect(b.api.count('/api/bookings/b-1/payments'), 1);
      expect(web.loaded.toString(), contains('/api/payments/simulator'));
    });

    testApp('Đợt 13: máy ảo — URL giả lập "localhost" được mở qua host API', (
      tester,
    ) async {
      final web = FakeWebViewHost();
      final b = _backend(
        paymentUrl:
            'http://localhost:5081/api/payments/simulator?vnp_TxnRef=TXN1',
      );
      await _checkout(
        tester,
        b,
        web: web,
        apiBase: Uri.parse('http://10.0.2.2:5081'),
      );

      await tester.tap(find.text('Thanh toán 375.000 ₫'));
      await pumpFrames(tester);

      expect(
        web.loaded.toString(),
        'http://10.0.2.2:5081/api/payments/simulator?vnp_TxnRef=TXN1',
      );
    });

    for (final bad in [
      'javascript:alert(1)',
      'https://evil.example/pay',
      'http://api.test.evil.example/pay',
    ]) {
      testApp('URL thanh toán không an toàn "$bad" bị từ chối', (tester) async {
        final web = FakeWebViewHost();
        await _checkout(tester, _backend(paymentUrl: bad), web: web);

        await tester.tap(find.text('Thanh toán 375.000 ₫'));
        await pumpFrames(tester);

        expect(web.builds, 0);
        expect(find.textContaining('không an toàn'), findsOneWidget);
      });
    }

    testApp('API báo giữ chỗ hết hạn khi trả ví ⇒ màn hết giờ giữ chỗ', (
      tester,
    ) async {
      final b = _backend(walletAvailable: 500000)
        ..on(
          'POST /api/bookings/b-1/pay-with-wallet',
          (_) => problemBody(409, code: 'payment.booking_expired'),
        );
      await _checkout(tester, b);
      await tester.tap(find.textContaining('Ví Gia Sư Việt'));
      await tester.pump();
      await tester.tap(find.text('Thanh toán 375.000 ₫'));
      await pumpFrames(tester);

      expect(find.text('Hết thời gian giữ chỗ'), findsOneWidget);
    });

    testApp('createdAt cách đây 20 phút ⇒ hết thời gian giữ chỗ', (
      tester,
    ) async {
      final b = _backend(
        createdAt: DateTime.now().toUtc().subtract(const Duration(minutes: 20)),
      );
      await _checkout(tester, b);
      expect(find.text('Hết thời gian giữ chỗ'), findsOneWidget);
      expect(find.text('Đặt lại'), findsOneWidget);
    });

    testApp('hạn giữ chỗ lấy từ paymentExpiresAt, không tính từ createdAt', (
      tester,
    ) async {
      // createdAt mới tinh (cũ: còn 15 phút) nhưng server cho giữ chỗ 5 phút.
      final now = DateTime.utc(2030, 1, 1, 8);
      final b = _backend(
        createdAt: now,
        paymentExpiresAt: now.add(const Duration(minutes: 5)),
      );
      await _checkout(tester, b, now: () => now);
      expect(find.textContaining('Giữ chỗ còn 05:00'), findsOneWidget);
    });

    testApp('paymentExpiresAt đã qua ⇒ hết giữ chỗ dù createdAt còn mới', (
      tester,
    ) async {
      final now = DateTime.utc(2030, 1, 1, 8);
      final b = _backend(
        createdAt: now,
        paymentExpiresAt: now.subtract(const Duration(seconds: 1)),
      );
      await _checkout(tester, b, now: () => now);
      expect(find.text('Hết thời gian giữ chỗ'), findsOneWidget);
    });

    testApp('đồng hồ đếm ngược chạm 0 ⇒ chuyển sang hết giờ giữ chỗ', (
      tester,
    ) async {
      var now = DateTime.utc(2030, 1, 1, 8);
      final b = _backend(
        createdAt: now.subtract(const Duration(minutes: 14, seconds: 58)),
      );
      await _checkout(tester, b, now: () => now);
      expect(find.textContaining('Giữ chỗ còn 00:02'), findsOneWidget);

      now = now.add(const Duration(seconds: 3));
      await tester.pump(const Duration(seconds: 1));
      await tester.pump();
      expect(find.text('Hết thời gian giữ chỗ'), findsOneWidget);
    });

    testApp('lịch đã thanh toán (Pending) ⇒ báo đã thanh toán', (tester) async {
      await _checkout(tester, _backend(bookingStatus: 'Pending'));
      expect(find.text('Lịch này đã được thanh toán'), findsOneWidget);
    });

    testApp('lịch không tồn tại / không phải của mình (404)', (tester) async {
      final b = _backend()
        ..on(
          'GET /api/bookings/b-1',
          (_) => problemBody(404, code: 'booking.not_found'),
        );
      await _checkout(tester, b);
      expect(find.text('Không tìm thấy lịch học.'), findsOneWidget);
    });
  });

  group('WebView thanh toán', () {
    Future<FakeWebViewHost> openGateway(
      WidgetTester tester,
      TestBackend b,
    ) async {
      final web = FakeWebViewHost();
      await _checkout(tester, b, web: web);
      await tester.tap(find.text('Thanh toán 375.000 ₫'));
      await pumpFrames(tester);
      return web;
    }

    testApp(
      'điều hướng tới /payments/result?status=success: đóng WebView, KHÔNG tin '
      'status, màn kết quả đọc từ API (Failed)',
      (tester) async {
        final b = _backend(
          payment: (_) =>
              jsonBody(paymentJson(status: 'Failed', responseCode: '51')),
        );
        final web = await openGateway(tester, b);

        final allowed = web.navigate(
          'https://web.example/payments/result?txnRef=TXN1&status=success',
        );
        await pumpFrames(tester);

        expect(allowed, isFalse);
        expect(find.text('Thanh toán chưa thành công'), findsOneWidget);
        expect(
          find.textContaining('Tài khoản không đủ số dư.'),
          findsOneWidget,
        );
        expect(find.text('Thanh toán thành công'), findsNothing);
        expect(b.api.count('/api/payments/TXN1'), greaterThanOrEqualTo(1));
      },
    );

    testApp('URL kết quả mang txnRef khác ⇒ vẫn tra đúng giao dịch của mình', (
      tester,
    ) async {
      final b = _backend();
      final web = await openGateway(tester, b);

      web.navigate('https://web.example/payments/result?txnRef=EVIL&status=ok');
      await pumpFrames(tester);

      expect(b.api.count('/api/payments/EVIL'), 0);
      expect(b.api.count('/api/payments/TXN1'), greaterThanOrEqualTo(1));
    });

    testApp('onPageStarted tới host lạ ⇒ báo chặn (WebView nạp about:blank)', (
      tester,
    ) async {
      final web = await openGateway(tester, _backend());

      expect(web.config!.onPageStarted('https://evil.example/x'), isFalse);
      await tester.pump();
      expect(find.textContaining('chặn một liên kết'), findsOneWidget);
      expect(web.config!.onPageStarted('about:blank'), isTrue);
      expect(
        web.config!.onPageStarted('https://sandbox.vnpayment.vn/pay'),
        isTrue,
      );
    });

    testApp('chuyển hướng tới host lạ hoặc scheme lạ bị chặn', (tester) async {
      final web = await openGateway(tester, _backend());

      expect(web.navigate('https://evil.example/x'), isFalse);
      expect(web.navigate('intent://pay#Intent;scheme=bank;end'), isFalse);
      expect(web.navigate('tel:0123'), isFalse);
      await tester.pump();
      expect(find.textContaining('chặn một liên kết'), findsOneWidget);
      // Trang của cổng vẫn được phép.
      expect(web.navigate('https://sandbox.vnpayment.vn/pay?x=1'), isTrue);
      expect(
        web.navigate('http://api.test/api/payments/simulator?a=1'),
        isTrue,
      );
    });

    testApp('thoát giữa chừng ⇒ hộp thoại, rồi vào màn kết quả (Pending)', (
      tester,
    ) async {
      final b = _backend();
      await openGateway(tester, b);

      await tester.tap(find.byTooltip('Đóng cổng thanh toán'));
      await pumpFrames(tester);
      expect(find.text('Bạn chưa thanh toán xong?'), findsOneWidget);

      // "Tiếp tục thanh toán" ở lại WebView.
      await tester.tap(find.text('Tiếp tục thanh toán'));
      await pumpFrames(tester);
      expect(find.text('Cổng thanh toán'), findsOneWidget);

      await tester.tap(find.byTooltip('Đóng cổng thanh toán'));
      await pumpFrames(tester);
      await tester.tap(find.text('Thoát và kiểm tra'));
      await pumpFrames(tester);
      expect(find.text('Đang xác nhận thanh toán…'), findsOneWidget);
      expect(b.api.count('/api/payments/TXN1'), 1);
    });
  });

  group('Màn kết quả thanh toán (poll)', () {
    Future<ProviderContainer> openResult(
      WidgetTester tester,
      TestBackend b, {
      String path = '/payments/result?txnRef=TXN1&status=success',
    }) {
      return pumpApp(
        tester,
        backend: b,
        location: path,
        settle: false,
        extra: [paymentApiBaseProvider.overrideWithValue(_api)],
      );
    }

    testApp('poll mỗi 2 giây tới khi Succeeded', (tester) async {
      var calls = 0;
      final b = _backend(
        payment: (_) {
          calls++;
          return jsonBody(
            paymentJson(status: calls >= 3 ? 'Succeeded' : 'Pending'),
          );
        },
      );
      await openResult(tester, b);
      expect(find.text('Đang xác nhận thanh toán…'), findsOneWidget);
      expect(calls, 1);

      await tester.pump(paymentPollInterval);
      await tester.pump();
      expect(calls, 2);
      expect(find.text('Đang xác nhận thanh toán…'), findsOneWidget);

      await tester.pump(paymentPollInterval);
      await tester.pump();
      expect(calls, 3);
      expect(find.text('Thanh toán thành công'), findsOneWidget);
      expect(find.textContaining('Mã giao dịch: TXN1'), findsOneWidget);

      // Đã xong: không hỏi thêm.
      await tester.pump(const Duration(seconds: 10));
      expect(calls, 3);
    });

    testApp('URL nói success nhưng API nói Pending ⇒ vẫn chờ', (tester) async {
      await openResult(tester, _backend());
      expect(find.text('Thanh toán thành công'), findsNothing);
      expect(find.text('Đang xác nhận thanh toán…'), findsOneWidget);
    });

    testApp('hết 30 giây vẫn Pending ⇒ thông báo xem lại trong Lịch học', (
      tester,
    ) async {
      var calls = 0;
      final b = _backend(
        payment: (_) {
          calls++;
          return jsonBody(paymentJson());
        },
      );
      await openResult(tester, b);

      await tester.pump(paymentPollTimeout + const Duration(seconds: 1));
      await tester.pump();
      expect(find.text('Chưa nhận được kết quả'), findsOneWidget);
      expect(find.textContaining('Lịch học'), findsWidgets);

      final after = calls;
      await tester.pump(const Duration(seconds: 20));
      expect(calls, after, reason: 'quá hạn thì ngừng hỏi');
    });

    testApp(
      'lần hỏi cuối còn đang bay khi hết 30 giây: hết giờ do đồng hồ riêng, '
      'không phụ thuộc phản hồi cuối',
      (tester) async {
        final b = _backend(
          // Mỗi lần hỏi mất 3 giây mới có phản hồi (vẫn Pending).
          payment: (_) => Future.delayed(
            const Duration(seconds: 3),
            () => jsonBody(paymentJson()),
          ),
        );
        await openResult(tester, b);

        // Tới 31 giây: có ít nhất một lần hỏi đang bay.
        for (var i = 0; i < 31; i++) {
          await tester.pump(const Duration(seconds: 1));
        }
        expect(find.text('Chưa nhận được kết quả'), findsOneWidget);

        // Phản hồi muộn về sau mốc 30 giây không đổi kết luận và không lỗi.
        await tester.pump(const Duration(seconds: 10));
        expect(find.text('Chưa nhận được kết quả'), findsOneWidget);
        expect(tester.takeException(), isNull);
      },
    );

    testApp('Succeeded + outcome BookingPaid ⇒ thành công, trỏ tới lịch', (
      tester,
    ) async {
      final b = _backend(
        payment: (_) => jsonBody(
          paymentJson(
            status: 'Succeeded',
            outcome: 'BookingPaid',
            bookingStatus: 'Pending',
          ),
        ),
      );
      await openResult(tester, b);
      expect(find.text('Thanh toán thành công'), findsOneWidget);
      expect(find.text('Xem chi tiết lịch'), findsOneWidget);
      expect(find.text('Đã nạp vào ví'), findsNothing);
    });

    testApp('Succeeded + outcome CreditedToWallet ⇒ báo đã nạp ví, Xem ví', (
      tester,
    ) async {
      final b = _backend(
        payment: (_) => jsonBody(
          paymentJson(
            status: 'Succeeded',
            outcome: 'CreditedToWallet',
            bookingStatus: 'Expired',
          ),
        ),
      );
      final c = await openResult(tester, b);
      expect(find.text('Đã nạp vào ví'), findsOneWidget);
      expect(find.textContaining('đã được nạp vào ví của bạn'), findsOneWidget);
      expect(find.text('Thanh toán thành công'), findsNothing);
      expect(find.text('Xem chi tiết lịch'), findsNothing);
      expect(find.text('Đặt lịch lại'), findsOneWidget);

      await tester.tap(find.text('Xem ví'));
      await tester.pumpAndSettle();
      expect(currentLocation(c), '/vi');
    });

    testApp('Đặt lịch lại dùng tutorId của giao dịch', (tester) async {
      final b = _backend(
        payment: (_) => jsonBody(
          paymentJson(
            status: 'Succeeded',
            outcome: 'CreditedToWallet',
            tutorId: 't-9',
          ),
        ),
      );
      final c = await openResult(tester, b);
      await tester.tap(find.text('Đặt lịch lại'));
      await tester.pump();
      expect(currentLocation(c), '/dat-lich/t-9');
    });

    testApp('thiếu tutorId (API cũ) ⇒ Đặt lịch lại về trang tìm gia sư', (
      tester,
    ) async {
      final b = _backend(
        payment: (_) => jsonBody(
          paymentJson(status: 'Succeeded', outcome: 'CreditedToWallet'),
        ),
      );
      final c = await openResult(tester, b);
      await tester.tap(find.text('Đặt lịch lại'));
      await tester.pumpAndSettle();
      expect(currentLocation(c), startsWith('/tim-gia-su'));
    });

    testApp('outcome lạ từ API mới hơn ⇒ vẫn là thành công thường', (
      tester,
    ) async {
      final b = _backend(
        payment: (_) =>
            jsonBody(paymentJson(status: 'Succeeded', outcome: 'SomethingNew')),
      );
      await openResult(tester, b);
      expect(find.text('Thanh toán thành công'), findsOneWidget);
    });

    testApp('Failed kèm mã 51 ⇒ lý do + nút Thanh toán lại', (tester) async {
      final b = _backend(
        payment: (_) =>
            jsonBody(paymentJson(status: 'Failed', responseCode: '51')),
      );
      await openResult(tester, b);
      expect(find.text('Thanh toán chưa thành công'), findsOneWidget);
      expect(find.textContaining('Tài khoản không đủ số dư.'), findsOneWidget);
      expect(find.text('Thanh toán lại'), findsOneWidget);
    });

    testApp('Pending nhưng đã quá expiresAt ⇒ giao dịch hết hạn', (
      tester,
    ) async {
      final b = _backend(
        payment: (_) => jsonBody(
          paymentJson(
            expiresAt: DateTime.now().toUtc().subtract(
              const Duration(minutes: 1),
            ),
          ),
        ),
      );
      await openResult(tester, b);
      expect(find.text('Giao dịch đã hết hạn'), findsOneWidget);
    });

    testApp('thiếu txnRef ⇒ báo không có mã giao dịch', (tester) async {
      await openResult(tester, _backend(), path: '/payments/result');
      expect(find.text('Thiếu mã giao dịch'), findsOneWidget);
    });

    testApp('lỗi mạng khi hỏi lần đầu ⇒ Thử lại', (tester) async {
      var fail = true;
      final b = _backend(
        payment: (_) => fail
            ? problemBody(500, title: 'x')
            : jsonBody(paymentJson(status: 'Succeeded')),
      );
      await openResult(tester, b);
      expect(find.text('Không tải được dữ liệu'), findsOneWidget);

      fail = false;
      await tester.tap(find.text('Thử lại'));
      await pumpFrames(tester);
      expect(find.text('Thanh toán thành công'), findsOneWidget);
    });
  });
}
