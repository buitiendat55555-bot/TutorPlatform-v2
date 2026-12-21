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
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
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
import 'package:tutorplatform/features/tutors/presentation/widgets/next_available.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/rating_stars.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_card.dart';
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
    final video = safeVideoUri(tutor.introVideoUrl);

    // Đợt 12: mục đầu ("Giới thiệu") sát đầu trang, không để khoảng trống
    // lớn dưới nút Nhắn tin.
    Widget heading(String text, {bool first = false}) => Padding(
      padding: EdgeInsets.only(
        top: first ? AppSpacing.sm : AppSpacing.xxl,
        bottom: AppSpacing.md,
      ),
      child: Text(text, style: theme.textTheme.titleLarge),
    );

    final subjectNames = distinctSubjectNames(tutor.subjects);
    final tagline = [
      if (subjectNames.isNotEmpty) l10n.profileTagline(subjectNames.first),
      if (tutor.area != null && tutor.area!.isNotEmpty) tutor.area!,
    ].join(' · ');
    final canChat = switch (ref.watch(authControllerProvider)) {
      AuthAuthenticated(activeRole: AppRole.tutor) => false,
      _ => true,
    };

    return RefreshIndicator(
      onRefresh: () async {
        ref
          ..invalidate(tutorDetailProvider(tutor.id))
          ..invalidate(tutorReviewsProvider(tutor.id));
        await ref.read(tutorDetailProvider(tutor.id).future);
      },
      child: ListView(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsets.only(bottom: AppSpacing.xl),
        children: [
          _ProfileHeader(tutor: tutor, tagline: tagline, canChat: canChat),
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: AppSpacing.page),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                heading(l10n.profileAbout, first: true),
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
                Padding(
                  padding: const EdgeInsets.only(
                    top: AppSpacing.xxl,
                    bottom: AppSpacing.md,
                  ),
                  child: Row(
                    crossAxisAlignment: CrossAxisAlignment.end,
                    children: [
                      Expanded(
                        child: Text(
                          l10n.profileReviews,
                          style: theme.textTheme.titleLarge,
                        ),
                      ),
                      if (tutor.reviewCount > 0)
                        RatingBadge(
                          rating: tutor.ratingAverage,
                          count: tutor.reviewCount,
                        ),
                    ],
                  ),
                ),
                _Reviews(tutorId: tutor.id),
              ],
            ),
          ),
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
    // Thứ Hai đứng đầu, Chủ nhật cuối. Mỗi khung giờ là một ô nền
    // `primarySoft` (khớp lưới lịch rảnh trên web), chữ số đều nhau.
    const order = [1, 2, 3, 4, 5, 6, 0];
    final slotStyle = theme.textTheme.labelMedium?.copyWith(
      color: theme.colorScheme.primary,
      fontFeatures: const [FontFeature.tabularFigures()],
    );
    return PaperCard(
      child: Column(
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
                      width: 88,
                      child: Padding(
                        padding: const EdgeInsets.only(top: AppSpacing.xs + 2),
                        child: Text(
                          l10n.dayLong(day),
                          style: theme.textTheme.bodyMedium,
                        ),
                      ),
                    ),
                    Expanded(
                      child: Wrap(
                        spacing: AppSpacing.sm,
                        runSpacing: AppSpacing.sm,
                        children: [
                          for (final s in [
                            for (final s in slots)
                              if (s.dayOfWeek.index == day) s,
                          ]..sort((a, b) => a.startMinute - b.startMinute))
                            DecoratedBox(
                              decoration: BoxDecoration(
                                color: context.appColors.primarySoft,
                                borderRadius: BorderRadius.circular(
                                  AppRadius.control,
                                ),
                              ),
                              child: Padding(
                                padding: const EdgeInsets.symmetric(
                                  horizontal: AppSpacing.sm + 2,
                                  vertical: AppSpacing.xs + 2,
                                ),
                                child: Text(
                                  '${formatMinutes(s.startMinute)}–'
                                  '${formatMinutes(s.endMinute)}',
                                  style: slotStyle,
                                ),
                              ),
                            ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
          const SizedBox(height: AppSpacing.sm),
          Text(
            l10n.profileAvailabilityNote,
            style: theme.textTheme.bodySmall?.copyWith(color: muted),
          ),
        ],
      ),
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
          SizedBox(height: AppSpacing.sm),
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Skeleton(width: 96, height: 96, radius: AppRadius.avatar),
              SizedBox(width: AppSpacing.lg),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Skeleton(width: 180, height: 28),
                    SizedBox(height: AppSpacing.sm),
                    Skeleton(width: 140, height: 14),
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

/// Đầu hồ sơ (Đợt 11): dải giấy ô li tràn viền, ảnh lớn có Hero từ thẻ, tên
/// to, dòng giới thiệu ngắn; bên dưới là dải 3 thông tin (đánh giá, kinh
/// nghiệm, hình thức dạy) trong thẻ có mép dày, rồi giờ trống + nút nhắn tin.
class _ProfileHeader extends StatelessWidget {
  const new({
    required this.tutor,
    required this.tagline,
    required this.canChat,
  });

  final TutorDetail tutor;
  final String tagline;
  final bool canChat;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final l10n = context.l10n;
    final muted = context.appColors.muted;
    return NotebookBackground(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(
          AppSpacing.page,
          AppSpacing.sm,
          AppSpacing.page,
          AppSpacing.md,
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Hero(
                  tag: tutorHeroTag(tutor.id),
                  child: AppAvatar(
                    size: 96,
                    semanticLabel: tutor.fullName,
                    imageUrl: tutor.avatarUrl,
                  ),
                ),
                const SizedBox(width: AppSpacing.lg),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Semantics(
                        header: true,
                        child: Text(
                          tutor.fullName,
                          style: theme.textTheme.headlineMedium,
                        ),
                      ),
                      if (tagline.isNotEmpty) ...[
                        const SizedBox(height: AppSpacing.xs),
                        Text(
                          tagline,
                          style: theme.textTheme.bodyMedium?.copyWith(
                            color: muted,
                          ),
                        ),
                      ],
                    ],
                  ),
                ),
              ],
            ),
            const SizedBox(height: AppSpacing.lg),
            PaperCard(
              tone: PaperTone.raised,
              padding: const EdgeInsets.symmetric(
                vertical: AppSpacing.md,
                horizontal: AppSpacing.sm,
              ),
              child: IntrinsicHeight(
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Expanded(
                      child: _Fact(
                        child: RatingBadge(
                          rating: tutor.ratingAverage,
                          count: tutor.reviewCount,
                          stacked: true,
                        ),
                      ),
                    ),
                    const VerticalDivider(width: 1),
                    Expanded(
                      child: _Fact(
                        icon: AppIcons.graduationCap,
                        text: l10n.tutorYears('${tutor.yearsOfExperience}'),
                      ),
                    ),
                    const VerticalDivider(width: 1),
                    Expanded(
                      child: _Fact(
                        icon: AppIcons.mapPin,
                        text: l10n.teachingModeLabel(tutor.teachingMode),
                      ),
                    ),
                  ],
                ),
              ),
            ),
            if (tutor.nextAvailableAt != null || canChat) ...[
              const SizedBox(height: AppSpacing.md),
              Row(
                children: [
                  Expanded(
                    child: Align(
                      alignment: Alignment.centerLeft,
                      child: tutor.nextAvailableAt == null
                          ? const SizedBox.shrink()
                          : NextAvailable(at: tutor.nextAvailableAt),
                    ),
                  ),
                  if (canChat) ...[
                    const SizedBox(width: AppSpacing.sm),
                    StartChatButton(
                      label: l10n.chatMessageTutor,
                      returnTo: '/gia-su/',
                      tutorId: tutor.id,
                    ),
                  ],
                ],
              ),
            ],
          ],
        ),
      ),
    );
  }
}

/// Một ô trong dải thông tin của hồ sơ: icon trên, chữ dưới (tối đa 2 dòng).
class _Fact extends StatelessWidget {
  const new({this.icon, this.text, this.child});

  final IconData? icon;
  final String? text;
  final Widget? child;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: AppSpacing.xs),
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          if (child != null)
            child!
          else ...[
            Icon(icon, size: 22, color: theme.colorScheme.primary),
            const SizedBox(height: AppSpacing.xs),
            Text(
              text ?? '',
              textAlign: TextAlign.center,
              maxLines: 2,
              overflow: TextOverflow.ellipsis,
              style: theme.textTheme.labelMedium,
            ),
          ],
        ],
      ),
    );
  }
}
