// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/core/format/money_converter.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';

part 'booking_summary.freezed.dart';
part 'booking_summary.g.dart';

/// `BookingSummaryDto`: một dòng của danh sách lịch học.
@freezed
abstract class BookingSummary with _$BookingSummary {
  const factory BookingSummary({
    required String id,
    @JsonKey(unknownEnumValue: BookingType.unknown) required BookingType type,
    @JsonKey(unknownEnumValue: BookingMode.unknown) required BookingMode mode,
    @JsonKey(unknownEnumValue: BookingStatus.unknown)
    required BookingStatus status,
    required String counterpartName,
    required String subjectName,
    required String gradeLevelName,
    @MoneyConverter() required int totalAmount,
    required DateTime createdAt,
    DateTime? nextSessionStartsAt,
    @Default(0) int sessionCount,
    @Default(false) bool hasReview,
    String? nextSessionId,
    DateTime? nextSessionEndsAt,
    DateTime? paymentExpiresAt,
    DateTime? cancellableUntil,

    /// Ảnh đại diện của người còn lại (cần token); null khi chưa có.
    String? counterpartAvatarUrl,

    /// Giảm giá của mã và số học viên phải trả (API cũ: suy từ totalAmount).
    @MoneyConverter() @Default(0) int discountAmount,
    String? couponCode,
    @JsonKey(name: 'payableAmount')
    @NullableMoneyConverter()
    int? payableAmountRaw,
  }) = _BookingSummary;

  const BookingSummary._();

  factory BookingSummary.fromJson(Map<String, Object?> json) =>
      _$BookingSummaryFromJson(json);

  int get payableAmount => payableAmountRaw ?? totalAmount - discountAmount;
}
