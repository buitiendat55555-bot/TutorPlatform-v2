import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_colors.dart';
import 'package:tutorplatform/core/theme/app_transitions.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';

/// Bo góc và khoảng cách (skill `ui-design-system` mục 5, lưới 4px).
abstract final class AppRadius {
  static const double control = 8;
  static const double card = 12;
  static const double avatar = 16;
}

abstract final class AppSpacing {
  static const double xs = 4;
  static const double sm = 8;
  static const double md = 12;
  static const double lg = 16;
  static const double xl = 24;
  static const double xxl = 32;
  static const double xxxl = 48;
  static const double huge = 64;
  static const double massive = 96;
}

/// Màu riêng không có chỗ trong `ColorScheme` của Material.
@immutable
class AppColorsExtension extends ThemeExtension<AppColorsExtension> {
  const new({
    required this.muted,
    required this.primarySoft,
    required this.accent,
    required this.success,
    required this.warning,
  });

  final Color muted;
  final Color primarySoft;
  final Color accent;
  final Color success;
  final Color warning;

  @override
  AppColorsExtension copyWith({
    Color? muted,
    Color? primarySoft,
    Color? accent,
    Color? success,
    Color? warning,
  }) => AppColorsExtension(
    muted: muted ?? this.muted,
    primarySoft: primarySoft ?? this.primarySoft,
    accent: accent ?? this.accent,
    success: success ?? this.success,
    warning: warning ?? this.warning,
  );

  @override
  AppColorsExtension lerp(AppColorsExtension? other, double t) {
    if (other == null) return this;
    return AppColorsExtension(
      muted: Color.lerp(muted, other.muted, t)!,
      primarySoft: Color.lerp(primarySoft, other.primarySoft, t)!,
      accent: Color.lerp(accent, other.accent, t)!,
      success: Color.lerp(success, other.success, t)!,
      warning: Color.lerp(warning, other.warning, t)!,
    );
  }
}

extension AppThemeContext on BuildContext {
  AppColorsExtension get appColors =>
      Theme.of(this).extension<AppColorsExtension>()!;
}

ThemeData buildLightTheme() => _buildTheme(AppColors.light, Brightness.light);

ThemeData buildDarkTheme() => _buildTheme(AppColors.dark, Brightness.dark);

ThemeData _buildTheme(AppColors c, Brightness brightness) {
  // Đặt tay toàn bộ ColorScheme (không fromSeed) để không lẫn tông tím mặc
  // định của Material 3.
  final scheme = ColorScheme(
    brightness: brightness,
    primary: c.primary,
    onPrimary: c.primaryForeground,
    primaryContainer: c.primarySoft,
    onPrimaryContainer: c.foreground,
    secondary: c.accent,
    onSecondary: c.accentForeground,
    secondaryContainer: c.primarySoft,
    onSecondaryContainer: c.foreground,
    tertiary: c.success,
    onTertiary: c.primaryForeground,
    error: c.danger,
    onError: c.primaryForeground,
    surface: c.surface,
    onSurface: c.foreground,
    onSurfaceVariant: c.muted,
    surfaceDim: c.background,
    surfaceBright: c.surface,
    surfaceContainerLowest: c.surface,
    surfaceContainerLow: c.surface,
    surfaceContainer: c.background,
    surfaceContainerHigh: c.background,
    surfaceContainerHighest: c.primarySoft,
    outline: c.border,
    outlineVariant: c.border,
    shadow: c.foreground,
    scrim: c.foreground,
    inverseSurface: c.foreground,
    onInverseSurface: c.background,
    inversePrimary: c.primarySoft,
    surfaceTint: Colors.transparent,
  );

  final textTheme = AppTypography.textTheme().apply(
    bodyColor: c.foreground,
    displayColor: c.foreground,
  );

  const controlShape = RoundedRectangleBorder(
    borderRadius: BorderRadius.all(Radius.circular(AppRadius.control)),
  );
  const buttonPadding = EdgeInsets.symmetric(
    horizontal: AppSpacing.xl,
    vertical: AppSpacing.md,
  );
  const buttonMinSize = Size(64, 48);

  OutlineInputBorder inputBorder(Color color, [double width = 1]) =>
      OutlineInputBorder(
        borderRadius: const BorderRadius.all(
          Radius.circular(AppRadius.control),
        ),
        borderSide: BorderSide(color: color, width: width),
      );

  return ThemeData(
    useMaterial3: true,
    brightness: brightness,
    colorScheme: scheme,
    scaffoldBackgroundColor: c.background,
    canvasColor: c.background,
    dividerColor: c.border,
    fontFamily: AppTypography.bodyFamily,
    textTheme: textTheme,
    pageTransitionsTheme: appPageTransitions,
    splashFactory: InkSparkle.splashFactory,
    extensions: [
      AppColorsExtension(
        muted: c.muted,
        primarySoft: c.primarySoft,
        accent: c.accent,
        success: c.success,
        warning: c.warning,
      ),
    ],
    appBarTheme: AppBarTheme(
      backgroundColor: c.background,
      foregroundColor: c.foreground,
      elevation: 0,
      scrolledUnderElevation: 0,
      centerTitle: false,
      titleTextStyle: textTheme.titleLarge,
    ),
    // Công tắc: tắt phải nhìn rõ (viền + thumb `muted`), bật là `primary`.
    switchTheme: SwitchThemeData(
      trackColor: WidgetStateProperty.resolveWith(
        (s) => s.contains(WidgetState.selected) ? c.primary : c.surface,
      ),
      trackOutlineColor: WidgetStateProperty.resolveWith(
        (s) => s.contains(WidgetState.selected) ? c.primary : c.muted,
      ),
      thumbColor: WidgetStateProperty.resolveWith(
        (s) => s.contains(WidgetState.selected) ? c.primaryForeground : c.muted,
      ),
    ),
    filledButtonTheme: FilledButtonThemeData(
      style: FilledButton.styleFrom(
        backgroundColor: c.primary,
        foregroundColor: c.primaryForeground,
        minimumSize: buttonMinSize,
        padding: buttonPadding,
        shape: controlShape,
        textStyle: textTheme.labelLarge,
      ),
    ),
    outlinedButtonTheme: OutlinedButtonThemeData(
      style: OutlinedButton.styleFrom(
        foregroundColor: c.primary,
        minimumSize: buttonMinSize,
        padding: buttonPadding,
        shape: controlShape,
        side: BorderSide(color: c.border),
        textStyle: textTheme.labelLarge,
      ),
    ),
    textButtonTheme: TextButtonThemeData(
      style: TextButton.styleFrom(
        foregroundColor: c.primary,
        shape: controlShape,
        textStyle: textTheme.labelLarge,
      ),
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: c.surface,
      contentPadding: const EdgeInsets.symmetric(
        horizontal: AppSpacing.lg,
        vertical: AppSpacing.md,
      ),
      hintStyle: textTheme.bodyLarge?.copyWith(color: c.muted),
      border: inputBorder(c.border),
      enabledBorder: inputBorder(c.border),
      focusedBorder: inputBorder(c.primary, 2),
      errorBorder: inputBorder(c.danger),
      focusedErrorBorder: inputBorder(c.danger, 2),
    ),
    cardTheme: CardThemeData(
      color: c.surface,
      elevation: 0,
      margin: EdgeInsets.zero,
      shape: RoundedRectangleBorder(
        borderRadius: const BorderRadius.all(Radius.circular(AppRadius.card)),
        side: BorderSide(color: c.border),
      ),
    ),
    navigationBarTheme: NavigationBarThemeData(
      backgroundColor: c.surface,
      indicatorColor: c.primarySoft,
      elevation: 0,
      labelTextStyle: WidgetStatePropertyAll(textTheme.labelSmall),
    ),
    tabBarTheme: TabBarThemeData(
      labelColor: c.foreground,
      unselectedLabelColor: c.muted,
      indicatorColor: c.primary,
      dividerColor: c.border,
      labelStyle: textTheme.labelLarge,
      unselectedLabelStyle: textTheme.labelLarge,
      tabAlignment: TabAlignment.start,
    ),
    bottomSheetTheme: BottomSheetThemeData(
      backgroundColor: c.surface,
      surfaceTintColor: Colors.transparent,
      showDragHandle: true,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(
          top: Radius.circular(AppRadius.card),
        ),
      ),
    ),
    dividerTheme: DividerThemeData(color: c.border, thickness: 1, space: 1),
  );
}
