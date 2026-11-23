// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'assignment.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_AssignmentSummary _$AssignmentSummaryFromJson(Map<String, dynamic> json) =>
    _AssignmentSummary(
      id: json['id'] as String,
      bookingId: json['bookingId'] as String,
      subjectName: json['subjectName'] as String,
      tutorName: json['tutorName'] as String,
      studentName: json['studentName'] as String,
      title: json['title'] as String,
      dueAt: DateTime.parse(json['dueAt'] as String),
      status: $enumDecode(
        _$AssignmentStatusEnumMap,
        json['status'],
        unknownValue: AssignmentStatus.unknown,
      ),
      createdAt: DateTime.parse(json['createdAt'] as String),
      submittedAt: json['submittedAt'] == null
          ? null
          : DateTime.parse(json['submittedAt'] as String),
      aiScore: const ScoreConverter().fromJson(json['aiScore']),
      finalScore: const ScoreConverter().fromJson(json['finalScore']),
    );

Map<String, dynamic> _$AssignmentSummaryToJson(_AssignmentSummary instance) =>
    <String, dynamic>{
      'id': instance.id,
      'bookingId': instance.bookingId,
      'subjectName': instance.subjectName,
      'tutorName': instance.tutorName,
      'studentName': instance.studentName,
      'title': instance.title,
      'dueAt': instance.dueAt.toIso8601String(),
      'status': _$AssignmentStatusEnumMap[instance.status]!,
      'createdAt': instance.createdAt.toIso8601String(),
      'submittedAt': instance.submittedAt?.toIso8601String(),
      'aiScore': const ScoreConverter().toJson(instance.aiScore),
      'finalScore': const ScoreConverter().toJson(instance.finalScore),
    };

const _$AssignmentStatusEnumMap = {
  AssignmentStatus.open: 'Open',
  AssignmentStatus.submitted: 'Submitted',
  AssignmentStatus.graded: 'Graded',
  AssignmentStatus.unknown: 'Unknown',
};

_Assignment _$AssignmentFromJson(Map<String, dynamic> json) => _Assignment(
  id: json['id'] as String,
  bookingId: json['bookingId'] as String,
  subjectName: json['subjectName'] as String,
  tutorId: json['tutorId'] as String,
  tutorName: json['tutorName'] as String,
  studentId: json['studentId'] as String,
  studentName: json['studentName'] as String,
  title: json['title'] as String,
  instructions: json['instructions'] as String,
  dueAt: DateTime.parse(json['dueAt'] as String),
  status: $enumDecode(
    _$AssignmentStatusEnumMap,
    json['status'],
    unknownValue: AssignmentStatus.unknown,
  ),
  createdAt: DateTime.parse(json['createdAt'] as String),
  maxScore: json['maxScore'] == null
      ? 10.0
      : const ScoreConverter().fromJson(json['maxScore']),
  submissionText: json['submissionText'] as String?,
  submittedAt: json['submittedAt'] == null
      ? null
      : DateTime.parse(json['submittedAt'] as String),
  aiScore: const ScoreConverter().fromJson(json['aiScore']),
  aiFeedback: json['aiFeedback'] as String?,
  aiGradedAt: json['aiGradedAt'] == null
      ? null
      : DateTime.parse(json['aiGradedAt'] as String),
  finalScore: const ScoreConverter().fromJson(json['finalScore']),
  tutorFeedback: json['tutorFeedback'] as String?,
  gradedAt: json['gradedAt'] == null
      ? null
      : DateTime.parse(json['gradedAt'] as String),
);

Map<String, dynamic> _$AssignmentToJson(_Assignment instance) =>
    <String, dynamic>{
      'id': instance.id,
      'bookingId': instance.bookingId,
      'subjectName': instance.subjectName,
      'tutorId': instance.tutorId,
      'tutorName': instance.tutorName,
      'studentId': instance.studentId,
      'studentName': instance.studentName,
      'title': instance.title,
      'instructions': instance.instructions,
      'dueAt': instance.dueAt.toIso8601String(),
      'status': _$AssignmentStatusEnumMap[instance.status]!,
      'createdAt': instance.createdAt.toIso8601String(),
      'maxScore': const ScoreConverter().toJson(instance.maxScore),
      'submissionText': instance.submissionText,
      'submittedAt': instance.submittedAt?.toIso8601String(),
      'aiScore': const ScoreConverter().toJson(instance.aiScore),
      'aiFeedback': instance.aiFeedback,
      'aiGradedAt': instance.aiGradedAt?.toIso8601String(),
      'finalScore': const ScoreConverter().toJson(instance.finalScore),
      'tutorFeedback': instance.tutorFeedback,
      'gradedAt': instance.gradedAt?.toIso8601String(),
    };
