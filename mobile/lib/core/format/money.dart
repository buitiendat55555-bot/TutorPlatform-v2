import 'package:intl/intl.dart';

final NumberFormat _vnd = NumberFormat.currency(
  locale: 'vi_VN',
  symbol: '₫',
  decimalDigits: 0,
);

/// Định dạng số tiền VND: `1250000` ⇒ `1.250.000 ₫` (dấu cách thường giữa số
/// và ký hiệu). Tiền luôn là số nguyên VND, không dùng `double` (quy tắc 7).
String formatVnd(int amount) =>
    _vnd.format(amount).replaceAll(RegExp(r'\s'), ' ');

/// Đọc số tiền từ JSON: số nguyên, số thực nguyên (`1250000.0`) hoặc chuỗi.
/// Số lẻ hoặc giá trị lạ ném [FormatException].
int parseVnd(Object? value) {
  if (value is int) return value;
  if (value is num) {
    if (value == value.truncate()) return value.toInt();
    throw FormatException('Số tiền không nguyên', value);
  }
  if (value is String) {
    final parsed = num.tryParse(value.trim());
    if (parsed != null) return parseVnd(parsed);
  }
  throw FormatException('Số tiền không hợp lệ', value);
}
