// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'create_booking.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_CreateBooking _$CreateBookingFromJson(Map<String, dynamic> json) =>
    _CreateBooking(
      tutorId: json['tutorId'] as String,
      subjectId: json['subjectId'] as String,
      gradeLevelId: json['gradeLevelId'] as String,
      mode: json['mode'] as String,
      startsAt: DateTime.parse(json['startsAt'] as String),
      durationMinutes: (json['durationMinutes'] as num).toInt(),
      weeks: (json['weeks'] as num?)?.toInt(),
      couponCode: json['couponCode'] as String?,
    );

Map<String, dynamic> _$CreateBookingToJson(_CreateBooking instance) =>
    <String, dynamic>{
      'tutorId': instance.tutorId,
      'subjectId': instance.subjectId,
      'gradeLevelId': instance.gradeLevelId,
      'mode': instance.mode,
      'startsAt': instance.startsAt.toIso8601String(),
      'durationMinutes': instance.durationMinutes,
      'weeks': instance.weeks,
      'couponCode': instance.couponCode,
    };
