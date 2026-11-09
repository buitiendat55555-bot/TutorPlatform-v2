import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/features/booking/data/booking_api.dart';
import 'package:tutorplatform/features/payments/data/dto/payment.dart';
import 'package:tutorplatform/features/payments/data/payments_api.dart';
import 'package:tutorplatform/features/wallet/data/wallet_api.dart';

/// Nhịp hỏi trạng thái giao dịch sau khi quay về từ cổng (quyết định M7):
/// mỗi 2 giây, tối đa 30 giây.
const Duration paymentPollInterval = Duration(seconds: 2);
const Duration paymentPollTimeout = Duration(seconds: 30);

class PaymentPollState {
  const new({this.payment, this.error, this.timedOut = false});

  final Payment? payment;

  /// Lỗi khi chưa có kết quả nào (nút Thử lại).
  final Object? error;

  /// Hết 30 giây mà vẫn `Pending`. Đặt bởi **đồng hồ riêng**, không phụ thuộc
  /// lần hỏi cuối có trả về hay chưa (tránh race như bản web đã sửa).
  final bool timedOut;

  PaymentPollState copyWith({
    Payment? payment,
    Object? error,
    bool clearError = false,
    bool? timedOut,
  }) => PaymentPollState(
    payment: payment ?? this.payment,
    error: clearError ? null : (error ?? this.error),
    timedOut: timedOut ?? this.timedOut,
  );
}

/// Hỏi `GET /api/payments/{txnRef}` cho tới khi `Succeeded`/`Failed`/hết hạn
/// hoặc hết 30 giây. IPN là nguồn sự thật nên **không** dùng `status` trên URL.
class PaymentPoll extends Notifier<PaymentPollState> {
  new(this.txnRef);

  final String txnRef;

  Timer? _next;
  Timer? _deadline;
  bool _disposed = false;

  @override
  PaymentPollState build() {
    ref.onDispose(() {
      _disposed = true;
      _next?.cancel();
      _deadline?.cancel();
    });
    _startDeadline();
    unawaited(Future<void>.microtask(_fetch));
    return const PaymentPollState();
  }

  void _startDeadline() {
    _deadline?.cancel();
    _deadline = Timer(paymentPollTimeout, () {
      _next?.cancel();
      if (!_disposed) state = state.copyWith(timedOut: true);
    });
  }

  bool get _active => !_disposed && !state.timedOut;

  Future<void> retry() async {
    // Sau khi hết giờ, "Thử lại" mở lại một chu kỳ 30 giây mới.
    if (state.timedOut) {
      state = state.copyWith(timedOut: false, clearError: true);
      _startDeadline();
    } else {
      state = state.copyWith(clearError: true);
    }
    await _fetch();
  }

  Future<void> _fetch() async {
    if (!_active) return;
    try {
      final payment = await ref.read(paymentsRepositoryProvider).status(txnRef);
      if (_disposed) return;
      state = state.copyWith(payment: payment, clearError: true);
      final done =
          payment.status != PaymentStatus.pending ||
          payment.isExpiredAt(ref.read(nowProvider)().toUtc());
      if (payment.status == PaymentStatus.succeeded) {
        _refreshMoneyViews(payment);
      }
      if (done) {
        _deadline?.cancel(); // đã có kết quả cuối: không để đồng hồ chạy tiếp
      } else {
        _schedule();
      }
    } on Object catch (e) {
      if (_disposed) return;
      if (state.payment == null) {
        state = state.copyWith(error: e);
      } else {
        _schedule();
      }
    }
  }

  void _schedule() {
    if (!_active) return;
    _next?.cancel();
    _next = Timer(paymentPollInterval, () => unawaited(_fetch()));
  }

  void _refreshMoneyViews(Payment payment) {
    ref
      ..invalidate(walletBalanceProvider)
      ..invalidate(bookingDetailProvider(payment.bookingId));
  }
}

// Kiểu suy ra từ builder; ghi tay chỉ thêm nhiễu.
// ignore: specify_nonobvious_property_types
final paymentPollProvider = NotifierProvider.autoDispose
    .family<PaymentPoll, PaymentPollState, String>(PaymentPoll.new);
