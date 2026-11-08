import 'package:flutter/material.dart';

/// Token màu của hệ thống thiết kế (skill `ui-design-system`, mục 3).
/// Giá trị phải khớp `web/src/styles/tokens.css`.
/// Component không dùng trực tiếp lớp này mà đọc qua `Theme.of(context)`.
///
/// Ánh xạ tên với web: phía web bám tên biến của shadcn, nên
/// `muted` (mobile, chữ phụ) = `--muted-foreground` (web) và
/// `accent` (mobile, cam đất nung) = `--highlight` (web); các token còn lại
/// cùng tên (`primaryForeground` = `--primary-foreground`...).
@immutable
class AppColors {
  const new({
    required this.background,
    required this.surface,
    required this.foreground,
    required this.muted,
    required this.border,
    required this.primary,
    required this.primaryForeground,
    required this.primarySoft,
    required this.accent,
    required this.accentForeground,
    required this.success,
    required this.warning,
    required this.danger,
  });

  final Color background;
  final Color surface;
  final Color foreground;
  final Color muted;
  final Color border;
  final Color primary;

  /// Chữ trên nền `primary` (web: `--primary-foreground`): trắng ở chế độ
  /// sáng, nền tối ở chế độ tối để đạt tương phản ≥ 4.5:1.
  final Color primaryForeground;
  final Color primarySoft;
  final Color accent;

  /// Chữ trên nền `accent`. Chữ trắng trên #E07A3F chỉ ~3.5:1 nên dùng màu
  /// tối ở cả hai chế độ để đạt ≥ 4.5:1.
  final Color accentForeground;
  final Color success;
  final Color warning;
  final Color danger;

  static const AppColors light = AppColors(
    background: Color(0xFFFBF8F3),
    surface: Color(0xFFFFFFFF),
    foreground: Color(0xFF1B1F23),
    muted: Color(0xFF6B6560),
    border: Color(0xFFE8E1D6),
    primary: Color(0xFF0F5C4D),
    primaryForeground: Color(0xFFFFFFFF),
    primarySoft: Color(0xFFE3EFEB),
    accent: Color(0xFFE07A3F),
    accentForeground: Color(0xFF1B1F23),
    success: Color(0xFF2F7D4F),
    warning: Color(0xFFB7791F),
    danger: Color(0xFFB42318),
  );

  static const AppColors dark = AppColors(
    background: Color(0xFF14171A),
    surface: Color(0xFF1C2024),
    foreground: Color(0xFFECE7DF),
    muted: Color(0xFFA8A29A),
    border: Color(0xFF2C3238),
    primary: Color(0xFF3FB59A),
    primaryForeground: Color(0xFF14171A),
    primarySoft: Color(0xFF183A33),
    accent: Color(0xFFF0935C),
    accentForeground: Color(0xFF14171A),
    success: Color(0xFF5CC489),
    warning: Color(0xFFE3A845),
    danger: Color(0xFFF06A5D),
  );
}
