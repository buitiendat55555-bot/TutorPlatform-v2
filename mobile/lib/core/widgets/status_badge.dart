import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

enum BadgeTone { neutral, success, warning, danger, info }

/// Nhãn trạng thái: chấm màu + chữ (không chỉ dựa vào màu).
class StatusBadge extends StatelessWidget {
  const new({required this.label, this.tone = BadgeTone.neutral, super.key});

  final String label;
  final BadgeTone tone;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = context.appColors;
    final dot = switch (tone) {
      BadgeTone.neutral => colors.muted,
      BadgeTone.success => colors.success,
      BadgeTone.warning => colors.warning,
      BadgeTone.danger => scheme.error,
      BadgeTone.info => scheme.primary,
    };
    // Đợt 11: viên bo tròn nền nhạt theo tông (vẫn có chấm + chữ, không chỉ
    // dựa vào màu).
    return DecoratedBox(
      decoration: BoxDecoration(
        color: tone == BadgeTone.neutral
            ? colors.surfaceAlt
            : dot.withValues(alpha: 0.12),
        borderRadius: BorderRadius.circular(AppRadius.pill),
      ),
      child: Padding(
        padding: const EdgeInsets.symmetric(
          horizontal: AppSpacing.sm + 2,
          vertical: AppSpacing.xs,
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Container(
              width: 8,
              height: 8,
              decoration: BoxDecoration(color: dot, shape: BoxShape.circle),
            ),
            const SizedBox(width: AppSpacing.xs + 2),
            Flexible(
              child: Text(
                label,
                style: Theme.of(context).textTheme.labelMedium,
              ),
            ),
          ],
        ),
      ),
    );
  }
}
