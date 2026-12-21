import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_colors.dart';
import 'package:tutorplatform/core/theme/app_transitions.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';
import 'package:tutorplatform/core/theme/edged_border.dart';

/// Bo góc theo cấp bậc (docs/design/DINH-HUONG-GIAO-DIEN.md mục 5): phần tử
/// nhỏ bo ít, khối chứa lớn bo nhiều; chip/huy hiệu tròn hẳn.
abstract final class AppRadius {
  /// Nút, ô nhập.
  static const double control = 14;

  /// Thẻ thường.
  static const double card = 18;

  /// Ảnh đại diện gia sư (vuông bo).
  static const double avatar = 20;

  /// Thẻ nổi bật (hero).
  static const double hero = 24;

  /// Bottom sheet, hộp thoại.
  static const double sheet = 28;

  /// Chip, huy hiệu, thanh tiến trình.
  static const double pill = 999;

  /// Độ dày "mép" dưới của thẻ quan trọng và nút chính.
  static const double edge = 3;
}

/// Lưới 4px.
abstract final class AppSpacing {
  static const double xs = 4;
  static const double sm = 8;
  static const double md = 12;
  static const double lg = 16;

  /// Lề trái/phải của màn hình.
  static const double page = 20;
  static const double xl = 24;
  static const double xxl = 32;
  static const double xxxl = 48;
  static const double huge = 64;
  static const double massive = 96;
}

/// Thời lượng và đường cong chuyển động (mục 7).
abstract final class AppMotion {
  static const Duration tap = Duration(milliseconds: 100);
  static const Duration short = Duration(milliseconds: 200);
  static const Duration medium = Duration(milliseconds: 250);
  static const Duration page = Duration(milliseconds: 300);
  static const Duration celebrate = Duration(milliseconds: 650);

  /// Material 3 "emphasized".
  static const Curve emphasized = Cubic(0.2, 0, 0, 1);
}

/// Màu riêng không có chỗ trong `ColorScheme` của Material.
@immutable
class AppColorsExtension extends ThemeExtension<AppColorsExtension> {
  const new({
    required this.muted,
    required this.primarySoft,
    required this.primaryStrong,
    required this.accent,
    required this.accentForeground,
    required this.surfaceAlt,
    required this.ink,
    required this.gridLine,
    required this.marginLine,
    required this.hero,
    required this.heroForeground,
    required this.heroEdge,
    required this.success,
    required this.warning,
  });

  factory from(AppColors c) => AppColorsExtension(
    muted: c.muted,
    primarySoft: c.primarySoft,
    primaryStrong: c.primaryStrong,
    accent: c.accent,
    accentForeground: c.accentForeground,
    surfaceAlt: c.surfaceAlt,
    ink: c.ink,
    gridLine: c.gridLine,
    marginLine: c.marginLine,
    hero: c.hero,
    heroForeground: c.heroForeground,
    heroEdge: c.heroEdge,
    success: c.success,
    warning: c.warning,
  );

  final Color muted;
  final Color primarySoft;
  final Color primaryStrong;
  final Color accent;
  final Color accentForeground;
  final Color surfaceAlt;
  final Color ink;
  final Color gridLine;
  final Color marginLine;
  final Color hero;
  final Color heroForeground;
  final Color heroEdge;
  final Color success;
  final Color warning;

  @override
  AppColorsExtension copyWith({
    Color? muted,
    Color? primarySoft,
    Color? primaryStrong,
    Color? accent,
    Color? accentForeground,
    Color? surfaceAlt,
    Color? ink,
    Color? gridLine,
    Color? marginLine,
    Color? hero,
    Color? heroForeground,
    Color? heroEdge,
    Color? success,
    Color? warning,
  }) => AppColorsExtension(
    muted: muted ?? this.muted,
    primarySoft: primarySoft ?? this.primarySoft,
    primaryStrong: primaryStrong ?? this.primaryStrong,
    accent: accent ?? this.accent,
    accentForeground: accentForeground ?? this.accentForeground,
    surfaceAlt: surfaceAlt ?? this.surfaceAlt,
    ink: ink ?? this.ink,
    gridLine: gridLine ?? this.gridLine,
    marginLine: marginLine ?? this.marginLine,
    hero: hero ?? this.hero,
    heroForeground: heroForeground ?? this.heroForeground,
    heroEdge: heroEdge ?? this.heroEdge,
    success: success ?? this.success,
    warning: warning ?? this.warning,
  );

  @override
  AppColorsExtension lerp(AppColorsExtension? other, double t) {
    if (other == null) return this;
    Color l(Color a, Color b) => Color.lerp(a, b, t)!;
    return AppColorsExtension(
      muted: l(muted, other.muted),
      primarySoft: l(primarySoft, other.primarySoft),
      primaryStrong: l(primaryStrong, other.primaryStrong),
      accent: l(accent, other.accent),
      accentForeground: l(accentForeground, other.accentForeground),
      surfaceAlt: l(surfaceAlt, other.surfaceAlt),
      ink: l(ink, other.ink),
      gridLine: l(gridLine, other.gridLine),
      marginLine: l(marginLine, other.marginLine),
      hero: l(hero, other.hero),
      heroForeground: l(heroForeground, other.heroForeground),
      heroEdge: l(heroEdge, other.heroEdge),
      success: l(success, other.success),
      warning: l(warning, other.warning),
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
    // Mực tím `ink` cố ý KHÔNG đặt vào ColorScheme (chỉ dùng có chủ đích
    // qua `context.appColors.ink`).
    tertiary: c.success,
    onTertiary: c.primaryForeground,
    error: c.danger,
    onError: brightness == Brightness.light
        ? const Color(0xFFFFFFFF)
        : c.background,
    surface: c.surface,
    onSurface: c.foreground,
    onSurfaceVariant: c.muted,
    surfaceDim: c.background,
    surfaceBright: c.surface,
    surfaceContainerLowest: c.surface,
    surfaceContainerLow: c.surface,
    surfaceContainer: c.background,
    surfaceContainerHigh: c.surfaceAlt,
    surfaceContainerHighest: c.surfaceAlt,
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

  final controlRadius = BorderRadius.circular(AppRadius.control);
  final controlShape = RoundedRectangleBorder(borderRadius: controlRadius);
  const buttonPadding = EdgeInsets.symmetric(
    horizontal: AppSpacing.xl,
    vertical: AppSpacing.md,
  );
  const buttonMinSize = Size(64, 52);

  OutlineInputBorder inputBorder(Color color, [double width = 1]) =>
      OutlineInputBorder(
        borderRadius: controlRadius,
        borderSide: BorderSide(color: color, width: width),
      );

  // Nút chính "lún": mép dưới dày 3px màu `primaryStrong`, nhấn thì mỏng còn
  // 1px (Material tự nội suy hình dạng trong `animationDuration`).
  OutlinedBorder pressableShape(Set<WidgetState> s, Color edge) => EdgedBorder(
    radius: AppRadius.control,
    edge: s.contains(WidgetState.disabled)
        ? 0
        : s.contains(WidgetState.pressed)
        ? 1
        : AppRadius.edge,
    edgeColor: edge,
  );

  return ThemeData(
    useMaterial3: true,
    brightness: brightness,
    colorScheme: scheme,
    scaffoldBackgroundColor: c.background,
    canvasColor: c.background,
    dividerColor: c.border,
    fontFamily: AppTypography.bodyFamily,
    fontFamilyFallback: AppTypography.fallback,
    textTheme: textTheme,
    pageTransitionsTheme: appPageTransitions,
    splashFactory: InkSparkle.splashFactory,
    visualDensity: VisualDensity.standard,
    materialTapTargetSize: MaterialTapTargetSize.padded,
    extensions: [AppColorsExtension.from(c)],
    iconTheme: IconThemeData(color: c.foreground, size: 22),
    appBarTheme: AppBarTheme(
      backgroundColor: c.background,
      foregroundColor: c.foreground,
      elevation: 0,
      scrolledUnderElevation: 0,
      centerTitle: false,
      titleSpacing: AppSpacing.page,
      titleTextStyle: textTheme.titleLarge,
    ),
    // Công tắc: tắt phải nhìn rõ (viền + thumb `muted`), bật là `primary`.
    switchTheme: SwitchThemeData(
      trackColor: WidgetStateProperty.resolveWith(
        (s) => s.contains(WidgetState.selected) ? c.primary : c.surfaceAlt,
      ),
      trackOutlineColor: WidgetStateProperty.resolveWith(
        (s) => s.contains(WidgetState.selected) ? c.primary : c.muted,
      ),
      thumbColor: WidgetStateProperty.resolveWith(
        (s) => s.contains(WidgetState.selected) ? c.primaryForeground : c.muted,
      ),
    ),
    checkboxTheme: CheckboxThemeData(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(6)),
      side: BorderSide(color: c.muted, width: 1.6),
    ),
    filledButtonTheme: FilledButtonThemeData(
      style: ButtonStyle(
        backgroundColor: WidgetStateProperty.resolveWith(
          (s) => s.contains(WidgetState.disabled) ? c.surfaceAlt : c.primary,
        ),
        foregroundColor: WidgetStateProperty.resolveWith(
          (s) =>
              s.contains(WidgetState.disabled) ? c.muted : c.primaryForeground,
        ),
        overlayColor: WidgetStatePropertyAll(
          c.primaryForeground.withValues(alpha: 0.08),
        ),
        minimumSize: const WidgetStatePropertyAll(buttonMinSize),
        padding: const WidgetStatePropertyAll(buttonPadding),
        elevation: const WidgetStatePropertyAll(0),
        shape: WidgetStateProperty.resolveWith(
          (s) => pressableShape(s, c.primaryStrong),
        ),
        textStyle: WidgetStatePropertyAll(textTheme.labelLarge),
        animationDuration: AppMotion.tap,
      ),
    ),
    // ElevatedButton dùng như nút "phụ" có độ dày: nền surface, mép `border`.
    elevatedButtonTheme: ElevatedButtonThemeData(
      style: ButtonStyle(
        backgroundColor: WidgetStatePropertyAll(c.surface),
        foregroundColor: WidgetStatePropertyAll(c.foreground),
        elevation: const WidgetStatePropertyAll(0),
        minimumSize: const WidgetStatePropertyAll(buttonMinSize),
        padding: const WidgetStatePropertyAll(buttonPadding),
        side: WidgetStatePropertyAll(BorderSide(color: c.border)),
        shape: WidgetStateProperty.resolveWith(
          (s) => pressableShape(s, c.border),
        ),
        textStyle: WidgetStatePropertyAll(textTheme.labelLarge),
        animationDuration: AppMotion.tap,
      ),
    ),
    outlinedButtonTheme: OutlinedButtonThemeData(
      style: OutlinedButton.styleFrom(
        foregroundColor: c.primary,
        backgroundColor: c.surface,
        minimumSize: buttonMinSize,
        padding: buttonPadding,
        shape: controlShape,
        side: BorderSide(color: c.border, width: 1.2),
        textStyle: textTheme.labelLarge,
      ),
    ),
    textButtonTheme: TextButtonThemeData(
      style: TextButton.styleFrom(
        foregroundColor: c.primary,
        minimumSize: const Size(48, 48),
        shape: controlShape,
        textStyle: textTheme.labelLarge,
      ),
    ),
    iconButtonTheme: IconButtonThemeData(
      style: IconButton.styleFrom(
        foregroundColor: c.foreground,
        minimumSize: const Size(48, 48),
      ),
    ),
    floatingActionButtonTheme: FloatingActionButtonThemeData(
      backgroundColor: c.primary,
      foregroundColor: c.primaryForeground,
      elevation: 0,
      focusElevation: 0,
      hoverElevation: 0,
      highlightElevation: 0,
      shape: EdgedBorder(radius: AppRadius.card, edgeColor: c.primaryStrong),
      extendedTextStyle: textTheme.labelLarge,
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: c.surface,
      contentPadding: const EdgeInsets.symmetric(
        horizontal: AppSpacing.lg,
        vertical: AppSpacing.md + 2,
      ),
      hintStyle: textTheme.bodyLarge?.copyWith(color: c.muted),
      labelStyle: textTheme.bodyLarge?.copyWith(color: c.muted),
      floatingLabelStyle: textTheme.bodyMedium?.copyWith(
        color: c.primary,
        fontWeight: FontWeight.w600,
      ),
      prefixIconColor: c.muted,
      suffixIconColor: c.muted,
      border: inputBorder(c.border, 1.2),
      enabledBorder: inputBorder(c.border, 1.2),
      focusedBorder: inputBorder(c.primary, 2),
      errorBorder: inputBorder(c.danger, 1.2),
      focusedErrorBorder: inputBorder(c.danger, 2),
    ),
    cardTheme: CardThemeData(
      color: c.surface,
      elevation: 0,
      margin: EdgeInsets.zero,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(AppRadius.card),
        side: BorderSide(color: c.border),
      ),
    ),
    chipTheme: ChipThemeData(
      backgroundColor: c.surface,
      selectedColor: c.primarySoft,
      disabledColor: c.surfaceAlt,
      side: WidgetStateBorderSide.resolveWith(
        (s) => BorderSide(
          color: s.contains(WidgetState.selected) ? c.primary : c.border,
          width: 1.2,
        ),
      ),
      shape: const StadiumBorder(),
      labelStyle: textTheme.labelMedium?.copyWith(color: c.foreground),
      secondaryLabelStyle: textTheme.labelMedium?.copyWith(color: c.primary),
      checkmarkColor: c.primary,
      iconTheme: IconThemeData(color: c.primary, size: 18),
      padding: const EdgeInsets.symmetric(
        horizontal: AppSpacing.sm,
        vertical: AppSpacing.xs + 2,
      ),
    ),
    segmentedButtonTheme: SegmentedButtonThemeData(
      style: ButtonStyle(
        backgroundColor: WidgetStateProperty.resolveWith(
          (s) => s.contains(WidgetState.selected) ? c.primarySoft : c.surface,
        ),
        foregroundColor: WidgetStateProperty.resolveWith(
          (s) => s.contains(WidgetState.selected) ? c.primary : c.foreground,
        ),
        side: WidgetStatePropertyAll(BorderSide(color: c.border, width: 1.2)),
        textStyle: WidgetStatePropertyAll(textTheme.labelMedium),
      ),
    ),
    navigationBarTheme: NavigationBarThemeData(
      backgroundColor: c.surface,
      indicatorColor: c.primarySoft,
      indicatorShape: const StadiumBorder(),
      elevation: 0,
      height: 72,
      labelTextStyle: WidgetStateProperty.resolveWith(
        (s) => textTheme.labelSmall?.copyWith(
          color: s.contains(WidgetState.selected) ? c.foreground : c.muted,
          fontWeight: s.contains(WidgetState.selected)
              ? FontWeight.w700
              : FontWeight.w500,
        ),
      ),
      iconTheme: WidgetStateProperty.resolveWith(
        (s) => IconThemeData(
          size: 24,
          color: s.contains(WidgetState.selected) ? c.primary : c.muted,
        ),
      ),
    ),
    tabBarTheme: TabBarThemeData(
      labelColor: c.foreground,
      unselectedLabelColor: c.muted,
      indicatorColor: c.primary,
      indicatorSize: TabBarIndicatorSize.label,
      indicator: UnderlineTabIndicator(
        borderSide: BorderSide(color: c.primary, width: 3),
        borderRadius: const BorderRadius.vertical(top: Radius.circular(3)),
      ),
      dividerColor: c.border,
      labelStyle: textTheme.labelLarge,
      unselectedLabelStyle: textTheme.labelLarge?.copyWith(
        fontWeight: FontWeight.w500,
      ),
      tabAlignment: TabAlignment.start,
    ),
    progressIndicatorTheme: ProgressIndicatorThemeData(
      color: c.primary,
      linearTrackColor: c.surfaceAlt,
      circularTrackColor: Colors.transparent,
      linearMinHeight: 6,
      borderRadius: BorderRadius.circular(AppRadius.pill),
    ),
    sliderTheme: SliderThemeData(
      activeTrackColor: c.primary,
      inactiveTrackColor: c.surfaceAlt,
      thumbColor: c.primary,
    ),
    listTileTheme: ListTileThemeData(
      iconColor: c.muted,
      textColor: c.foreground,
      titleTextStyle: textTheme.titleSmall,
      subtitleTextStyle: textTheme.bodyMedium?.copyWith(color: c.muted),
      contentPadding: const EdgeInsets.symmetric(horizontal: AppSpacing.page),
      minVerticalPadding: AppSpacing.md,
    ),
    bottomSheetTheme: BottomSheetThemeData(
      backgroundColor: c.surface,
      surfaceTintColor: Colors.transparent,
      showDragHandle: true,
      dragHandleColor: c.border,
      dragHandleSize: const Size(40, 5),
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(
          top: Radius.circular(AppRadius.sheet),
        ),
      ),
    ),
    dialogTheme: DialogThemeData(
      backgroundColor: c.surface,
      surfaceTintColor: Colors.transparent,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(AppRadius.hero),
      ),
      titleTextStyle: textTheme.titleLarge,
      contentTextStyle: textTheme.bodyLarge,
    ),
    snackBarTheme: SnackBarThemeData(
      behavior: SnackBarBehavior.floating,
      backgroundColor: c.foreground,
      contentTextStyle: textTheme.bodyMedium?.copyWith(color: c.background),
      actionTextColor: brightness == Brightness.light
          ? AppColors.dark.primary
          : AppColors.light.primary,
      elevation: 0,
      insetPadding: const EdgeInsets.fromLTRB(
        AppSpacing.page,
        0,
        AppSpacing.page,
        AppSpacing.lg,
      ),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(AppRadius.control),
      ),
    ),
    tooltipTheme: TooltipThemeData(
      decoration: BoxDecoration(
        color: c.foreground,
        borderRadius: BorderRadius.circular(AppRadius.control / 2),
      ),
      textStyle: textTheme.bodySmall?.copyWith(color: c.background),
    ),
    badgeTheme: BadgeThemeData(
      backgroundColor: c.danger,
      textColor: brightness == Brightness.light
          ? const Color(0xFFFFFFFF)
          : c.background,
    ),
    dividerTheme: DividerThemeData(color: c.border, thickness: 1, space: 1),
  );
}
