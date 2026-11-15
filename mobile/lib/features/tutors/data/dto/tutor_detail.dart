// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/core/format/money_converter.dart';
import 'package:tutorplatform/features/tutors/data/dto/availability_slot.dart';
import 'package:tutorplatform/features/tutors/data/dto/teaching_mode.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_subject.dart';

part 'tutor_detail.freezed.dart';
part 'tutor_detail.g.dart';

/// `PublicTutorProfileDto`: hồ sơ công khai của gia sư.
@freezed
abstract class TutorDetail with _$TutorDetail {
  const factory TutorDetail({
    required String id,
    required String fullName,
    required TeachingMode teachingMode,
    required int yearsOfExperience,
    required int reviewCount,
    @MoneyConverter() required int hourlyRate,
    @Default(0.0) double ratingAverage,
    @Default(<TutorSubject>[]) List<TutorSubject> subjects,
    @Default(<AvailabilitySlot>[]) List<AvailabilitySlot> availability,
    String? bio,
    String? area,
    String? introVideoUrl,

    /// Đường dẫn tương đối tới ảnh đại diện; null khi chưa có ảnh.
    String? avatarUrl,

    /// Mốc UTC của khung rảnh gần nhất; null khi chưa có.
    DateTime? nextAvailableAt,
  }) = _TutorDetail;

  factory TutorDetail.fromJson(Map<String, Object?> json) =>
      _$TutorDetailFromJson(json);
}
