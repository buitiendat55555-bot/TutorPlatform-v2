// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'tutor_review.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_TutorReview _$TutorReviewFromJson(Map<String, dynamic> json) => _TutorReview(
  id: json['id'] as String,
  studentName: json['studentName'] as String,
  rating: (json['rating'] as num).toInt(),
  createdAt: DateTime.parse(json['createdAt'] as String),
  comment: json['comment'] as String?,
);

Map<String, dynamic> _$TutorReviewToJson(_TutorReview instance) =>
    <String, dynamic>{
      'id': instance.id,
      'studentName': instance.studentName,
      'rating': instance.rating,
      'createdAt': instance.createdAt.toIso8601String(),
      'comment': instance.comment,
    };
