// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/booking/data/booking_api.dart';
import 'package:tutorplatform/features/payments/data/dto/payment.dart';
import 'package:tutorplatform/features/payments/data/payments_api.dart';
import 'package:tutorplatform/features/payments/domain/payment_url_guard.dart';
import 'package:tutorplatform/features/wallet/data/wallet_api.dart';

part 'checkout_controller.freezed.dart';
part 'checkout_controller.g.dart';

enum CheckoutMethod { vnpay, wallet }

@freezed
abstract class CheckoutState with _$CheckoutState {
  const factory CheckoutState({
    @Default(CheckoutMethod.vnpay) CheckoutMethod method,
    @Default(false) bool busy,
    @Default(false) bool expired,
    @Default(false) bool paidWithWallet,

    /// Backend phát URL thanh toán không an toàn.
    @Default(false) bool unsafeUrl,
    Object? error,
  }) = _CheckoutState;
}

@riverpod
class Checkout extends _$Checkout {
  @override
  CheckoutState build(String bookingId) => const CheckoutState();

  void selectMethod(CheckoutMethod method) =>
      state = state.copyWith(method: method, error: null, unsafeUrl: false);

  /// Hết giờ giữ chỗ (đồng hồ đếm ngược chạm 0).
  void markExpired() => state = state.copyWith(expired: true);

  bool _isExpiredError(Object e) {
    final code = AppException.from(e).code;
    return code == 'payment.booking_expired' || code == 'booking.expired';
  }

  /// Trả bằng ví; thành công ⇒ `paidWithWallet`.
  Future<void> payWithWallet() async {
    if (state.busy) return;
    state = state.copyWith(busy: true, error: null);
    try {
      await ref.read(paymentsRepositoryProvider).payWithWallet(bookingId);
      ref
        ..invalidate(walletBalanceProvider)
        ..invalidate(bookingDetailProvider(bookingId));
      state = state.copyWith(busy: false, paidWithWallet: true);
    } on Object catch (e) {
      state = _isExpiredError(e)
          ? state.copyWith(busy: false, expired: true)
          : state.copyWith(busy: false, error: e);
    }
  }

  /// Tạo URL cổng thanh toán; trả `null` nếu lỗi hoặc URL không an toàn.
  Future<PaymentUrl?> startGateway() async {
    if (state.busy) return null;
    state = state.copyWith(busy: true, error: null, unsafeUrl: false);
    try {
      final url = await ref
          .read(paymentsRepositoryProvider)
          .createPayment(bookingId);
      if (!isSafePaymentUrl(
        url.paymentUrl,
        apiBase: ref.read(paymentApiBaseProvider),
      )) {
        state = state.copyWith(busy: false, unsafeUrl: true);
        return null;
      }
      state = state.copyWith(busy: false);
      return url;
    } on Object catch (e) {
      state = _isExpiredError(e)
          ? state.copyWith(busy: false, expired: true)
          : state.copyWith(busy: false, error: e);
      return null;
    }
  }
}
