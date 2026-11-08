// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'grade_level.freezed.dart';
part 'grade_level.g.dart';

/// `GradeLevelDto`: cấp học.
@freezed
abstract class GradeLevel with _$GradeLevel {
  const factory GradeLevel({
    required String id,
    required String name,
    required String slug,
    required int sortOrder,
  }) = _GradeLevel;

  factory GradeLevel.fromJson(Map<String, Object?> json) =>
      _$GradeLevelFromJson(json);
}
