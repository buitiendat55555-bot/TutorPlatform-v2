// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'availability_slot.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_AvailabilitySlot _$AvailabilitySlotFromJson(Map<String, dynamic> json) =>
    _AvailabilitySlot(
      dayOfWeek: $enumDecode(_$ApiDayOfWeekEnumMap, json['dayOfWeek']),
      startTime: json['startTime'] as String,
      endTime: json['endTime'] as String,
    );

Map<String, dynamic> _$AvailabilitySlotToJson(_AvailabilitySlot instance) =>
    <String, dynamic>{
      'dayOfWeek': _$ApiDayOfWeekEnumMap[instance.dayOfWeek]!,
      'startTime': instance.startTime,
      'endTime': instance.endTime,
    };

const _$ApiDayOfWeekEnumMap = {
  ApiDayOfWeek.sunday: 'Sunday',
  ApiDayOfWeek.monday: 'Monday',
  ApiDayOfWeek.tuesday: 'Tuesday',
  ApiDayOfWeek.wednesday: 'Wednesday',
  ApiDayOfWeek.thursday: 'Thursday',
  ApiDayOfWeek.friday: 'Friday',
  ApiDayOfWeek.saturday: 'Saturday',
};
