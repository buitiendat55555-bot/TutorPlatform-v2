import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/motion.dart';
import 'package:tutorplatform/features/gamification/data/dto/gamification_me.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Số có dấu chấm ngăn nghìn kiểu Việt (`1.250`).
String formatXp(int xp) => NumberFormat.decimalPattern('vi').format(xp);

/// Thẻ cấp độ: vạch `primary` 4px, "Cấp N" cỡ lớn, tổng XP và thanh tiến độ
/// có nhãn đọc được bằng trình đọc màn hình.
class LevelCard extends StatelessWidget {
  const new({required this.data, super.key});

  final GamificationMe data;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final next = data.level + 1;
    final value = l10n.gamificationProgressValue(
      formatXp(data.xpIntoLevel),
      formatXp(data.xpForNextLevel),
    );
    final label = l10n.gamificationProgressLabel('$next');

    return Container(
      clipBehavior: Clip.antiAlias,
      decoration: BoxDecoration(
        color: theme.colorScheme.surface,
        borderRadius: BorderRadius.circular(AppRadius.card),
        border: Border.all(color: theme.dividerColor),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          ColoredBox(
            color: theme.colorScheme.primary,
            child: const SizedBox(height: 4),
          ),
          Padding(
            padding: const EdgeInsets.all(AppSpacing.lg),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  l10n.gamificationLevelLabel,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: colors.muted,
                  ),
                ),
                const SizedBox(height: AppSpacing.xs),
                Semantics(
                  header: true,
                  child: Text(
                    l10n.gamificationLevelValue('${data.level}'),
                    style: theme.textTheme.headlineMedium,
                  ),
                ),
                const SizedBox(height: AppSpacing.xs),
                // Đợt 16: tổng XP đếm lên.
                CountUpText(
                  value: data.totalXp,
                  format: (v) =>
                      '${l10n.gamificationTotalXpLabel}: '
                      '${l10n.gamificationTotalXp(formatXp(v))}',
                  style: theme.textTheme.titleSmall,
                ),
                const SizedBox(height: AppSpacing.lg),
                Row(
                  children: [
                    Expanded(
                      child: Text(label, style: theme.textTheme.bodyMedium),
                    ),
                    const SizedBox(width: AppSpacing.sm),
                    Text(
                      value,
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: colors.muted,
                        fontFeatures: const [FontFeature.tabularFigures()],
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: AppSpacing.sm),
                Semantics(
                  label: label,
                  value: value,
                  child: ExcludeSemantics(
                    child: ClipRRect(
                      borderRadius: BorderRadius.circular(4),
                      child: LinearProgressIndicator(
                        value: data.progress,
                        minHeight: 8,
                        color: theme.colorScheme.primary,
                        backgroundColor: theme.dividerColor,
                      ),
                    ),
                  ),
                ),
                const SizedBox(height: AppSpacing.sm),
                Text(
                  l10n.gamificationRemaining(
                    formatXp(data.xpRemaining),
                    '$next',
                  ),
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: colors.muted,
                  ),
                ),
                const SizedBox(height: AppSpacing.xs),
                Text(
                  l10n.gamificationHowTo,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: colors.muted,
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
