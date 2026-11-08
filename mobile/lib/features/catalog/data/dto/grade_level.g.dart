// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'grade_level.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_GradeLevel _$GradeLevelFromJson(Map<String, dynamic> json) => _GradeLevel(
  id: json['id'] as String,
  name: json['name'] as String,
  slug: json['slug'] as String,
  sortOrder: (json['sortOrder'] as num).toInt(),
);

Map<String, dynamic> _$GradeLevelToJson(_GradeLevel instance) =>
    <String, dynamic>{
      'id': instance.id,
      'name': instance.name,
      'slug': instance.slug,
      'sortOrder': instance.sortOrder,
    };
