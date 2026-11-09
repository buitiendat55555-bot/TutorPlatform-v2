import 'dart:async';

import 'package:fake_async/fake_async.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/payments/presentation/payment_poll_controller.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/test_backend.dart';

void main() {
  test('đã có kết quả cuối thì không đặt cờ timedOut', () {
    fakeAsync((async) {
      final b = TestBackend(refreshToken: 'rt')
        ..refreshHandler = ((o) => jsonBody(authJson()))
        ..on(
          'GET /api/payments/TXN1',
          (_) => jsonBody(paymentJson(status: 'Succeeded')),
        )
        ..on(
          'GET /api/wallet',
          (_) =>
              jsonBody({'available': 0, 'escrow': 0.0, 'withdrawalHold': 0.0}),
        );
      final c = ProviderContainer(overrides: b.overrides)
        ..listen(paymentPollProvider('TXN1'), (_, _) {});
      async.elapse(const Duration(seconds: 1));
      expect(c.read(paymentPollProvider('TXN1')).payment, isNotNull);
      async.elapse(paymentPollTimeout + const Duration(seconds: 5));
      expect(c.read(paymentPollProvider('TXN1')).timedOut, isFalse);
      c.dispose();
    });
  });

  test('retry() sau timedOut mở lại chu kỳ hỏi mới', () {
    fakeAsync((async) {
      var calls = 0;
      final b = TestBackend(refreshToken: 'rt')
        ..refreshHandler = ((o) => jsonBody(authJson()))
        ..on('GET /api/payments/TXN1', (_) {
          calls++;
          return jsonBody(paymentJson());
        });
      final c = ProviderContainer(overrides: b.overrides)
        ..listen(paymentPollProvider('TXN1'), (_, _) {});
      async.elapse(paymentPollTimeout + const Duration(seconds: 1));
      expect(c.read(paymentPollProvider('TXN1')).timedOut, isTrue);
      final before = calls;

      unawaited(c.read(paymentPollProvider('TXN1').notifier).retry());
      async.elapse(const Duration(seconds: 5));

      expect(c.read(paymentPollProvider('TXN1')).timedOut, isFalse);
      expect(calls, greaterThan(before));
      async.elapse(paymentPollTimeout + const Duration(seconds: 1));
      expect(c.read(paymentPollProvider('TXN1')).timedOut, isTrue);
      c.dispose();
    });
  });
}
