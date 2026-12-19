import 'package:flutter/material.dart';

/// Token màu nhận diện "Vở ô li" (docs/design/DINH-HUONG-GIAO-DIEN.md mục 3).
/// Giá trị phải khớp `web/src/styles/tokens.css`.
/// Component không dùng trực tiếp lớp này mà đọc qua `Theme.of(context)` /
/// `context.appColors`.
///
/// Ánh xạ tên với web: phía web bám tên biến của shadcn, nên
/// `muted` (mobile, chữ phụ) = `--muted-foreground` (web) và
/// `accent` (mobile, vàng mai) = `--highlight` (web); các token còn lại
/// cùng tên (`primaryForeground` = `--primary-foreground`...).
@immutable
class AppColors {
  const new({
    required this.background,
    required this.surface,
    required this.surfaceAlt,
    required this.foreground,
    required this.muted,
    required this.border,
    required this.primary,
    required this.primaryForeground,
    required this.primaryStrong,
    required this.primarySoft,
    required this.accent,
    required this.accentForeground,
    required this.ink,
    required this.gridLine,
    required this.marginLine,
    required this.hero,
    required this.heroForeground,
    required this.heroEdge,
    required this.success,
    required this.warning,
    required this.danger,
  });

  /// Nền màn hình: "giấy vở" trắng ngả xanh (sáng) / "bảng đen" (tối).
  final Color background;
  final Color surface;

  /// Vùng lõm: ô tìm kiếm, chip chưa chọn, nền ảnh đại diện.
  final Color surfaceAlt;
  final Color foreground;
  final Color muted;
  final Color border;

  /// Xanh bảng.
  final Color primary;

  /// Chữ trên nền `primary`: trắng ở chế độ sáng, gần đen ở chế độ tối để
  /// đạt tương phản ≥ 4.5:1.
  final Color primaryForeground;

  /// Mép dưới của nút chính / thẻ hero (hiệu ứng có độ dày).
  final Color primaryStrong;
  final Color primarySoft;

  /// Vàng mai: sao, XP, chuỗi ngày, ăn mừng. Chỉ làm nền hoặc icon đi kèm
  /// chữ, KHÔNG làm màu chữ (tương phản với nền trắng < 3:1).
  final Color accent;

  /// Chữ trên nền `accent`.
  final Color accentForeground;

  /// Mực tím: chữ viết tay, chú thích minh hoạ (1–2 chỗ mỗi màn).
  final Color ink;

  /// Dòng kẻ ô li.
  final Color gridLine;

  /// Đường lề đỏ của vở.
  final Color marginLine;

  /// Thẻ nổi bật (hero): sáng = xanh bảng chữ trắng; tối = xanh bảng sâu chữ
  /// phấn (mảng bạc hà lớn ở chế độ tối quá chói).
  final Color hero;
  final Color heroForeground;
  final Color heroEdge;
  final Color success;
  final Color warning;
  final Color danger;

  static const AppColors light = AppColors(
    background: Color(0xFFF4F6F3),
    surface: Color(0xFFFFFFFF),
    surfaceAlt: Color(0xFFEAEFEB),
    foreground: Color(0xFF14201B),
    muted: Color(0xFF566660),
    border: Color(0xFFDAE2DD),
    primary: Color(0xFF0B6B55),
    primaryForeground: Color(0xFFFFFFFF),
    primaryStrong: Color(0xFF064A3A),
    primarySoft: Color(0xFFDDF0E8),
    accent: Color(0xFFF5B300),
    accentForeground: Color(0xFF14201B),
    ink: Color(0xFF5B3FC4),
    gridLine: Color(0xFFE2E0F0),
    marginLine: Color(0xFFF0B9B0),
    hero: Color(0xFF0B6B55),
    heroForeground: Color(0xFFFFFFFF),
    heroEdge: Color(0xFF064A3A),
    success: Color(0xFF1F7A4A),
    warning: Color(0xFFA0600A),
    danger: Color(0xFFC2352B),
  );

  static const AppColors dark = AppColors(
    background: Color(0xFF0E1613),
    surface: Color(0xFF15201C),
    surfaceAlt: Color(0xFF1C2A25),
    foreground: Color(0xFFE8EFEA),
    muted: Color(0xFF9AACA4),
    border: Color(0xFF26372F),
    primary: Color(0xFF4CCFA5),
    primaryForeground: Color(0xFF04201A),
    primaryStrong: Color(0xFF2E9C7A),
    primarySoft: Color(0xFF173A30),
    accent: Color(0xFFFFCE4A),
    accentForeground: Color(0xFF14201B),
    ink: Color(0xFFB7A4FF),
    gridLine: Color(0xFF1D2B26),
    marginLine: Color(0xFF4B2C2A),
    hero: Color(0xFF17473A),
    heroForeground: Color(0xFFE8EFEA),
    heroEdge: Color(0xFF0B2A22),
    success: Color(0xFF5CD08E),
    warning: Color(0xFFF0B44C),
    danger: Color(0xFFFF7A6B),
  );

  /// Màu cố định của logo (Đợt 16, `docs/brand/`): không đổi theo sáng/tối,
  /// giống web `logo.svg` và icon Android (`ic_launcher_*.xml`).
  static const Color brandBg = Color(0xFF1E8A6E);
  static const Color brandEdge = Color(0xFF14644F);
  static const Color brandPage = Color(0xFFFFFFFF);
  static const Color brandRule = Color(0xFFCFE8DE);
  static const Color brandSun = Color(0xFFF4B400);
}
