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

  static const IconData compass = IconData(
    0xe1c8,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData calendarBlank = IconData(
    0xe10a,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData chatCircle = IconData(
    0xe168,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData wallet = IconData(
    0xe68a,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData userCircle = IconData(
    0xe4c4,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData user = IconData(
    0xe4c2,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData signOut = IconData(
    0xe42a,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData eye = IconData(
    0xe220,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData eyeSlash = IconData(
    0xe224,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData envelopeSimple = IconData(
    0xe218,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData lockSimple = IconData(
    0xe308,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData warningCircle = IconData(
    0xe4e2,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData checkCircle = IconData(
    0xe184,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData arrowLeft = IconData(
    0xe058,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData graduationCap = IconData(
    0xe62c,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData chalkboardTeacher = IconData(
    0xe600,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData bell = IconData(
    0xe0ce,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData wifiSlash = IconData(
    0xe4f2,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData arrowsClockwise = IconData(
    0xe094,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData shieldWarning = IconData(
    0xe412,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData globe = IconData(
    0xe288,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData book = IconData(
    0xe0e2,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );
}
