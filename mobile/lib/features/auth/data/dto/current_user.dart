// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'current_user.freezed.dart';
part 'current_user.g.dart';

/// `CurrentUserDto` của `GET /api/users/me`.
@freezed
abstract class CurrentUser with _$CurrentUser {
  const factory CurrentUser({
    required String id,
    required String email,
    required String fullName,
    required List<String> roles,
    required bool emailConfirmed,
    required DateTime createdAt,

    /// Đường dẫn tương đối tới ảnh đại diện; null khi chưa có ảnh.
    String? avatarUrl,
  }) = _CurrentUser;

  factory CurrentUser.fromJson(Map<String, Object?> json) =>
      _$CurrentUserFromJson(json);
}
