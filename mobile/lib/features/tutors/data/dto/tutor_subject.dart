// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'tutor_subject.freezed.dart';
part 'tutor_subject.g.dart';

/// Cặp môn + cấp học gia sư dạy (`TutorSubjectDto`).
@freezed
abstract class TutorSubject with _$TutorSubject {
  const factory TutorSubject({
    required String subjectId,
    required String subjectName,
    required String gradeLevelId,
    required String gradeLevelName,
  }) = _TutorSubject;

  factory TutorSubject.fromJson(Map<String, Object?> json) =>
      _$TutorSubjectFromJson(json);
}
