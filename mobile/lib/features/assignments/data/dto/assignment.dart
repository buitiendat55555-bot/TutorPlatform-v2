// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'assignment.freezed.dart';
part 'assignment.g.dart';

/// `AssignmentStatus`; giá trị lạ từ server rơi về [unknown].
@JsonEnum(fieldRename: FieldRename.pascal)
enum AssignmentStatus { open, submitted, graded, unknown }

/// Điểm thập phân của API (số, `8.5` hoặc chuỗi) ⇄ `double?`.
class ScoreConverter implements JsonConverter<double?, Object?> {
  const new();

  @override
  double? fromJson(Object? json) {
    if (json == null) return null;
    if (json is num) return json.toDouble();
    return double.tryParse('$json'.replaceAll(',', '.'));
  }

  @override
  Object? toJson(double? object) => object;
}

/// `AssignmentSummaryDto`: một dòng của danh sách bài tập.
@freezed
abstract class AssignmentSummary with _$AssignmentSummary {
  const factory AssignmentSummary({
    required String id,
    required String bookingId,
    required String subjectName,
    required String tutorName,
    required String studentName,
    required String title,
    required DateTime dueAt,
    @JsonKey(unknownEnumValue: AssignmentStatus.unknown)
    required AssignmentStatus status,
    required DateTime createdAt,
    DateTime? submittedAt,
    @ScoreConverter() double? aiScore,
    @ScoreConverter() double? finalScore,
  }) = _AssignmentSummary;

  factory AssignmentSummary.fromJson(Map<String, Object?> json) =>
      _$AssignmentSummaryFromJson(json);
}

/// `AssignmentDto`: chi tiết một bài tập (đề, bài nộp, điểm AI, điểm cuối).
@freezed
abstract class Assignment with _$Assignment {
  const factory Assignment({
    required String id,
    required String bookingId,
    required String subjectName,
    required String tutorId,
    required String tutorName,
    required String studentId,
    required String studentName,
    required String title,
    required String instructions,
    required DateTime dueAt,
    @JsonKey(unknownEnumValue: AssignmentStatus.unknown)
    required AssignmentStatus status,
    required DateTime createdAt,
    @ScoreConverter() @Default(10.0) double? maxScore,
    String? submissionText,
    DateTime? submittedAt,
    @ScoreConverter() double? aiScore,
    String? aiFeedback,
    DateTime? aiGradedAt,
    @ScoreConverter() double? finalScore,
    String? tutorFeedback,
    DateTime? gradedAt,
  }) = _Assignment;

  const Assignment._();

  factory Assignment.fromJson(Map<String, Object?> json) =>
      _$AssignmentFromJson(json);

  /// Thang điểm (mặc định 10).
  double get max => maxScore ?? 10;
}
