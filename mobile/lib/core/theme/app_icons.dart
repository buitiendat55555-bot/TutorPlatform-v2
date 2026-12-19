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

  static const IconData starFill = IconData(
    0xe46a,
    fontFamily: 'PhosphorFill',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData mapPin = IconData(
    0xe316,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData caretRight = IconData(
    0xe13a,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData caretLeft = IconData(
    0xe138,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData slidersHorizontal = IconData(
    0xe434,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData videoCamera = IconData(
    0xe4da,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData clock = IconData(
    0xe19a,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData creditCard = IconData(
    0xe1d2,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData close = IconData(
    0xe4f6,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData check = IconData(
    0xe182,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData calendarCheck = IconData(
    0xe712,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData plus = IconData(
    0xe3d4,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData minus = IconData(
    0xe32a,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData star = IconData(
    0xe46a,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData info = IconData(
    0xe2ce,
    fontFamily: 'PhosphorRegular',
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData paperclip = IconData(
    0xe39a,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData paperPlaneRight = IconData(
    0xe396,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData fileText = IconData(
    0xe23a,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData downloadSimple = IconData(
    0xe20c,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData checks = IconData(
    0xe53a,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData image = IconData(
    0xe2ca,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData microphone = IconData(
    0xe326,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData microphoneSlash = IconData(
    0xe328,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData videoCameraSlash = IconData(
    0xe4dc,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData phoneDisconnect = IconData(
    0xe3bc,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData camera = IconData(
    0xe10e,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData cameraRotate = IconData(
    0xe7a4,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData speakerHigh = IconData(
    0xe44a,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData speakerSlash = IconData(
    0xe45a,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData waveform = IconData(
    0xe802,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData pencilSimple = IconData(
    0xe3b4,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData eraser = IconData(
    0xe21e,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData rectangle = IconData(
    0xe3f0,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData circle = IconData(
    0xe18a,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData textT = IconData(
    0xe48a,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData arrowCounterClockwise = IconData(
    0xe038,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData trash = IconData(
    0xe4a6,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData floppyDisk = IconData(
    0xe248,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData chalkboard = IconData(
    0xe5fc,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData lineSegment = IconData(
    0xe6d2,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData highlighter = IconData(
    0xec76,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData bank = IconData(
    0xe0b4,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData hourglass = IconData(
    0xe2b2,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData robot = IconData(
    0xe762,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData sparkle = IconData(
    0xe6a2,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData lightbulb = IconData(
    0xe2dc,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData cards = IconData(
    0xe0f8,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData hardDrives = IconData(
    0xe2a0,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData plugsConnected = IconData(
    0xeb5a,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData stop = IconData(
    0xe46c,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData copy = IconData(
    0xe1ca,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData uploadSimple = IconData(
    0xe4c0,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData listChecks = IconData(
    0xeadc,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData files = IconData(
    0xe710,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData googleLogo = IconData(
    0xe292,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData trophy = IconData(
    0xe67e,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData medal = IconData(
    0xe320,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData clipboardText = IconData(
    0xe198,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData notePencil = IconData(
    0xe34c,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData lightning = IconData(
    0xe2de,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData crown = IconData(
    0xe614,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData timer = IconData(
    0xe492,
    fontFamily: _family,
    fontPackage: _package,
    matchTextDirection: true,
  );

  static const IconData hand = IconData(
    0xe298,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData caretDown = IconData(
    0xe136,
    fontFamily: _family,
    fontPackage: _package,
  );

  /// Lớp học nhóm (Đợt 3).
  static const IconData qrCode = IconData(
    0xe3e6,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData usersThree = IconData(
    0xe68e,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData handPalm = IconData(
    0xe57e,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData coffee = IconData(
    0xe1c2,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData moon = IconData(
    0xe330,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData sun = IconData(
    0xe472,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData circleHalf = IconData(
    0xe18c,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData thumbsUp = IconData(
    0xe48e,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData eyes = IconData(
    0xee5c,
    fontFamily: _family,
    fontPackage: _package,
  );

  // Đợt 11: icon môn học, lối tắt và bản tô đặc cho thanh điều hướng.

  static const IconData atom = IconData(
    0xe5e4,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData flask = IconData(
    0xe79e,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData translate = IconData(
    0xe4a2,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData penNib = IconData(
    0xe3ac,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData mathOperations = IconData(
    0xe31e,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData plant = IconData(
    0xebae,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData leaf = IconData(
    0xe2da,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData dna = IconData(
    0xe924,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData globeHemisphereEast = IconData(
    0xe28a,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData musicNotes = IconData(
    0xe340,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData code = IconData(
    0xe1bc,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData tree = IconData(
    0xe6da,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData scroll = IconData(
    0xeb7a,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData exam = IconData(
    0xe742,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData sealCheck = IconData(
    0xe606,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData arrowRight = IconData(
    0xe06c,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData fire = IconData(
    0xe242,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData calculator = IconData(
    0xe538,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData house = IconData(
    0xe2c2,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData compassFill = IconData(
    0xe1c8,
    fontFamily: 'PhosphorFill',
    fontPackage: _package,
  );

  static const IconData calendarBlankFill = IconData(
    0xe10a,
    fontFamily: 'PhosphorFill',
    fontPackage: _package,
  );

  static const IconData chatCircleText = IconData(
    0xe16e,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData heart = IconData(
    0xe2a8,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData heartFill = IconData(
    0xe2a8,
    fontFamily: 'PhosphorFill',
    fontPackage: _package,
  );

  /// Bình chọn nhanh (Đợt 17).
  static const IconData chartBarHorizontal = IconData(
    0xe152,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData projectorScreen = IconData(
    0xe658,
    fontFamily: _family,
    fontPackage: _package,
  );

  static const IconData chatCircleFill = IconData(
    0xe168,
    fontFamily: 'PhosphorFill',
    fontPackage: _package,
  );

  static const IconData walletFill = IconData(
    0xe68a,
    fontFamily: 'PhosphorFill',
    fontPackage: _package,
  );

  static const IconData userCircleFill = IconData(
    0xe4c4,
    fontFamily: 'PhosphorFill',
    fontPackage: _package,
  );

  static const IconData chalkboardTeacherFill = IconData(
    0xe600,
    fontFamily: 'PhosphorFill',
    fontPackage: _package,
  );

  static const IconData sparkleFill = IconData(
    0xe6a2,
    fontFamily: 'PhosphorFill',
    fontPackage: _package,
  );

  static const IconData fireFill = IconData(
    0xe242,
    fontFamily: 'PhosphorFill',
    fontPackage: _package,
  );
}
