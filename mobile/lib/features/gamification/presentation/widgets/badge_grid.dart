import 'package:flutter/material.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/gamification/data/dto/gamification_me.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Lưới huy hiệu 2 cột (1 cột khi chữ phóng to từ 1.3×). Đạt: viền + biểu
/// tượng `primary` kèm ngày; chưa đạt: mờ, kèm mô tả cách đạt.
class BadgeGrid extends StatelessWidget {
  const new({required this.badges, super.key});

  final List<GamificationBadge> badges;

  @override
  Widget build(BuildContext context) {
    final columns = MediaQuery.textScalerOf(context).scale(10) >= 13 ? 1 : 2;
    final rows = <Widget>[];
    for (var i = 0; i < badges.length; i += columns) {
      final cells = <Widget>[];
      for (var c = 0; c < columns; c++) {
        if (c > 0) cells.add(const SizedBox(width: AppSpacing.md));
        final index = i + c;
        cells.add(
          Expanded(
            child: index < badges.length
                ? BadgeCard(badge: badges[index])
                : const SizedBox.shrink(),
          ),
        );
      }
      if (rows.isNotEmpty) rows.add(const SizedBox(height: AppSpacing.md));
      rows.add(
        IntrinsicHeight(
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: cells,
          ),
        ),
      );
    }
    return Column(children: rows);
  }
}

class BadgeCard extends StatelessWidget {
  const new({required this.badge, super.key});

  final GamificationBadge badge;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final earned = badge.earned;
    final status = earned
        ? (badge.awardedAt == null
              ? null
              : l10n.gamificationEarnedOn(formatDate(badge.awardedAt!)))
        : l10n.gamificationNotEarned;

    return Semantics(
      container: true,
      label: [badge.name, ?status, badge.description].join('. '),
      child: ExcludeSemantics(
        child: Opacity(
          opacity: earned ? 1 : 0.6,
          child: Container(
            padding: const EdgeInsets.all(AppSpacing.md),
            decoration: BoxDecoration(
              color: theme.colorScheme.surface,
              borderRadius: BorderRadius.circular(AppRadius.card),
              border: Border.all(
                color: earned ? theme.colorScheme.primary : theme.dividerColor,
              ),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Container(
                  width: 40,
                  height: 40,
                  alignment: Alignment.center,
                  decoration: BoxDecoration(
                    color: earned ? colors.primarySoft : theme.dividerColor,
                    shape: BoxShape.circle,
                  ),
                  child: Icon(
                    AppIcons.medal,
                    size: 24,
                    color: earned ? theme.colorScheme.primary : colors.muted,
                  ),
                ),
                const SizedBox(height: AppSpacing.sm),
                Text(badge.name, style: theme.textTheme.titleSmall),
                if (status != null) ...[
                  const SizedBox(height: AppSpacing.xs),
                  Text(
                    status,
                    style: theme.textTheme.bodySmall?.copyWith(
                      color: earned ? theme.colorScheme.primary : colors.muted,
                      fontWeight: FontWeight.w600,
                    ),
                  ),
                ],
                const SizedBox(height: AppSpacing.xs),
                Text(
                  badge.description,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: colors.muted,
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
