import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Tiêu đề khối: chữ đậm + (tuỳ chọn) hành động chữ bên phải.
/// Không có nhãn chữ hoa phía trên (docs/design mục 4).
class SectionHeader extends StatelessWidget {
  const new(
    this.title, {
    this.actionLabel,
    this.onAction,
    this.padding = const EdgeInsets.fromLTRB(
      AppSpacing.page,
      AppSpacing.xl,
      AppSpacing.sm,
      AppSpacing.sm,
    ),
    super.key,
  });

  final String title;
  final String? actionLabel;
  final VoidCallback? onAction;
  final EdgeInsetsGeometry padding;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Padding(
      padding: padding,
      child: Row(
        children: [
          Expanded(
            child: Semantics(
              header: true,
              child: Text(title, style: theme.textTheme.titleMedium),
            ),
          ),
          if (actionLabel != null && onAction != null)
            TextButton(onPressed: onAction, child: Text(actionLabel!)),
        ],
      ),
    );
  }
}

/// Thanh tiến trình bo tròn, chạy mượt khi giá trị đổi (250 ms).
class AppProgressBar extends StatelessWidget {
  const new({
    required this.value,
    this.height = 10,
    this.color,
    this.trackColor,
    this.semanticLabel,
    super.key,
  });

  /// 0..1.
  final double value;
  final double height;
  final Color? color;
  final Color? trackColor;
  final String? semanticLabel;

  @override
  Widget build(BuildContext context) {
    final v = value.clamp(0.0, 1.0);
    final reduce = MediaQuery.disableAnimationsOf(context);
    return Semantics(
      label: semanticLabel,
      value: '${(v * 100).round()}%',
      child: ClipRRect(
        borderRadius: BorderRadius.circular(height),
        child: SizedBox(
          height: height,
          child: Stack(
            children: [
              Positioned.fill(
                child: ColoredBox(
                  color: trackColor ?? context.appColors.surfaceAlt,
                ),
              ),
              TweenAnimationBuilder<double>(
                tween: Tween(end: v),
                duration: reduce
                    ? Duration.zero
                    : const Duration(milliseconds: 250),
                curve: AppMotion.emphasized,
                builder: (context, t, _) => FractionallySizedBox(
                  widthFactor: t,
                  child: DecoratedBox(
                    decoration: BoxDecoration(
                      color: color ?? Theme.of(context).colorScheme.primary,
                      borderRadius: BorderRadius.circular(height),
                    ),
                    child: const SizedBox.expand(),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

enum SnackTone { info, success, error }

/// Snackbar nổi theo hệ thống thiết kế: icon theo loại + chữ.
void showAppSnack(
  BuildContext context,
  String message, {
  SnackTone tone = SnackTone.info,
  SnackBarAction? action,
}) {
  final scheme = Theme.of(context).colorScheme;
  final colors = context.appColors;
  final (icon, iconColor) = switch (tone) {
    SnackTone.info => (AppIcons.info, scheme.onInverseSurface),
    SnackTone.success => (AppIcons.checkCircle, colors.success),
    SnackTone.error => (AppIcons.warningCircle, scheme.error),
  };
  ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(
      SnackBar(
        action: action,
        content: Row(
          children: [
            Icon(icon, color: iconColor, size: 20),
            const SizedBox(width: AppSpacing.md),
            Expanded(child: Text(message)),
          ],
        ),
      ),
    );
}

/// Bottom sheet theo hệ thống thiết kế (bo 28, tay nắm, cuộn được, tránh
/// bàn phím).
Future<T?> showAppSheet<T>(
  BuildContext context, {
  required WidgetBuilder builder,
  bool isScrollControlled = true,
}) => showModalBottomSheet<T>(
  context: context,
  isScrollControlled: isScrollControlled,
  useSafeArea: true,
  builder: (context) => Padding(
    padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
    child: builder(context),
  ),
);
