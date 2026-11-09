// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'busy_slot.freezed.dart';
part 'busy_slot.g.dart';

/// Khung giờ gia sư đã có lịch (UTC).
@freezed
abstract class BusySlot with _$BusySlot {
  const factory BusySlot({
    required DateTime startsAt,
    required DateTime endsAt,
  }) = _BusySlot;

  factory BusySlot.fromJson(Map<String, Object?> json) =>
      _$BusySlotFromJson(json);
}
