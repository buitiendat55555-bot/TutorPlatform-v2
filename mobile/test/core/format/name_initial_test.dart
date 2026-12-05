import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/format/name_initial.dart';

void main() {
  test('lấy chữ đầu của tên (từ cuối), giữ dấu, viết hoa', () {
    expect(nameInitial('Nguyễn Minh Anh'), 'A');
    expect(nameInitial('Trần Lan'), 'L');
    expect(nameInitial('  lê   văn ánh  '), 'Á');
    expect(nameInitial('Đạt'), 'Đ');
  });

  test('tên rỗng hoặc toàn khoảng trắng ⇒ "?"', () {
    expect(nameInitial(''), '?');
    expect(nameInitial('   '), '?');
  });
}
