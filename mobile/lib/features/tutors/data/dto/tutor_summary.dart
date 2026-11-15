// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/core/format/money_converter.dart';
import 'package:tutorplatform/features/tutors/data/dto/teaching_mode.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_subject.dart';

part 'tutor_summary.freezed.dart';
part 'tutor_summary.g.dart';

/// `TutorSummaryDto`: một dòng trong kết quả tìm gia sư.
@freezed
abstract class TutorSummary with _$TutorSummary {
  const factory TutorSummary({
    required String id,
    required String fullName,
    required TeachingMode teachingMode,
    required int yearsOfExperience,
    required int reviewCount,
    @MoneyConverter() required int hourlyRate,
    @Default(0.0) double ratingAverage,
    @Default(<TutorSubject>[]) List<TutorSubject> subjects,
    String? bio,
    String? area,

    /// Khung giờ trống gần nhất (backend tính); null khi không có.
    DateTime? nextAvailableAt,

    /// Đường dẫn tương đối tới ảnh đại diện; null khi chưa có ảnh.
    String? avatarUrl,
  }) = _TutorSummary;

  factory TutorSummary.fromJson(Map<String, Object?> json) =>
      _$TutorSummaryFromJson(json);
}
