// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/core/format/money_converter.dart';

part 'booking.freezed.dart';
part 'booking.g.dart';

/// `BookingStatus`; giá trị lạ từ server rơi về [unknown] thay vì làm vỡ app.
@JsonEnum(fieldRename: FieldRename.pascal)
enum BookingStatus {
  pending,
  confirmed,
  rejected,
  cancelled,
  completed,
  expired,
  awaitingPayment,
  unknown,
}

@JsonEnum(fieldRename: FieldRename.pascal)
enum BookingMode { online, offline, unknown }

@JsonEnum(fieldRename: FieldRename.pascal)
enum BookingType { single, recurring, unknown }

@JsonEnum(fieldRename: FieldRename.pascal)
enum SessionStatus { scheduled, completed, cancelled, noShow, unknown }

@JsonEnum(fieldRename: FieldRename.pascal)
enum PayoutStatus {
  unpaid,
  held,
  releasePending,
  released,
  refunded,
  disputed,
  unknown,
}

/// `BookingSessionDto`: một buổi học của lịch (thời gian UTC).
@freezed
abstract class BookingSession with _$BookingSession {
  const factory BookingSession({
    required String id,
    required DateTime startsAt,
    required DateTime endsAt,
    required int durationMinutes,
    @MoneyConverter() required int amount,
    @JsonKey(unknownEnumValue: SessionStatus.unknown)
    required SessionStatus status,
    @JsonKey(unknownEnumValue: PayoutStatus.unknown)
    required PayoutStatus payoutStatus,
    DateTime? releaseAfter,
    DateTime? completedAt,
    @Default(false) bool completedAutomatically,

    /// Phần giảm giá của mã chia cho buổi này (học viên trả amount - giảm).
    @MoneyConverter() @Default(0) int discountAmount,
  }) = _BookingSession;

  factory BookingSession.fromJson(Map<String, Object?> json) =>
      _$BookingSessionFromJson(json);
}

/// `BookingDto`: chi tiết một lịch đặt.
@freezed
abstract class Booking with _$Booking {
  const factory Booking({
    required String id,
    @JsonKey(unknownEnumValue: BookingType.unknown) required BookingType type,
    @JsonKey(unknownEnumValue: BookingMode.unknown) required BookingMode mode,
    @JsonKey(unknownEnumValue: BookingStatus.unknown)
    required BookingStatus status,
    required String studentId,
    required String studentName,
    required String tutorId,
    required String tutorName,
    required String subjectId,
    required String subjectName,
    required String gradeLevelId,
    required String gradeLevelName,
    @MoneyConverter() required int hourlyRate,
    @MoneyConverter() required int totalAmount,
    required DateTime createdAt,
    @Default(<BookingSession>[]) List<BookingSession> sessions,
    @Default(false) bool hasReview,
    String? rejectionReason,
    String? cancelReason,
    String? cancelledBy,
    DateTime? cancelledAt,

    /// Mốc hết hạn giữ chỗ khi `awaitingPayment`; null nếu không.
    DateTime? paymentExpiresAt,

    /// Mốc muộn nhất học viên huỷ miễn phí (lịch đã xác nhận); null nếu không.
    DateTime? cancellableUntil,

    /// Ảnh đại diện (cần token); null khi chưa có.
    String? studentAvatarUrl,
    String? tutorAvatarUrl,

    /// Giảm giá của mã (đã trừ vào số học viên trả); 0 khi không có mã.
    @MoneyConverter() @Default(0) int discountAmount,
    String? couponCode,

    /// Số học viên phải trả; API cũ không trả thì tính từ [totalAmount].
    @JsonKey(name: 'payableAmount')
    @NullableMoneyConverter()
    int? payableAmountRaw,
  }) = _Booking;

  const Booking._();

  factory Booking.fromJson(Map<String, Object?> json) =>
      _$BookingFromJson(json);

  /// Số học viên trả = tổng - giảm giá (gia sư vẫn nhận theo [totalAmount]).
  int get payableAmount => payableAmountRaw ?? totalAmount - discountAmount;
}
