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
