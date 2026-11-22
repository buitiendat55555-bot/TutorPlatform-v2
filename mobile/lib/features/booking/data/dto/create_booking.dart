// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'create_booking.freezed.dart';
part 'create_booking.g.dart';

/// Body `POST /api/bookings` (`CreateBookingCommand`). `startsAt` là UTC;
/// `weeks` null = lịch đơn lẻ.
@freezed
abstract class CreateBooking with _$CreateBooking {
  const factory CreateBooking({
    required String tutorId,
    required String subjectId,
    required String gradeLevelId,
    required String mode,
    required DateTime startsAt,
    required int durationMinutes,
    int? weeks,
    String? couponCode,
  }) = _CreateBooking;

  factory CreateBooking.fromJson(Map<String, Object?> json) =>
      _$CreateBookingFromJson(json);
}
