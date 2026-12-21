import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/format/name_initial.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/ds_misc.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';
import 'package:tutorplatform/core/widgets/ds/motion.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
import 'package:tutorplatform/core/widgets/ds/subject_style.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/status_bar_scrim.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/ai_teaser_card.dart';
import 'package:tutorplatform/features/blog/presentation/widgets/blog_entry.dart';
import 'package:tutorplatform/features/catalog/data/catalog_api.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_bell.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/widgets/battle_entry_button.dart';
import 'package:tutorplatform/features/tutors/presentation/tutor_controllers.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_card.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Tab Khám phá (trang chủ học viên). Đợt 11: dải đầu "trang vở ô li" với lời
/// chào theo tên + câu hỏi viết tay mực tím, ô tìm; thẻ hero trợ giảng AI;
/// lưới lối tắt học cùng trợ giảng; ô môn học có icon theo môn; gia sư nổi
/// bật. Khách có lời mời đăng nhập. Kéo để làm mới danh mục và danh sách nổi
/// bật.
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
    final auth = ref.watch(authControllerProvider);
    final isGuest = auth is! AuthAuthenticated;
    final firstName = auth is AuthAuthenticated
        ? givenName(auth.user.fullName)
        : null;
    final catalog = ref.watch(catalogProvider);
    final featured = ref.watch(featuredTutorsProvider);
    const page = EdgeInsets.symmetric(horizontal: AppSpacing.page);

    return Scaffold(
      body: StatusBarScrim(
        child: RefreshIndicator(
          onRefresh: _refresh,
          child: ListView(
            physics: const AlwaysScrollableScrollPhysics(),
            padding: const EdgeInsets.only(bottom: AppSpacing.xl),
            children: <Widget>[
              NotebookBackground(
                margin: 12,
                child: SafeArea(
                  bottom: false,
                  child: Padding(
                    padding: const EdgeInsets.fromLTRB(
                      AppSpacing.page,
                      AppSpacing.lg,
                      AppSpacing.sm,
                      AppSpacing.lg,
                    ),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text(
                                    firstName == null || firstName.isEmpty
                                        ? l10n.homeHelloGuest
                                        : l10n.homeHello(firstName),
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: theme.textTheme.headlineMedium,
                                  ),
                                  const SizedBox(height: AppSpacing.xs),
                                  HandNote(l10n.discoverGreeting, size: 26),
                                ],
                              ),
                            ),
                            const BattleEntryButton(),
                            const NotificationBell(),
                          ],
                        ),
                        const SizedBox(height: AppSpacing.lg),
                        Padding(
                          padding: const EdgeInsets.only(right: AppSpacing.md),
                          child: TextField(
                            controller: _query,
                            textInputAction: TextInputAction.search,
                            onSubmitted: _search,
                            decoration: InputDecoration(
                              hintText: l10n.discoverSearchHint,
                              prefixIcon: const Icon(AppIcons.magnifyingGlass),
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ),
              SectionHeader(
                l10n.discoverSubjects,
                padding: const EdgeInsets.fromLTRB(
                  AppSpacing.page,
                  AppSpacing.xs,
                  AppSpacing.sm,
                  AppSpacing.sm,
                ),
              ),
              catalog.when(
                loading: () => const Padding(
                  padding: page,
                  child: Row(
                    children: [
                      Skeleton(width: 56, height: 56, radius: AppRadius.card),
                      SizedBox(width: AppSpacing.lg),
                      Skeleton(width: 56, height: 56, radius: AppRadius.card),
                      SizedBox(width: AppSpacing.lg),
                      Skeleton(width: 56, height: 56, radius: AppRadius.card),
                    ],
                  ),
                ),
                error: (e, _) => ErrorState(
                  error: e,
                  onRetry: () => ref.invalidate(catalogProvider),
                ),
                data: (c) => c.subjects.isEmpty
                    ? Padding(
                        padding: page,
                        child: Text(l10n.discoverNoSubjects),
                      )
                    : SingleChildScrollView(
                        scrollDirection: Axis.horizontal,
                        padding: const EdgeInsets.symmetric(
                          horizontal: AppSpacing.page - AppSpacing.sm,
                        ),
                        child: Row(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            for (final s in c.subjects)
                              SubjectTile(
                                name: s.name,
                                onTap: () => context.push(
                                  Uri(
                                    path: AppRoutes.search,
                                    queryParameters: {'subjectId': s.id},
                                  ).toString(),
                                ),
                              ),
                          ],
                        ),
                      ),
              ),
              const SizedBox(height: AppSpacing.lg),
              if (isGuest) ...[
                const Padding(padding: page, child: _LoginPrompt()),
                const SizedBox(height: AppSpacing.lg),
              ],
              const Padding(padding: page, child: AiTeaserCard()),
              SectionHeader(l10n.homeQuickTitle),
              const Padding(padding: page, child: _QuickActions()),
              SectionHeader(
                l10n.discoverFeatured,
                actionLabel: l10n.discoverSeeAll,
                onAction: () => context.push(AppRoutes.search),
              ),
              Padding(
                padding: page,
                child: featured.when(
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
                            illustration: IllustrationKind.search,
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
              ),
              const Padding(padding: page, child: BlogEntry()),
            ].staggered(),
          ),
        ),
      ),
    );
  }
}

/// Lưới 2×2 lối tắt tới các công cụ học cùng trợ giảng (đều cần đăng nhập;
/// khách bấm thì router đưa tới màn đăng nhập).
class _QuickActions extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final scheme = Theme.of(context).colorScheme;
    final c = context.appColors;
    final items = [
      (
        AppIcons.camera,
        l10n.homeQuickHomework,
        l10n.homeQuickHomeworkHint,
        scheme.primary,
        AppRoutes.aiHomework,
      ),
      (
        AppIcons.microphone,
        l10n.homeQuickVoice,
        l10n.homeQuickVoiceHint,
        c.ink,
        AppRoutes.aiVoice,
      ),
      (
        AppIcons.cards,
        l10n.homeQuickStudy,
        l10n.homeQuickStudyHint,
        c.warning,
        AppRoutes.aiStudy,
      ),
      (
        AppIcons.plant,
        l10n.homeQuickFocus,
        l10n.homeQuickFocusHint,
        c.success,
        AppRoutes.focus,
      ),
    ];
    return LayoutBuilder(
      builder: (context, box) {
        const gap = AppSpacing.md;
        final w = (box.maxWidth - gap) / 2;
        return Wrap(
          spacing: gap,
          runSpacing: gap,
          children: [
            for (final (icon, title, hint, color, route) in items)
              SizedBox(
                width: w,
                child: PaperCard(
                  tone: PaperTone.raised,
                  padding: const EdgeInsets.all(AppSpacing.md + 2),
                  onTap: () => context.push(route),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Container(
                        width: 40,
                        height: 40,
                        decoration: BoxDecoration(
                          color: color.withValues(alpha: 0.13),
                          borderRadius: BorderRadius.circular(
                            AppRadius.control,
                          ),
                        ),
                        child: Icon(icon, color: color, size: 22),
                      ),
                      const SizedBox(height: AppSpacing.md),
                      Text(
                        title,
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: Theme.of(context).textTheme.titleSmall,
                      ),
                      Text(
                        hint,
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: Theme.of(context).textTheme.bodySmall
                            ?.copyWith(color: c.muted),
                      ),
                    ],
                  ),
                ),
              ),
          ],
        );
      },
    );
  }
}

class _LoginPrompt extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return PaperCard(
      tone: PaperTone.soft,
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
