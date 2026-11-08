// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'tutor_subject.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_TutorSubject _$TutorSubjectFromJson(Map<String, dynamic> json) =>
    _TutorSubject(
      subjectId: json['subjectId'] as String,
      subjectName: json['subjectName'] as String,
      gradeLevelId: json['gradeLevelId'] as String,
      gradeLevelName: json['gradeLevelName'] as String,
    );

Map<String, dynamic> _$TutorSubjectToJson(_TutorSubject instance) =>
    <String, dynamic>{
      'subjectId': instance.subjectId,
      'subjectName': instance.subjectName,
      'gradeLevelId': instance.gradeLevelId,
      'gradeLevelName': instance.gradeLevelName,
    };
