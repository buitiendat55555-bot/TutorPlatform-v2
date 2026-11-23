import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/paged_list_view.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/features/quiz_battle/data/dto/quiz_battle_dtos.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/lobby_controllers.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Tab "Lịch sử": trận của tôi, mới nhất trước; trận đang mở bấm để vào lại.
class BattleHistoryTab extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final state = ref.watch(myMatchesProvider);
    final subjects = ref.watch(quizBattleSubjectsProvider).value ?? const [];
    final names = {for (final s in subjects) s.key: s.name};

    return state.when(
      loading: () => Semantics(
        label: l10n.commonLoading,
        child: ListView(
          padding: const EdgeInsets.all(AppSpacing.xl),
          physics: const NeverScrollableScrollPhysics(),
          children: const [
            Skeleton(height: 80),
            SizedBox(height: AppSpacing.md),
            Skeleton(height: 80),
            SizedBox(height: AppSpacing.md),
            Skeleton(height: 80),
          ],
        ),
      ),
      error: (e, _) => ErrorState(
        error: e,
        onRetry: () => ref.invalidate(myMatchesProvider),
      ),
      data: (data) {
        final notifier = ref.read(myMatchesProvider.notifier);
        if (data.items.isEmpty) {
          return RefreshIndicator(
            onRefresh: notifier.refresh,
            child: LayoutBuilder(
              builder: (context, c) => SingleChildScrollView(
                physics: const AlwaysScrollableScrollPhysics(),
                child: SizedBox(
                  height: c.maxHeight,
                  child: EmptyState(
                    icon: AppIcons.trophy,
                    title: l10n.battleHistoryEmptyTitle,
                    message: l10n.battleHistoryEmptyBody,
                  ),
                ),
              ),
            ),
          );
        }
        return PagedListView<MyMatch>(
          items: data.items,
          hasMore: data.hasMore,
          onLoadMore: () => unawaited(notifier.loadMore()),
          onRefresh: notifier.refresh,
          itemBuilder: (context, m) => _MatchTile(match: m, names: names),
        );
      },
    );
  }
}

class _MatchTile extends StatelessWidget {
  const new({required this.match, required this.names});

  final MyMatch match;
  final Map<String, String> names;

  (String, BadgeTone) _badge(AppStrings l10n) {
    if (match.status == 'Waiting') {
      return (l10n.battleStatusWaiting, BadgeTone.info);
    }
    if (match.status == 'InProgress') {
      return (l10n.battleStatusInProgress, BadgeTone.info);
    }
    return switch (match.outcome) {
      'Win' => (l10n.battleOutcomeWin, BadgeTone.success),
      'Loss' => (l10n.battleOutcomeLoss, BadgeTone.danger),
      'Draw' => (l10n.battleOutcomeDraw, BadgeTone.neutral),
      _ => (
        match.endReason == 'Expired'
            ? l10n.battleStatusExpired
            : l10n.battleStatusAbandoned,
        BadgeTone.warning,
      ),
    };
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final (label, tone) = _badge(l10n);
    final subject = match.subjectKey == null
        ? l10n.battleAnySubject
        : (names[match.subjectKey] ?? match.subjectKey!);
    final opponent = match.opponent?.displayName;
    final vs = opponent == null
        ? l10n.battleHistoryNoOpponent
        : l10n.battleHistoryVs(opponent);
    final done = match.opponentScore != null && !match.isOpen;
    final score = done
        ? l10n.battleHistoryScore('${match.myScore}', '${match.opponentScore}')
        : null;
    final when = formatDateTime(match.finishedAt ?? match.createdAt);

    final tile = Material(
      color: theme.colorScheme.surface,
      borderRadius: BorderRadius.circular(AppRadius.card),
      child: InkWell(
        borderRadius: BorderRadius.circular(AppRadius.card),
        onTap: match.isOpen
            ? () => context.push(AppRoutes.quizBattleMatch(match.matchId))
            : null,
        child: Container(
          constraints: const BoxConstraints(minHeight: 72),
          padding: const EdgeInsets.all(AppSpacing.lg),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(AppRadius.card),
            border: Border.all(color: theme.dividerColor),
          ),
          child: Row(
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(subject, style: theme.textTheme.titleSmall),
                    const SizedBox(height: AppSpacing.xs),
                    Text(
                      vs,
                      style: theme.textTheme.bodyMedium,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                    Text(
                      when,
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: colors.muted,
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(width: AppSpacing.md),
              Column(
                crossAxisAlignment: CrossAxisAlignment.end,
                children: [
                  StatusBadge(label: label, tone: tone),
                  if (score != null) ...[
                    const SizedBox(height: AppSpacing.xs),
                    Text(
                      score,
                      style: theme.textTheme.titleSmall?.copyWith(
                        fontFeatures: const [FontFeature.tabularFigures()],
                      ),
                    ),
                  ],
                  if (match.isOpen) ...[
                    const SizedBox(height: AppSpacing.xs),
                    Text(
                      l10n.battleHistoryRejoin,
                      style: theme.textTheme.labelMedium?.copyWith(
                        color: theme.colorScheme.primary,
                      ),
                    ),
                  ],
                ],
              ),
            ],
          ),
        ),
      ),
    );
    return Semantics(
      container: true,
      button: match.isOpen,
      label: [
        subject,
        vs,
        label,
        ?score,
        when,
        if (match.isOpen) l10n.battleHistoryRejoin,
      ].join(', '),
      child: ExcludeSemantics(child: tile),
    );
  }
}
