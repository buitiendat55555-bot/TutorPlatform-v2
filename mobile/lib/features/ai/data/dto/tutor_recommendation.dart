// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/features/tutors/data/dto/teaching_mode.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_summary.dart';

part 'tutor_recommendation.freezed.dart';
part 'tutor_recommendation.g.dart';

/// Bộ lọc đã áp dụng cho gợi ý (`TutorNeedFiltersDto`).
@freezed
abstract class TutorNeedFilters with _$TutorNeedFilters {
  const factory TutorNeedFilters({
    String? subjectId,
    String? subject,
    String? gradeLevelId,
    String? gradeLevel,
    TeachingMode? mode,
    num? maxHourlyRate,
    String? area,
  }) = _TutorNeedFilters;

  factory TutorNeedFilters.fromJson(Map<String, Object?> json) =>
      _$TutorNeedFiltersFromJson(json);
}

/// Một gia sư được gợi ý kèm lý do dựng từ dữ liệu.
@freezed
abstract class TutorRecommendation with _$TutorRecommendation {
  const factory TutorRecommendation({
    required TutorSummary tutor,
    @Default(<String>[]) List<String> matchReasons,
  }) = _TutorRecommendation;

  factory TutorRecommendation.fromJson(Map<String, Object?> json) =>
      _$TutorRecommendationFromJson(json);
}

@freezed
abstract class TutorRecommendations with _$TutorRecommendations {
  const factory TutorRecommendations({
    @Default(TutorNeedFilters()) TutorNeedFilters filters,
    @Default(<TutorRecommendation>[]) List<TutorRecommendation> items,
  }) = _TutorRecommendations;

  factory TutorRecommendations.fromJson(Map<String, Object?> json) =>
      _$TutorRecommendationsFromJson(json);
}
