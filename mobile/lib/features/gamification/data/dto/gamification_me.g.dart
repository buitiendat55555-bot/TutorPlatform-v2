// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'gamification_me.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_GamificationBadge _$GamificationBadgeFromJson(Map<String, dynamic> json) =>
    _GamificationBadge(
      code: json['code'] as String,
      name: json['name'] as String,
      description: json['description'] as String,
      earned: json['earned'] as bool,
      awardedAt: json['awardedAt'] == null
          ? null
          : DateTime.parse(json['awardedAt'] as String),
    );

Map<String, dynamic> _$GamificationBadgeToJson(_GamificationBadge instance) =>
    <String, dynamic>{
      'code': instance.code,
      'name': instance.name,
      'description': instance.description,
      'earned': instance.earned,
      'awardedAt': instance.awardedAt?.toIso8601String(),
    };

_XpEntry _$XpEntryFromJson(Map<String, dynamic> json) => _XpEntry(
  kind: json['kind'] as String,
  points: (json['points'] as num).toInt(),
  createdAt: DateTime.parse(json['createdAt'] as String),
);

Map<String, dynamic> _$XpEntryToJson(_XpEntry instance) => <String, dynamic>{
  'kind': instance.kind,
  'points': instance.points,
  'createdAt': instance.createdAt.toIso8601String(),
};

_GamificationMe _$GamificationMeFromJson(Map<String, dynamic> json) =>
    _GamificationMe(
      totalXp: (json['totalXp'] as num).toInt(),
      level: (json['level'] as num).toInt(),
      xpIntoLevel: (json['xpIntoLevel'] as num).toInt(),
      xpForNextLevel: (json['xpForNextLevel'] as num).toInt(),
      badges:
          (json['badges'] as List<dynamic>?)
              ?.map(
                (e) => GamificationBadge.fromJson(e as Map<String, dynamic>),
              )
              .toList() ??
          const <GamificationBadge>[],
      recent:
          (json['recent'] as List<dynamic>?)
              ?.map((e) => XpEntry.fromJson(e as Map<String, dynamic>))
              .toList() ??
          const <XpEntry>[],
    );

Map<String, dynamic> _$GamificationMeToJson(_GamificationMe instance) =>
    <String, dynamic>{
      'totalXp': instance.totalXp,
      'level': instance.level,
      'xpIntoLevel': instance.xpIntoLevel,
      'xpForNextLevel': instance.xpForNextLevel,
      'badges': instance.badges,
      'recent': instance.recent,
    };
