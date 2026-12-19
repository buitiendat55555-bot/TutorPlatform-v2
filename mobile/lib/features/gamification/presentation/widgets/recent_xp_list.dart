import 'package:flutter/material.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/gamification/data/dto/gamification_me.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Nhãn tiếng Việt cho loại cộng điểm; loại lạ (backend thêm mới) ⇒ nhãn chung.
String xpKindLabel(AppStrings l10n, String kind) => switch (kind) {
  'SessionCompleted' => l10n.gamificationKindSessionCompleted,
  'ReviewGiven' => l10n.gamificationKindReviewGiven,
  'AssignmentSubmitted' => l10n.gamificationKindAssignmentSubmitted,
  'AssignmentGraded' => l10n.gamificationKindAssignmentGraded,
  'QuizBattlePlayed' => l10n.gamificationKindQuizBattlePlayed,
  'QuizBattleWon' => l10n.gamificationKindQuizBattleWon,
  'FocusCompleted' => l10n.gamificationKindFocusCompleted,
  _ => l10n.gamificationKindFallback,
};

class RecentXpList extends StatelessWidget {
  const new({required this.items, super.key});

  final List<XpEntry> items;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    return Column(
      children: [
        for (final e in items)
          DecoratedBox(
            decoration: BoxDecoration(
              border: Border(bottom: BorderSide(color: theme.dividerColor)),
            ),
            child: Semantics(
              container: true,
              label:
                  '${xpKindLabel(l10n, e.kind)}, '
                  '${l10n.gamificationRecentPoints('${e.points}')}, '
                  '${formatDateTime(e.createdAt)}',
              child: ExcludeSemantics(
                child: ConstrainedBox(
                  constraints: const BoxConstraints(minHeight: 56),
                  child: Padding(
                    padding: const EdgeInsets.symmetric(
                      vertical: AppSpacing.md,
                    ),
                    child: Row(
                      children: [
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                xpKindLabel(l10n, e.kind),
                                style: theme.textTheme.bodyLarge,
                              ),
                              Text(
                                formatDateTime(e.createdAt),
                                style: theme.textTheme.bodySmall?.copyWith(
                                  color: colors.muted,
                                ),
                              ),
                            ],
                          ),
                        ),
                        const SizedBox(width: AppSpacing.md),
                        Text(
                          l10n.gamificationRecentPoints('${e.points}'),
                          style: theme.textTheme.titleSmall?.copyWith(
                            color: colors.success,
                            fontFeatures: const [FontFeature.tabularFigures()],
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ),
            ),
          ),
      ],
    );
  }
}
