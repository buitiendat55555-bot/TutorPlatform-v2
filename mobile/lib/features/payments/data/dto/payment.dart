// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/core/format/money_converter.dart';

part 'payment.freezed.dart';
part 'payment.g.dart';

@JsonEnum(fieldRename: FieldRename.pascal)
enum PaymentStatus { pending, succeeded, failed, unknown }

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
    String? provider,
    String? responseCode,
    DateTime? processedAt,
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
