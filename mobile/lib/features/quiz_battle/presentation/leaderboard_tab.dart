import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/paged_list_view.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/quiz_battle/data/dto/quiz_battle_dtos.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/lobby_controllers.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/filter_chips.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Tab "Xếp hạng": chọn Tuần này / Tất cả; hàng của tôi nổi bật.
class BattleLeaderboardTab extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<BattleLeaderboardTab> createState() => _LeaderboardState();
}

class _LeaderboardState extends ConsumerState<BattleLeaderboardTab> {
  String _period = 'week';

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final state = ref.watch(leaderboardProvider(_period));
    final notifier = ref.read(leaderboardProvider(_period).notifier);

    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(
            AppSpacing.xl,
            AppSpacing.md,
            AppSpacing.xl,
            0,
          ),
          child: Row(
            children: [
              SelectChip(
                label: l10n.battlePeriodWeek,
                selected: _period == 'week',
                onTap: () => setState(() => _period = 'week'),
              ),
              const SizedBox(width: AppSpacing.sm),
              SelectChip(
                label: l10n.battlePeriodAll,
                selected: _period == 'all',
                onTap: () => setState(() => _period = 'all'),
              ),
            ],
          ),
        ),
        Expanded(
          child: state.when(
            loading: () => Semantics(
              label: l10n.commonLoading,
              child: ListView(
                padding: const EdgeInsets.all(AppSpacing.xl),
                physics: const NeverScrollableScrollPhysics(),
                children: const [
                  Skeleton(height: 64),
                  SizedBox(height: AppSpacing.sm),
                  Skeleton(height: 64),
                  SizedBox(height: AppSpacing.sm),
                  Skeleton(height: 64),
                ],
              ),
            ),
            error: (e, _) => ErrorState(
              error: e,
              onRetry: () => ref.invalidate(leaderboardProvider(_period)),
            ),
            data: (data) {
              if (data.items.isEmpty) {
                return RefreshIndicator(
                  onRefresh: notifier.refresh,
                  child: LayoutBuilder(
                    builder: (context, c) => SingleChildScrollView(
                      physics: const AlwaysScrollableScrollPhysics(),
                      child: SizedBox(
                        height: c.maxHeight,
                        child: EmptyState(
                          icon: AppIcons.crown,
                          title: l10n.battleLeaderboardEmptyTitle,
                          message: l10n.battleLeaderboardEmptyBody,
                        ),
                      ),
                    ),
                  ),
                );
              }
              return PagedListView<LeaderboardEntry>(
                items: data.items,
                hasMore: data.hasMore,
                onLoadMore: () => unawaited(notifier.loadMore()),
                onRefresh: notifier.refresh,
                separator: const SizedBox(height: AppSpacing.sm),
                itemBuilder: (context, e) => _Row(entry: e),
              );
            },
          ),
        ),
      ],
    );
  }
}

class _Row extends StatelessWidget {
  const new({required this.entry});

  final LeaderboardEntry entry;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final me = entry.isMe;
    const tabular = [FontFeature.tabularFigures()];
    final name = me
        ? '${entry.displayName} (${l10n.battleYou})'
        : entry.displayName;
    final record = l10n.battleLeaderboardRecord(
      '${entry.wins}',
      '${entry.matches}',
    );
    final score = l10n.battleLeaderboardScore('${entry.totalScore}');
    return Semantics(
      container: true,
      label: l10n.battleLeaderboardRowLabel(
        '${entry.rank}',
        name,
        record,
        score,
      ),
      child: ExcludeSemantics(
        child: Container(
          constraints: const BoxConstraints(minHeight: 64),
          padding: const EdgeInsets.symmetric(
            horizontal: AppSpacing.lg,
            vertical: AppSpacing.sm,
          ),
          decoration: BoxDecoration(
            color: me ? colors.primarySoft : theme.colorScheme.surface,
            borderRadius: BorderRadius.circular(AppRadius.card),
            border: Border.all(
              color: me ? theme.colorScheme.primary : theme.dividerColor,
              width: me ? 1.5 : 1,
            ),
          ),
          child: Row(
            children: [
              SizedBox(
                width: 36,
                child: entry.rank <= 3
                    ? Icon(
                        AppIcons.crown,
                        size: 22,
                        color: entry.rank == 1
                            ? colors.accent
                            : theme.colorScheme.primary,
                      )
                    : Text(
                        '${entry.rank}',
                        style: theme.textTheme.titleSmall?.copyWith(
                          color: colors.muted,
                          fontFeatures: tabular,
                        ),
                      ),
              ),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      name,
                      style: theme.textTheme.titleSmall,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                    Text(
                      record,
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: colors.muted,
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(width: AppSpacing.sm),
              Text(
                score,
                style: theme.textTheme.titleSmall?.copyWith(
                  fontFeatures: tabular,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
