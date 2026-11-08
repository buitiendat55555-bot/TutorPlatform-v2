// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'busy_slot.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_BusySlot _$BusySlotFromJson(Map<String, dynamic> json) => _BusySlot(
  startsAt: DateTime.parse(json['startsAt'] as String),
  endsAt: DateTime.parse(json['endsAt'] as String),
);

Map<String, dynamic> _$BusySlotToJson(_BusySlot instance) => <String, dynamic>{
  'startsAt': instance.startsAt.toIso8601String(),
  'endsAt': instance.endsAt.toIso8601String(),
};
