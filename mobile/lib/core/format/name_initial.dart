import 'package:flutter/widgets.dart';

/// Chữ cái đầu của TÊN trong họ tên Việt (từ cuối): "Nguyễn Văn An" ⇒ "A",
/// "Trần Lan" ⇒ "L". Lấy tên thay vì họ để các ô trong lớp nhóm ít trùng chữ
/// (nhiều người cùng họ Nguyễn). Dùng `characters` để giữ nguyên chữ có dấu
/// ("Ánh" ⇒ "Á"). Tên rỗng ⇒ "?".
String nameInitial(String fullName) {
  final words = fullName.trim().split(RegExp(r'\s+'));
  final last = words.isEmpty ? '' : words.last;
  if (last.isEmpty) return '?';
  return last.characters.first.toUpperCase();
}

/// TÊN gọi trong họ tên Việt (từ cuối): "Nguyễn Thị Lan" ⇒ "Lan". Dùng cho
/// lời chào ở trang chủ học viên và gia sư (Đợt 12: trước đây trang chủ gia
/// sư chào cả họ tên). Tên rỗng ⇒ "".
String givenName(String fullName) {
  final words = fullName.trim().split(RegExp(r'\s+'));
  return words.isEmpty ? '' : words.last;
}
