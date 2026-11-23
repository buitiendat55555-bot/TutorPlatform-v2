import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/gamification/data/gamification_api.dart';
import 'package:tutorplatform/features/gamification/presentation/widgets/level_card.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hàng "Thành tích" ở tab Tài khoản: chip "Cấp N · X XP" (chỉ hiện khi đã
/// tải được) và đi tới màn thành tích. Đang tải/lỗi: vẫn bấm được, không chip.
class LevelChip extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final me = ref.watch(gamificationMeProvider).value;
    final chipText = me == null
        ? null
        : l10n.gamificationChipText('${me.level}', formatXp(me.totalXp));

    return Semantics(
      button: true,
      label: me == null
          ? l10n.gamificationTitle
          : l10n.gamificationChipLabel('${me.level}', formatXp(me.totalXp)),
      child: ExcludeSemantics(
        child: Material(
          color: theme.colorScheme.surface,
          borderRadius: BorderRadius.circular(AppRadius.card),
          child: InkWell(
            borderRadius: BorderRadius.circular(AppRadius.card),
            onTap: () => context.push(AppRoutes.achievements),
            child: Container(
              constraints: const BoxConstraints(minHeight: 56),
              padding: const EdgeInsets.symmetric(
                horizontal: AppSpacing.lg,
                vertical: AppSpacing.sm,
              ),
              decoration: BoxDecoration(
                borderRadius: BorderRadius.circular(AppRadius.card),
                border: Border.all(color: theme.dividerColor),
              ),
              child: Row(
                children: [
                  Icon(
                    AppIcons.trophy,
                    size: 20,
                    color: theme.colorScheme.primary,
                  ),
                  const SizedBox(width: AppSpacing.md),
                  Expanded(
                    child: Text(
                      l10n.gamificationTitle,
                      style: theme.textTheme.titleSmall,
                    ),
                  ),
                  if (chipText != null)
                    Container(
                      padding: const EdgeInsets.symmetric(
                        horizontal: AppSpacing.md,
                        vertical: AppSpacing.xs,
                      ),
                      decoration: BoxDecoration(
                        color: colors.primarySoft,
                        borderRadius: BorderRadius.circular(999),
                      ),
                      child: Text(
                        chipText,
                        style: theme.textTheme.labelMedium?.copyWith(
                          color: theme.colorScheme.primary,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ),
                  const SizedBox(width: AppSpacing.sm),
                  Icon(Icons.chevron_right, size: 20, color: colors.muted),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}
