// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'my_tutor_profile.freezed.dart';
part 'my_tutor_profile.g.dart';

@JsonEnum(fieldRename: FieldRename.pascal)
enum TutorApproval { pending, approved, rejected, unknown }

/// Phần chỉ đọc của `MyTutorProfileDto` (hồ sơ được sửa trên web).
@freezed
abstract class MyTutorProfile with _$MyTutorProfile {
  const factory MyTutorProfile({
    required String id,
    @JsonKey(unknownEnumValue: TutorApproval.unknown)
    required TutorApproval status,
    String? rejectionReason,
  }) = _MyTutorProfile;

  factory MyTutorProfile.fromJson(Map<String, Object?> json) =>
      _$MyTutorProfileFromJson(json);
}
