import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/auth/safe_next.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/platform/url_opener.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/app_avatar.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/booking/domain/slot_grid.dart';
import 'package:tutorplatform/features/chat/presentation/widgets/start_chat_button.dart';
import 'package:tutorplatform/features/tutors/data/dto/availability_slot.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_detail.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_review.dart';
import 'package:tutorplatform/features/tutors/data/tutors_api.dart';
import 'package:tutorplatform/features/tutors/domain/video_link.dart';
import 'package:tutorplatform/features/tutors/presentation/tutor_controllers.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/filter_chips.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/rating_stars.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_labels.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/gia-su/:id`: hồ sơ công khai. Thanh dưới có giá/giờ và nút Đặt lịch
/// (khách được đưa tới đăng nhập kèm `next`).
class TutorProfileScreen extends ConsumerWidget {
  const new({required this.tutorId, super.key});

  final String tutorId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final detail = ref.watch(tutorDetailProvider(tutorId));

    return Scaffold(
      appBar: AppBar(),
      body: SafeArea(
        child: detail.when(
          loading: () => const _ProfileSkeleton(),
          error: (e, _) {
            if (AppException.from(e).status == 404) {
              return EmptyState(
                icon: AppIcons.user,
                title: l10n.profileNotFoundTitle,
                message: l10n.profileNotFoundBody,
                actionLabel: l10n.profileBackToSearch,
                onAction: () => context.go(AppRoutes.search),
              );
            }
            return ErrorState(
              error: e,
              onRetry: () => ref.invalidate(tutorDetailProvider(tutorId)),
            );
          },
          data: (tutor) => _ProfileBody(tutor: tutor),
        ),
      ),
      bottomNavigationBar: detail.hasValue
          ? _BookBar(tutor: detail.requireValue)
          : null,
    );
  }
}

class _BookBar extends ConsumerWidget {
  const new({required this.tutor});

  final TutorDetail tutor;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final l10n = context.l10n;
    final isGuest = ref.watch(authControllerProvider) is! AuthAuthenticated;
    final target = '/dat-lich/${tutor.id}';
    return Material(
      color: theme.colorScheme.surface,
      child: DecoratedBox(
        decoration: BoxDecoration(
          border: Border(top: BorderSide(color: theme.colorScheme.outline)),
        ),
        child: SafeArea(
          top: false,
          child: Padding(
            padding: const EdgeInsets.all(AppSpacing.lg),
            child: Row(
              children: [
                Expanded(
                  child: Text.rich(
                    TextSpan(
                      text: formatVnd(tutor.hourlyRate),
                      style: theme.textTheme.titleMedium?.copyWith(
                        fontFeatures: const [FontFeature.tabularFigures()],
                      ),
                      children: [
                        TextSpan(
                          text: l10n.tutorPerHourSuffix,
                          style: theme.textTheme.bodySmall?.copyWith(
                            color: context.appColors.muted,
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
                FilledButton(
                  onPressed: () =>
                      context.push(isGuest ? loginLocation(target) : target),
                  child: Text(l10n.profileBook),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _ProfileBody extends ConsumerWidget {
  const new({required this.tutor});

  final TutorDetail tutor;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final l10n = context.l10n;
    final muted = context.appColors.muted;
    final video = safeVideoUri(tutor.introVideoUrl);

    Widget heading(String text) => Padding(
      padding: const EdgeInsets.only(top: AppSpacing.xl, bottom: AppSpacing.sm),
      child: Text(text, style: theme.textTheme.titleLarge),
    );

    return RefreshIndicator(
      onRefresh: () async {
        ref
          ..invalidate(tutorDetailProvider(tutor.id))
          ..invalidate(tutorReviewsProvider(tutor.id));
        await ref.read(tutorDetailProvider(tutor.id).future);
      },
      child: ListView(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsets.fromLTRB(
          AppSpacing.lg,
          0,
          AppSpacing.lg,
          AppSpacing.xl,
        ),
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const AppAvatar(size: 88),
              const SizedBox(width: AppSpacing.lg),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(tutor.fullName, style: theme.textTheme.headlineSmall),
                    const SizedBox(height: AppSpacing.xs),
                    RatingBadge(
                      rating: tutor.ratingAverage,
                      count: tutor.reviewCount,
                    ),
                    const SizedBox(height: AppSpacing.xs),
                    Text(
                      l10n.tutorYears('${tutor.yearsOfExperience}'),
                      style: theme.textTheme.bodyMedium?.copyWith(color: muted),
                    ),
                  ],
                ),
              ),
            ],
          ),
          const SizedBox(height: AppSpacing.lg),
          if (ref.watch(authControllerProvider) case final AuthAuthenticated a
              when a.activeRole == AppRole.tutor)
            const SizedBox.shrink()
          else ...[
            SizedBox(
              width: double.infinity,
              child: StartChatButton(
                label: l10n.chatMessageTutor,
                returnTo: '/gia-su/',
                tutorId: tutor.id,
              ),
            ),
            const SizedBox(height: AppSpacing.lg),
          ],
          Row(
            children: [
              Icon(AppIcons.mapPin, size: 18, color: muted),
              const SizedBox(width: AppSpacing.xs),
              Expanded(
                child: Text(
                  [
                    l10n.teachingModeLabel(tutor.teachingMode),
                    if (tutor.area != null && tutor.area!.isNotEmpty)
                      tutor.area!,
                  ].join(' · '),
                  style: theme.textTheme.bodyMedium,
                ),
              ),
            ],
          ),
          heading(l10n.profileAbout),
          // Nội dung do người dùng nhập: luôn là văn bản thuần.
          Text(
            (tutor.bio == null || tutor.bio!.trim().isEmpty)
                ? l10n.profileNoBio
                : tutor.bio!,
            style: theme.textTheme.bodyLarge,
          ),
          if (tutor.subjects.isNotEmpty) ...[
            heading(l10n.profileSubjects),
            Wrap(
              spacing: AppSpacing.sm,
              runSpacing: AppSpacing.sm,
              children: [
                for (final s in tutor.subjects)
                  SubjectTag('${s.subjectName} · ${s.gradeLevelName}'),
              ],
            ),
          ],
          heading(l10n.profileAvailability),
          _AvailabilitySummary(slots: tutor.availability),
          if (video != null) ...[
            heading(l10n.profileVideo),
            OutlinedButton.icon(
              icon: const Icon(AppIcons.videoCamera, size: 20),
              label: Text(l10n.profileOpenVideo),
              onPressed: () async {
                final messenger = ScaffoldMessenger.of(context);
                final ok = await ref.read(urlOpenerProvider)(video);
                if (!ok) {
                  messenger.showSnackBar(
                    SnackBar(content: Text(l10n.profileVideoFailed)),
                  );
                }
              },
            ),
          ],
          heading(l10n.profileReviews),
          _Reviews(tutorId: tutor.id),
        ],
      ),
    );
  }
}

class _AvailabilitySummary extends StatelessWidget {
  const new({required this.slots});

  final List<AvailabilitySlot> slots;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final l10n = context.l10n;
    final muted = context.appColors.muted;
    if (slots.isEmpty) {
      return Text(
        l10n.profileNoAvailability,
        style: theme.textTheme.bodyMedium?.copyWith(color: muted),
      );
    }
    // Thứ Hai đứng đầu, Chủ nhật cuối.
    const order = [1, 2, 3, 4, 5, 6, 0];
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        for (final day in order)
          if (slots.any((s) => s.dayOfWeek.index == day))
            Padding(
              padding: const EdgeInsets.symmetric(vertical: AppSpacing.xs),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  SizedBox(
                    width: 96,
                    child: Text(
                      l10n.dayLong(day),
                      style: theme.textTheme.bodyMedium,
                    ),
                  ),
                  Expanded(
                    child: Text(
                      ([
                            for (final s in slots)
                              if (s.dayOfWeek.index == day) s,
                          ]..sort((a, b) => a.startMinute - b.startMinute))
                          .map(
                            (s) =>
                                '${formatMinutes(s.startMinute)}–'
                                '${formatMinutes(s.endMinute)}',
                          )
                          .join(',  '),
                      style: theme.textTheme.bodyMedium?.copyWith(
                        fontFeatures: const [FontFeature.tabularFigures()],
                      ),
                    ),
                  ),
                ],
              ),
            ),
        const SizedBox(height: AppSpacing.xs),
        Text(
          l10n.profileAvailabilityNote,
          style: theme.textTheme.bodySmall?.copyWith(color: muted),
        ),
      ],
    );
  }
}

class _Reviews extends ConsumerWidget {
  const new({required this.tutorId});

  final String tutorId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final provider = tutorReviewsProvider(tutorId);
    final reviews = ref.watch(provider);
    return reviews.when(
      loading: () => const Column(
        children: [
          Skeleton(height: 56),
          SizedBox(height: AppSpacing.md),
          Skeleton(height: 56),
        ],
      ),
      error: (e, _) => SizedBox(
        height: 320,
        child: ErrorState(error: e, onRetry: () => ref.invalidate(provider)),
      ),
      data: (state) {
        if (state.items.isEmpty) {
          return Text(
            l10n.profileNoReviews,
            style: theme.textTheme.bodyMedium?.copyWith(
              color: context.appColors.muted,
            ),
          );
        }
        return Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            for (final r in state.items) ...[
              _ReviewTile(review: r),
              const Divider(height: AppSpacing.xl),
            ],
            if (state.hasMore)
              Align(
                alignment: Alignment.centerLeft,
                child: state.loadingMore
                    ? const Padding(
                        padding: EdgeInsets.all(AppSpacing.md),
                        child: SizedBox(
                          width: 24,
                          height: 24,
                          child: CircularProgressIndicator(strokeWidth: 2),
                        ),
                      )
                    : OutlinedButton(
                        onPressed: ref.read(provider.notifier).loadMore,
                        child: Text(l10n.profileMoreReviews),
                      ),
              ),
          ],
        );
      },
    );
  }
}

class _ReviewTile extends StatelessWidget {
  const new({required this.review});

  final TutorReview review;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Expanded(
              child: Text(
                review.studentName,
                style: theme.textTheme.titleSmall,
              ),
            ),
            Text(
              formatDate(review.createdAt),
              style: theme.textTheme.bodySmall?.copyWith(color: muted),
            ),
          ],
        ),
        const SizedBox(height: AppSpacing.xs),
        Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            for (var i = 1; i <= 5; i++)
              Icon(
                AppIcons.starFill,
                size: 14,
                color: i <= review.rating
                    ? context.appColors.accent
                    : theme.colorScheme.outline,
              ),
          ],
        ),
        if (review.comment != null && review.comment!.trim().isNotEmpty) ...[
          const SizedBox(height: AppSpacing.sm),
          Text(review.comment!, style: theme.textTheme.bodyMedium),
        ],
      ],
    );
  }
}

class _ProfileSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) {
    return const Padding(
      padding: EdgeInsets.all(AppSpacing.lg),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Skeleton(width: 88, height: 88, radius: AppRadius.avatar),
              SizedBox(width: AppSpacing.lg),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Skeleton(width: 180, height: 24),
                    SizedBox(height: AppSpacing.sm),
                    Skeleton(width: 120, height: 14),
                  ],
                ),
              ),
            ],
          ),
          SizedBox(height: AppSpacing.xl),
          Skeleton(),
          SizedBox(height: AppSpacing.sm),
          Skeleton(),
          SizedBox(height: AppSpacing.sm),
          Skeleton(width: 200),
        ],
      ),
    );
  }
}
