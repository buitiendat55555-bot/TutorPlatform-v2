// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'tutor_review.freezed.dart';
part 'tutor_review.g.dart';

/// `TutorReviewDto`: đánh giá công khai của học viên.
@freezed
abstract class TutorReview with _$TutorReview {
  const factory TutorReview({
    required String id,
    required String studentName,
    required int rating,
    required DateTime createdAt,
    String? comment,
  }) = _TutorReview;

  factory TutorReview.fromJson(Map<String, Object?> json) =>
      _$TutorReviewFromJson(json);
}
