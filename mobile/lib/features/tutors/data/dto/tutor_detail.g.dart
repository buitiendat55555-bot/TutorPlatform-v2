// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'tutor_detail.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_TutorDetail _$TutorDetailFromJson(Map<String, dynamic> json) => _TutorDetail(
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
  availability:
      (json['availability'] as List<dynamic>?)
          ?.map((e) => AvailabilitySlot.fromJson(e as Map<String, dynamic>))
          .toList() ??
      const <AvailabilitySlot>[],
  bio: json['bio'] as String?,
  area: json['area'] as String?,
  introVideoUrl: json['introVideoUrl'] as String?,
  avatarUrl: json['avatarUrl'] as String?,
  nextAvailableAt: json['nextAvailableAt'] == null
      ? null
      : DateTime.parse(json['nextAvailableAt'] as String),
);

Map<String, dynamic> _$TutorDetailToJson(_TutorDetail instance) =>
    <String, dynamic>{
      'id': instance.id,
      'fullName': instance.fullName,
      'teachingMode': _$TeachingModeEnumMap[instance.teachingMode]!,
      'yearsOfExperience': instance.yearsOfExperience,
      'reviewCount': instance.reviewCount,
      'hourlyRate': const MoneyConverter().toJson(instance.hourlyRate),
      'ratingAverage': instance.ratingAverage,
      'subjects': instance.subjects,
      'availability': instance.availability,
      'bio': instance.bio,
      'area': instance.area,
      'introVideoUrl': instance.introVideoUrl,
      'avatarUrl': instance.avatarUrl,
      'nextAvailableAt': instance.nextAvailableAt?.toIso8601String(),
    };

const _$TeachingModeEnumMap = {
  TeachingMode.online: 'Online',
  TeachingMode.offline: 'Offline',
  TeachingMode.both: 'Both',
};
