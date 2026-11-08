// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'availability_slot.freezed.dart';
part 'availability_slot.g.dart';

/// `DayOfWeek` của .NET; chuỗi PascalCase. `index` 0 = Chủ nhật … 6 = Thứ bảy.
@JsonEnum(fieldRename: FieldRename.pascal)
enum ApiDayOfWeek {
  sunday,
  monday,
  tuesday,
  wednesday,
  thursday,
  friday,
  saturday,
}

/// Khung giờ rảnh lặp hằng tuần theo **giờ Việt Nam** (`"18:30:00"`).
@freezed
abstract class AvailabilitySlot with _$AvailabilitySlot {
  const factory AvailabilitySlot({
    required ApiDayOfWeek dayOfWeek,
    required String startTime,
    required String endTime,
  }) = _AvailabilitySlot;

  const AvailabilitySlot._();

  factory AvailabilitySlot.fromJson(Map<String, Object?> json) =>
      _$AvailabilitySlotFromJson(json);

  int get startMinute => minutesOf(startTime);
  int get endMinute => minutesOf(endTime);
}

/// `"18:30:00"` ⇒ 1110 (phút trong ngày).
int minutesOf(String time) {
  final parts = time.split(':');
  final h = int.tryParse(parts.first) ?? 0;
  final m = parts.length > 1 ? int.tryParse(parts[1]) ?? 0 : 0;
  return h * 60 + m;
}
