import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/payments/domain/payment_url_guard.dart';

void main() {
  final api = Uri.parse('http://10.0.2.2:5080');

  group('isSafePaymentUrl', () {
    test('cổng VNPay https và cùng origin API được phép', () {
      for (final ok in [
        'https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?x=1',
        'https://pay.vnpay.vn/vpcpay.html',
        'https://bank.vnpayment.vn/page',
        'http://10.0.2.2:5080/api/payments/simulator?vnp_TxnRef=A',
        // backend dev phát URL bằng localhost cùng cổng.
        'http://localhost:5080/api/payments/simulator?vnp_TxnRef=A',
      ]) {
        expect(isSafePaymentUrl(ok, apiBase: api), isTrue, reason: ok);
      }
    });

    test('scheme lạ, host lạ, userinfo, http tới cổng thật đều bị chặn', () {
      for (final bad in [
        'javascript:alert(1)',
        'intent://pay#Intent;scheme=vnpay;end',
        'tel:123',
        'file:///etc/passwd',
        'https://evil.example/paymentv2',
        'https://sandbox.vnpayment.vn.evil.example/x',
        'http://sandbox.vnpayment.vn/x',
        'https://user:pw@sandbox.vnpayment.vn/x',
        'http://10.0.2.2:9999/x',
        'http://evil.example:5080/x',
        'not a url',
        '',
      ]) {
        expect(isSafePaymentUrl(bad, apiBase: api), isFalse, reason: bad);
      }
    });

    test('API https: không coi http cùng host là cùng origin', () {
      final prod = Uri.parse('https://api.example.com');
      expect(
        isSafePaymentUrl('https://api.example.com/p', apiBase: prod),
        isTrue,
      );
      expect(
        isSafePaymentUrl('http://api.example.com/p', apiBase: prod),
        isFalse,
      );
      expect(isSafePaymentUrl('https://localhost/p', apiBase: prod), isFalse);
    });
  });

  group('decidePaymentNavigation', () {
    test('path /payments/result ở bất kỳ host nào ⇒ finish, bỏ qua status', () {
      final d = decidePaymentNavigation(
        'https://web.example/payments/result?txnRef=X1&status=success',
        apiBase: api,
      );
      expect(d.kind, PaymentNavKind.finish);
      expect(d.txnRef, 'X1');

      final noRef = decidePaymentNavigation(
        'http://localhost:5173/payments/result/?status=failed',
        apiBase: api,
      );
      expect(noRef.kind, PaymentNavKind.finish);
      expect(noRef.txnRef, isNull);
    });

    test('trang cổng thanh toán ⇒ allow; host/scheme lạ ⇒ block', () {
      expect(
        decidePaymentNavigation(
          'https://sandbox.vnpayment.vn/x',
          apiBase: api,
        ).kind,
        PaymentNavKind.allow,
      );
      expect(
        decidePaymentNavigation('https://evil.example/x', apiBase: api).kind,
        PaymentNavKind.block,
      );
      expect(
        decidePaymentNavigation('intent://x#Intent;end', apiBase: api).kind,
        PaymentNavKind.block,
      );
      // about:blank là trang trống mà app tự nạp khi chặn điều hướng lạ.
      expect(
        decidePaymentNavigation('about:blank', apiBase: api).kind,
        PaymentNavKind.allow,
      );
    });
  });

  group('paymentLoadUri (Đợt 13)', () {
    test(
      'URL giả lập theo localhost được mở bằng host của API trên máy ảo',
      () {
        expect(
          paymentLoadUri(
            'http://localhost:5080/api/payments/simulator?vnp_TxnRef=A',
            apiBase: api,
          ).toString(),
          'http://10.0.2.2:5080/api/payments/simulator?vnp_TxnRef=A',
        );
      },
    );

    test('URL cùng host, cổng VNPay thật và cổng khác giữ nguyên', () {
      for (final keep in [
        'http://10.0.2.2:5080/api/payments/simulator?x=1',
        'https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?x=1',
        'http://localhost:9999/x',
      ]) {
        expect(paymentLoadUri(keep, apiBase: api).toString(), keep);
      }
    });
  });
}
