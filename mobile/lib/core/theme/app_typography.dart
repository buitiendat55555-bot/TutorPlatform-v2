import 'package:flutter/material.dart';

/// Chữ theo docs/design/DINH-HUONG-GIAO-DIEN.md mục 4.
/// Một họ chữ Be Vietnam Pro (thiết kế cho dấu tiếng Việt) cho toàn bộ UI;
/// tiêu đề dùng độ đậm 700–800 và khoảng chữ âm để tạo cá tính.
/// Chữ viết tay mực tím: Patrick Hand (đủ glyph tiếng Việt), chỉ cho lời nhắn
/// ngắn. Font bundle offline trong `assets/fonts/`, khai báo ở `pubspec.yaml`.
abstract final class AppTypography {
  /// Giữ tên `headingFamily` cho mã cũ; nay cùng họ với thân bài.
  static const String headingFamily = bodyFamily;
  static const String bodyFamily = 'BeVietnamPro';
  static const String handFamily = 'PatrickHand';

  /// Font dự phòng cho ký hiệu toán và chữ Hy Lạp (Đợt 12): Be Vietnam Pro
  /// không có Δ, π, α, √, ∞, ⇒, →… nên trước đây chữ thường (bài ôn, thẻ ôn)
  /// bị mất ký hiệu — nhất là khi không có font hệ thống để thay (ảnh golden).
  static const String mathFamily = 'NotoSansMath';
  static const List<String> fallback = [mathFamily];

  /// Thang cỡ 12 / 14 / 16 / 18 / 22 / 28 / 36.
  static const double size12 = 12;
  static const double size14 = 14;
  static const double size16 = 16;
  static const double size18 = 18;
  static const double size22 = 22;
  static const double size28 = 28;
  static const double size36 = 36;
  static const double size48 = 48;

  static TextStyle _heading(
    double size,
    FontWeight weight, {
    double height = 1.15,
    double tracking = -0.02,
  }) => TextStyle(
    fontFamily: bodyFamily,
    fontFamilyFallback: fallback,
    fontSize: size,
    fontWeight: weight,
    height: height,
    letterSpacing: tracking * size,
  );

  static TextStyle _body(double size, FontWeight weight, {double? height}) =>
      TextStyle(
        fontFamily: bodyFamily,
        fontFamilyFallback: fallback,
        fontSize: size,
        fontWeight: weight,
        height: height ?? 1.5,
      );

  /// Chữ viết tay (Patrick Hand). Màu đặt ở nơi dùng (thường là `ink`).
  static TextStyle hand(double size) =>
      TextStyle(
    fontFamily: handFamily,
    fontFamilyFallback: fallback,
    fontSize: size,
    height: 1.2,
  );

  /// Số liệu và tiền: chữ số đều độ rộng.
  static const List<FontFeature> tabular = [FontFeature.tabularFigures()];

  /// TextTheme chưa gắn màu; màu được áp trong `app_theme.dart`.
  static TextTheme textTheme() => TextTheme(
    displayLarge: _heading(size48, FontWeight.w800, height: 1.05),
    displayMedium: _heading(size36, FontWeight.w800, height: 1.1),
    displaySmall: _heading(size28, FontWeight.w800),
    headlineLarge: _heading(size36, FontWeight.w800, height: 1.1),
    headlineMedium: _heading(size28, FontWeight.w800),
    headlineSmall: _heading(size22, FontWeight.w800, height: 1.2),
    titleLarge: _heading(size22, FontWeight.w700, height: 1.2, tracking: -0.01),
    titleMedium: _heading(
      size18,
      FontWeight.w700,
      height: 1.3,
      tracking: -0.01,
    ),
    titleSmall: _body(size16, FontWeight.w600, height: 1.35),
    bodyLarge: _body(size16, FontWeight.w400),
    bodyMedium: _body(size14, FontWeight.w400),
    bodySmall: _body(size12, FontWeight.w500, height: 1.4),
    labelLarge: _body(size16, FontWeight.w700, height: 1.2),
    labelMedium: _body(size14, FontWeight.w600, height: 1.25),
    labelSmall: _body(size12, FontWeight.w600, height: 1.25),
  );
}
