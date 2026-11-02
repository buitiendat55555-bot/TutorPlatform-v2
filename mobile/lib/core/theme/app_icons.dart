import 'package:flutter/widgets.dart';

/// Icon Phosphor (trọng lượng regular) dùng trong ứng dụng.
///
/// Vì sao không import `package:phosphor_flutter/phosphor_flutter.dart`:
/// bản mới nhất (2.1.0) có `PhosphorIconData extends IconData`, nhưng từ
/// Flutter 3.44 `IconData` là `final class` nên package không biên dịch được
/// (issue "Support Flutter 3.44+" trên github.com/phosphor-icons/flutter,
/// chưa có bản sửa). Ta vẫn khai báo dependency `phosphor_flutter` để Flutter
/// bundle các file font của nó, rồi tự tạo `IconData` trỏ tới font đó.
/// Khi upstream sửa, thay lớp này bằng `PhosphorIconsRegular.*`.
///
/// Mã ký tự lấy từ `phosphor_flutter-2.1.0/lib/src/phosphor_icons_regular.dart`.
abstract final class AppIcons {
  static const String _family = 'PhosphorRegular';
  static const String _package = 'phosphor_flutter';

  static const IconData bookOpenText = IconData(
    0xe8f2,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData magnifyingGlass = IconData(
    0xe30c,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );
}
