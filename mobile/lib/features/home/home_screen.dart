import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/ai_teaser_card.dart';
import 'package:tutorplatform/features/blog/presentation/widgets/blog_entry.dart';
import 'package:tutorplatform/features/catalog/data/catalog_api.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_bell.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/widgets/battle_entry_button.dart';
import 'package:tutorplatform/features/tutors/presentation/tutor_controllers.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/filter_chips.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_card.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Tab Khám phá: ô tìm, chip môn học, gia sư nổi bật; khách có lời mời đăng
/// nhập. Kéo để làm mới danh mục và danh sách nổi bật.
class HomeScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends ConsumerState<HomeScreen> {
  final _query = TextEditingController();

  @override
  void dispose() {
    _query.dispose();
    super.dispose();
  }

  void _search(String value) {
    final text = value.trim();
    final uri = Uri(
      path: AppRoutes.search,
      queryParameters: text.isEmpty ? null : {'q': text},
    );
    unawaited(context.push(uri.toString()));
  }

  Future<void> _refresh() async {
    ref
      ..invalidate(catalogProvider)
      ..invalidate(featuredTutorsProvider);
    try {
      await ref.read(featuredTutorsProvider.future);
    } on Object {
      // Lỗi được hiện ở khối gia sư nổi bật.
    }
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final l10n = context.l10n;
    final isGuest = ref.watch(authControllerProvider) is! AuthAuthenticated;
    final catalog = ref.watch(catalogProvider);
    final featured = ref.watch(featuredTutorsProvider);

    return Scaffold(
      body: SafeArea(
        child: RefreshIndicator(
          onRefresh: _refresh,
          child: ListView(
            physics: const AlwaysScrollableScrollPhysics(),
            padding: const EdgeInsets.all(AppSpacing.lg),
            children: [
              const SizedBox(height: AppSpacing.sm),
              Row(
                children: [
                  Expanded(
                    child: Text(
                      l10n.discoverGreeting,
                      style: theme.textTheme.headlineSmall,
                    ),
                  ),
                  const BattleEntryButton(),
                  const NotificationBell(),
                ],
              ),
              const SizedBox(height: AppSpacing.lg),
              TextField(
                controller: _query,
                textInputAction: TextInputAction.search,
                onSubmitted: _search,
                decoration: InputDecoration(
                  hintText: l10n.discoverSearchHint,
                  prefixIcon: const Icon(AppIcons.magnifyingGlass),
                ),
              ),
              if (isGuest) ...[
                const SizedBox(height: AppSpacing.lg),
                _LoginPrompt(),
              ],
              const SizedBox(height: AppSpacing.lg),
              const AiTeaserCard(),
              const SizedBox(height: AppSpacing.xl),
              Text(l10n.discoverSubjects, style: theme.textTheme.titleSmall),
              const SizedBox(height: AppSpacing.xs),
              catalog.when(
                loading: () => const Padding(
                  padding: EdgeInsets.symmetric(vertical: AppSpacing.sm),
                  child: Row(
                    children: [
                      Skeleton(width: 80, height: 40),
                      SizedBox(width: AppSpacing.sm),
                      Skeleton(width: 96, height: 40),
                      SizedBox(width: AppSpacing.sm),
                      Skeleton(width: 72, height: 40),
                    ],
                  ),
                ),
                error: (e, _) => ErrorState(
                  error: e,
                  onRetry: () => ref.invalidate(catalogProvider),
                ),
                data: (c) => c.subjects.isEmpty
                    ? Text(l10n.discoverNoSubjects)
                    : SingleChildScrollView(
                        scrollDirection: Axis.horizontal,
                        child: Row(
                          children: [
                            for (final s in c.subjects) ...[
                              SelectChip(
                                label: s.name,
                                selected: false,
                                onTap: () => context.push(
                                  Uri(
                                    path: AppRoutes.search,
                                    queryParameters: {'subjectId': s.id},
                                  ).toString(),
                                ),
                              ),
                              const SizedBox(width: AppSpacing.sm),
                            ],
                          ],
                        ),
                      ),
              ),
              const SizedBox(height: AppSpacing.xl),
              Row(
                children: [
                  Expanded(
                    child: Text(
                      l10n.discoverFeatured,
                      style: theme.textTheme.titleLarge,
                    ),
                  ),
                  TextButton(
                    onPressed: () => context.push(AppRoutes.search),
                    child: Text(l10n.discoverSeeAll),
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.sm),
              featured.when(
                loading: () => const Column(
                  children: [
                    TutorCardSkeleton(),
                    SizedBox(height: AppSpacing.md),
                    TutorCardSkeleton(),
                  ],
                ),
                error: (e, _) => SizedBox(
                  height: 320,
                  child: ErrorState(
                    error: e,
                    onRetry: () => ref.invalidate(featuredTutorsProvider),
                  ),
                ),
                data: (tutors) => tutors.isEmpty
                    ? SizedBox(
                        height: 320,
                        child: EmptyState(
                          icon: AppIcons.graduationCap,
                          title: l10n.discoverNoTutors,
                        ),
                      )
                    : Column(
                        children: [
                          for (final t in tutors) ...[
                            TutorCard(tutor: t),
                            const SizedBox(height: AppSpacing.md),
                          ],
                        ],
                      ),
              ),
              const BlogEntry(),
            ],
          ),
        ),
      ),
    );
  }
}

class _LoginPrompt extends StatelessWidget {
  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return Container(
      padding: const EdgeInsets.all(AppSpacing.lg),
      decoration: BoxDecoration(
        color: context.appColors.primarySoft,
        borderRadius: BorderRadius.circular(AppRadius.card),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(l10n.discoverLoginPrompt, style: theme.textTheme.bodyLarge),
          const SizedBox(height: AppSpacing.md),
          Wrap(
            spacing: AppSpacing.sm,
            runSpacing: AppSpacing.sm,
            children: [
              FilledButton(
                onPressed: () => context.go(AppRoutes.login),
                child: Text(l10n.homeLogin),
              ),
              TextButton(
                onPressed: () => context.go(AppRoutes.register),
                child: Text(l10n.homeRegister),
              ),
            ],
          ),
        ],
      ),
    );
  }
}
