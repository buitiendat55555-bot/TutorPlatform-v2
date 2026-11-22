// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/core/format/money_converter.dart';

part 'payment.freezed.dart';
part 'payment.g.dart';

@JsonEnum(fieldRename: FieldRename.pascal)
enum PaymentStatus { pending, succeeded, failed, unknown }

/// Kết quả nghiệp vụ khi cổng báo `Succeeded` (`PaymentOutcome` phía API):
/// tiền vào escrow của lịch, hoặc lịch không còn nhận thanh toán (hết hạn
/// giữ chỗ, đã huỷ...) nên tiền được nạp vào ví học viên.
@JsonEnum(fieldRename: FieldRename.pascal)
enum PaymentOutcome { bookingPaid, creditedToWallet, unknown }

/// `PaymentDto`: trạng thái giao dịch (nguồn sự thật sau IPN).
@freezed
abstract class Payment with _$Payment {
  const factory Payment({
    required String txnRef,
    required String bookingId,
    @MoneyConverter() required int amount,
    @JsonKey(unknownEnumValue: PaymentStatus.unknown)
    required PaymentStatus status,
    required DateTime createdAt,
    required DateTime expiresAt,

    /// Id hồ sơ gia sư của lịch (nút "Đặt lịch lại"); API cũ không trả ⇒ null.
    String? tutorId,
    String? provider,
    String? responseCode,
    DateTime? processedAt,

    /// Chỉ có khi [status] là `succeeded`; API cũ không trả ⇒ null.
    @JsonKey(unknownEnumValue: PaymentOutcome.unknown) PaymentOutcome? outcome,

    /// Trạng thái hiện tại của lịch (chuỗi `BookingStatus` phía API).
    String? bookingStatus,

    /// Giảm giá của mã; [amount] đã là số học viên thực trả.
    @MoneyConverter() @Default(0) int discountAmount,
    String? couponCode,
  }) = _Payment;

  const Payment._();

  factory Payment.fromJson(Map<String, Object?> json) =>
      _$PaymentFromJson(json);

  /// Còn `Pending` nhưng đã quá hạn: sẽ không có IPN nữa.
  bool isExpiredAt(DateTime now) =>
      status == PaymentStatus.pending && !expiresAt.isAfter(now);
}

/// `PaymentUrlDto`: URL cổng thanh toán + mã giao dịch.
@freezed
abstract class PaymentUrl with _$PaymentUrl {
  const factory PaymentUrl({
    required String paymentUrl,
    required String txnRef,
    required DateTime expiresAt,
  }) = _PaymentUrl;

  factory PaymentUrl.fromJson(Map<String, Object?> json) =>
      _$PaymentUrlFromJson(json);
}
