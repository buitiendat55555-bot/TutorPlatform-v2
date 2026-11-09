/// Vai trò trong hệ thống; tên khớp chuỗi backend trả trong `roles`.
enum AppRole {
  student('Student'),
  tutor('Tutor'),
  admin('Admin');

  new(this.wireName);

  final String wireName;

  static AppRole? tryParse(String? value) {
    for (final role in values) {
      if (role.wireName == value) return role;
    }
    return null;
  }

  /// Trang chủ của vai trò (sau đăng nhập / khi đổi vai trò).
  String get homePath => switch (this) {
    AppRole.student => '/',
    AppRole.tutor => '/gia-su-cua-toi',
    AppRole.admin => '/quan-tri',
  };
}
