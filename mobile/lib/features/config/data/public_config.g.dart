// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'public_config.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_PublicConfig _$PublicConfigFromJson(Map<String, dynamic> json) =>
    _PublicConfig(
      paymentTimeoutMinutes: (json['paymentTimeoutMinutes'] as num).toInt(),
      freeCancellationHours: (json['freeCancellationHours'] as num).toInt(),
      disputeWindowHours: (json['disputeWindowHours'] as num).toInt(),
      classroomJoinBeforeMinutes: (json['classroomJoinBeforeMinutes'] as num)
          .toInt(),
      classroomJoinAfterMinutes: (json['classroomJoinAfterMinutes'] as num)
          .toInt(),
      timeZone: json['timeZone'] as String,
      minLeadTimeHours: (json['minLeadTimeHours'] as num?)?.toInt() ?? 2,
      maxAdvanceDays: (json['maxAdvanceDays'] as num?)?.toInt() ?? 60,
    );

Map<String, dynamic> _$PublicConfigToJson(_PublicConfig instance) =>
    <String, dynamic>{
      'paymentTimeoutMinutes': instance.paymentTimeoutMinutes,
      'freeCancellationHours': instance.freeCancellationHours,
      'disputeWindowHours': instance.disputeWindowHours,
      'classroomJoinBeforeMinutes': instance.classroomJoinBeforeMinutes,
      'classroomJoinAfterMinutes': instance.classroomJoinAfterMinutes,
      'timeZone': instance.timeZone,
      'minLeadTimeHours': instance.minLeadTimeHours,
      'maxAdvanceDays': instance.maxAdvanceDays,
    };
