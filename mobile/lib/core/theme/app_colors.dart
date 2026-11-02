import 'package:flutter/material.dart';

/// Token màu của hệ thống thiết kế (skill `ui-design-system`, mục 3).
/// Giá trị phải khớp `web/src/styles/tokens.css`.
/// Component không dùng trực tiếp lớp này mà đọc qua `Theme.of(context)`.
@immutable
class AppColors {
  const new({
    required this.background,
    required this.surface,
    required this.foreground,
    required this.muted,
    required this.border,
    required this.primary,
    required this.primarySoft,
    required this.accent,
    required this.success,
    required this.warning,
    required this.danger,
    required this.onPrimary,
  });

  final Color background;
  final Color surface;
  final Color foreground;
  final Color muted;
  final Color border;
  final Color primary;
  final Color primarySoft;
  final Color accent;
  final Color success;
  final Color warning;
  final Color danger;

  /// Màu chữ trên nền `primary` (không có token riêng trên web: trắng ở chế
  /// độ sáng, nền tối ở chế độ tối để đạt tương phản ≥ 4.5:1).
  final Color onPrimary;

  static const AppColors light = AppColors(
    background: Color(0xFFFBF8F3),
    surface: Color(0xFFFFFFFF),
    foreground: Color(0xFF1B1F23),
    muted: Color(0xFF6B6560),
    border: Color(0xFFE8E1D6),
    primary: Color(0xFF0F5C4D),
    primarySoft: Color(0xFFE3EFEB),
    accent: Color(0xFFE07A3F),
    success: Color(0xFF2F7D4F),
    warning: Color(0xFFB7791F),
    danger: Color(0xFFB42318),
    onPrimary: Color(0xFFFFFFFF),
  );

  static const AppColors dark = AppColors(
    background: Color(0xFF14171A),
    surface: Color(0xFF1C2024),
    foreground: Color(0xFFECE7DF),
    muted: Color(0xFF9A948C),
    border: Color(0xFF2C3238),
    primary: Color(0xFF3FB59A),
    primarySoft: Color(0xFF183A33),
    accent: Color(0xFFF0935C),
    success: Color(0xFF5CC489),
    warning: Color(0xFFE3A845),
    danger: Color(0xFFF06A5D),
    onPrimary: Color(0xFF14171A),
  );
}
