import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/gamification/data/badge_seen_store.dart';
import 'package:tutorplatform/features/gamification/data/dto/gamification_me.dart';
import 'package:tutorplatform/features/gamification/data/gamification_api.dart';
import 'package:tutorplatform/features/gamification/presentation/widgets/badge_grid.dart';
import 'package:tutorplatform/features/gamification/presentation/widgets/badge_unlock_dialog.dart';
import 'package:tutorplatform/features/gamification/presentation/widgets/level_card.dart';
import 'package:tutorplatform/features/gamification/presentation/widgets/recent_xp_list.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/thanh-tich`: thẻ cấp độ + tiến độ XP, lưới huy hiệu (gồm chưa đạt) và
/// "Hoạt động gần đây". Một truy vấn duy nhất `GET /api/gamification/me`.
/// Đợt 17: huy hiệu vừa đạt mà chưa thấy ⇒ hộp chúc mừng một lần.
class AchievementsScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<AchievementsScreen> createState() => _AchievementsState();
}

class _AchievementsState extends ConsumerState<AchievementsScreen> {
  bool _checking = false;

  @override
  void initState() {
    super.initState();
    ref.listenManual(gamificationMeProvider, (_, next) {
      final data = next.value;
      if (data != null) unawaited(_celebrate(data));
    }, fireImmediately: true);
  }

  Future<void> _celebrate(GamificationMe data) async {
    if (_checking) return;
    _checking = true;
    try {
      final store = ref.read(badgeSeenStoreProvider);
      final seen = await store.seen();
      final fresh = newlyEarned(
        data.badges,
        seen: seen,
        code: (b) => b.code,
        earned: (b) => b.earned,
      );
      final earned = {
        ...?seen,
        for (final b in data.badges)
          if (b.earned) b.code,
      };
      if (seen == null || fresh.isNotEmpty) await store.save(earned);
      if (fresh.isNotEmpty && mounted) await showBadgeUnlock(context, fresh);
    } finally {
      _checking = false;
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final me = ref.watch(gamificationMeProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.gamificationTitle),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () => context.canPop() ? context.pop() : context.go('/'),
        ),
      ),
      body: SafeArea(
        child: me.when(
          loading: () => Semantics(
            label: l10n.gamificationLoading,
            child: ListView(
              padding: const EdgeInsets.all(AppSpacing.xl),
              physics: const NeverScrollableScrollPhysics(),
              children: const [
                Skeleton(height: 168),
                SizedBox(height: AppSpacing.xl),
                Skeleton(height: 24, width: 140),
                SizedBox(height: AppSpacing.md),
                Skeleton(height: 112),
                SizedBox(height: AppSpacing.md),
                Skeleton(height: 112),
              ],
            ),
          ),
          error: (e, _) => ErrorState(
            error: e,
            onRetry: () => ref.invalidate(gamificationMeProvider),
          ),
          data: (data) => RefreshIndicator(
            onRefresh: () => ref.refresh(gamificationMeProvider.future),
            child: _Body(data: data),
          ),
        ),
      ),
    );
  }
}

class _Body extends StatelessWidget {
  const new({required this.data});

  final GamificationMe data;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return ListView(
      physics: const AlwaysScrollableScrollPhysics(),
      padding: const EdgeInsets.all(AppSpacing.xl),
      children: [
        Text(
          l10n.gamificationDescription,
          style: theme.textTheme.bodyMedium?.copyWith(
            color: context.appColors.muted,
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        LevelCard(data: data),
        const SizedBox(height: AppSpacing.xxl),
        Row(
          crossAxisAlignment: CrossAxisAlignment.baseline,
          textBaseline: TextBaseline.alphabetic,
          children: [
            Expanded(
              child: Semantics(
                header: true,
                child: Text(
                  l10n.gamificationBadgesTitle,
                  style: theme.textTheme.titleLarge,
                ),
              ),
            ),
            if (data.badges.isNotEmpty)
              Text(
                l10n.gamificationBadgesSummary(
                  '${data.earnedCount}',
                  '${data.badges.length}',
                ),
                style: theme.textTheme.bodySmall?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
          ],
        ),
        const SizedBox(height: AppSpacing.md),
        if (data.badges.isEmpty)
          EmptyState(
            icon: AppIcons.medal,
            title: l10n.gamificationBadgesEmptyTitle,
            message: l10n.gamificationBadgesEmptyBody,
          )
        else
          BadgeGrid(badges: data.badges),
        const SizedBox(height: AppSpacing.xxl),
        Semantics(
          header: true,
          child: Text(
            l10n.gamificationRecentTitle,
            style: theme.textTheme.titleLarge,
          ),
        ),
        const SizedBox(height: AppSpacing.sm),
        if (data.recent.isEmpty)
          EmptyState(
            icon: AppIcons.trophy,
            title: l10n.gamificationRecentEmptyTitle,
            message: l10n.gamificationRecentEmptyBody,
          )
        else
          RecentXpList(items: data.recent),
      ],
    );
  }
}
