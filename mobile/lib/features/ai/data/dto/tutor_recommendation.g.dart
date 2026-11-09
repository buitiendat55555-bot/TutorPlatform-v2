// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'tutor_recommendation.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_TutorNeedFilters _$TutorNeedFiltersFromJson(Map<String, dynamic> json) =>
    _TutorNeedFilters(
      subjectId: json['subjectId'] as String?,
      subject: json['subject'] as String?,
      gradeLevelId: json['gradeLevelId'] as String?,
      gradeLevel: json['gradeLevel'] as String?,
      mode: $enumDecodeNullable(_$TeachingModeEnumMap, json['mode']),
      maxHourlyRate: json['maxHourlyRate'] as num?,
      area: json['area'] as String?,
    );

Map<String, dynamic> _$TutorNeedFiltersToJson(_TutorNeedFilters instance) =>
    <String, dynamic>{
      'subjectId': instance.subjectId,
      'subject': instance.subject,
      'gradeLevelId': instance.gradeLevelId,
      'gradeLevel': instance.gradeLevel,
      'mode': _$TeachingModeEnumMap[instance.mode],
      'maxHourlyRate': instance.maxHourlyRate,
      'area': instance.area,
    };

const _$TeachingModeEnumMap = {
  TeachingMode.online: 'Online',
  TeachingMode.offline: 'Offline',
  TeachingMode.both: 'Both',
};

_TutorRecommendation _$TutorRecommendationFromJson(Map<String, dynamic> json) =>
    _TutorRecommendation(
      tutor: TutorSummary.fromJson(json['tutor'] as Map<String, dynamic>),
      matchReasons:
          (json['matchReasons'] as List<dynamic>?)
              ?.map((e) => e as String)
              .toList() ??
          const <String>[],
    );

Map<String, dynamic> _$TutorRecommendationToJson(
  _TutorRecommendation instance,
) => <String, dynamic>{
  'tutor': instance.tutor,
  'matchReasons': instance.matchReasons,
};

_TutorRecommendations _$TutorRecommendationsFromJson(
  Map<String, dynamic> json,
) => _TutorRecommendations(
  filters: json['filters'] == null
      ? const TutorNeedFilters()
      : TutorNeedFilters.fromJson(json['filters'] as Map<String, dynamic>),
  items:
      (json['items'] as List<dynamic>?)
          ?.map((e) => TutorRecommendation.fromJson(e as Map<String, dynamic>))
          .toList() ??
      const <TutorRecommendation>[],
);

Map<String, dynamic> _$TutorRecommendationsToJson(
  _TutorRecommendations instance,
) => <String, dynamic>{'filters': instance.filters, 'items': instance.items};
