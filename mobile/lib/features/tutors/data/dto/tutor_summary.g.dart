// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'tutor_summary.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_TutorSummary _$TutorSummaryFromJson(Map<String, dynamic> json) =>
    _TutorSummary(
      id: json['id'] as String,
      fullName: json['fullName'] as String,
      teachingMode: $enumDecode(_$TeachingModeEnumMap, json['teachingMode']),
      yearsOfExperience: (json['yearsOfExperience'] as num).toInt(),
      reviewCount: (json['reviewCount'] as num).toInt(),
      hourlyRate: const MoneyConverter().fromJson(json['hourlyRate']),
      ratingAverage: (json['ratingAverage'] as num?)?.toDouble() ?? 0.0,
      subjects:
          (json['subjects'] as List<dynamic>?)
              ?.map((e) => TutorSubject.fromJson(e as Map<String, dynamic>))
              .toList() ??
          const <TutorSubject>[],
      bio: json['bio'] as String?,
      area: json['area'] as String?,
      nextAvailableAt: json['nextAvailableAt'] == null
          ? null
          : DateTime.parse(json['nextAvailableAt'] as String),
      avatarUrl: json['avatarUrl'] as String?,
    );

Map<String, dynamic> _$TutorSummaryToJson(_TutorSummary instance) =>
    <String, dynamic>{
      'id': instance.id,
      'fullName': instance.fullName,
      'teachingMode': _$TeachingModeEnumMap[instance.teachingMode]!,
      'yearsOfExperience': instance.yearsOfExperience,
      'reviewCount': instance.reviewCount,
      'hourlyRate': const MoneyConverter().toJson(instance.hourlyRate),
      'ratingAverage': instance.ratingAverage,
      'subjects': instance.subjects,
      'bio': instance.bio,
      'area': instance.area,
      'nextAvailableAt': instance.nextAvailableAt?.toIso8601String(),
      'avatarUrl': instance.avatarUrl,
    };

const _$TeachingModeEnumMap = {
  TeachingMode.online: 'Online',
  TeachingMode.offline: 'Offline',
  TeachingMode.both: 'Both',
};
