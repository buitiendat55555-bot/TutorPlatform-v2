import 'package:flutter/material.dart';

/// Chữ theo skill `ui-design-system` mục 4.
/// Tiêu đề: Lora (serif), thân bài + UI: Be Vietnam Pro. Font bundle offline
/// trong `assets/fonts/`, khai báo ở `pubspec.yaml`.
abstract final class AppTypography {
  static const String headingFamily = 'Lora';
  static const String bodyFamily = 'BeVietnamPro';

  /// Thang cỡ 12 / 14 / 16 / 18 / 22 / 28 / 36 / 48.
  static const double size12 = 12;
  static const double size14 = 14;
  static const double size16 = 16;
  static const double size18 = 18;
  static const double size22 = 22;
  static const double size28 = 28;
  static const double size36 = 36;
  static const double size48 = 48;

  static const double _headingHeight = 1.15;
  static const double _bodyHeight = 1.6;

  /// Lora là variable font (trục `wght`), nên đặt cả `fontVariations` để
  /// độ đậm hiển thị đúng thay vì để engine tự làm đậm giả.
  static TextStyle _heading(double size, FontWeight weight) => TextStyle(
    fontFamily: headingFamily,
    fontSize: size,
    fontWeight: weight,
    fontVariations: [FontVariation.weight(weight.value.toDouble())],
    height: _headingHeight,
    letterSpacing: -0.01 * size,
  );

  static TextStyle _body(double size, FontWeight weight, {double? height}) =>
      TextStyle(
        fontFamily: bodyFamily,
        fontSize: size,
        fontWeight: weight,
        height: height ?? _bodyHeight,
      );

  /// TextTheme chưa gắn màu; màu được áp trong `app_theme.dart`.
  static TextTheme textTheme() => TextTheme(
    displayLarge: _heading(size48, FontWeight.w600),
    displayMedium: _heading(size36, FontWeight.w600),
    displaySmall: _heading(size28, FontWeight.w600),
    headlineLarge: _heading(size36, FontWeight.w600),
    headlineMedium: _heading(size28, FontWeight.w600),
    headlineSmall: _heading(size22, FontWeight.w600),
    titleLarge: _heading(size22, FontWeight.w600),
    titleMedium: _body(size18, FontWeight.w600, height: 1.4),
    titleSmall: _body(size16, FontWeight.w600, height: 1.4),
    bodyLarge: _body(size16, FontWeight.w400),
    bodyMedium: _body(size14, FontWeight.w400),
    bodySmall: _body(size12, FontWeight.w400),
    labelLarge: _body(size16, FontWeight.w600, height: 1.25),
    labelMedium: _body(size14, FontWeight.w500, height: 1.25),
    labelSmall: _body(size12, FontWeight.w500, height: 1.25),
  );
}
