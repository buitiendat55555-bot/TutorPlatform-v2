import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';
import 'package:tutorplatform/features/bookings/presentation/bookings_controllers.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/booking_tile.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_bell.dart';
import 'package:tutorplatform/features/tutor_home/data/dto/my_tutor_profile.dart';
import 'package:tutorplatform/features/tutor_home/data/tutor_api.dart';
import 'package:tutorplatform/features/tutor_home/domain/tutor_rules.dart';
import 'package:tutorplatform/features/tutor_home/presentation/widgets/confirm_reject_bar.dart';
import 'package:tutorplatform/features/wallet/data/wallet_api.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Số thẻ tối đa mỗi nhóm trên màn tổng quan (phần còn lại ở Lịch dạy).
const int _homeLimit = 3;

/// `/gia-su-cua-toi`: tổng quan của gia sư. Hồ sơ/bằng cấp/lịch rảnh chỉ đọc
/// trạng thái, quản lý trên web.
class TutorHomeScreen extends ConsumerWidget {
  const new({super.key});

  Future<void> _refresh(WidgetRef ref) async {
    ref
      ..invalidate(myTutorProfileProvider)
      ..invalidate(teachingBookingsProvider)
      ..invalidate(walletBalanceProvider);
    try {
      await ref.read(teachingBookingsProvider(BookingStatus.pending).future);
    } on Object {
      // Lỗi hiện ở từng khối.
    }
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final auth = ref.watch(authControllerProvider);
    final name = auth is AuthAuthenticated ? auth.user.fullName : '';

    return Scaffold(
      body: SafeArea(
        child: RefreshIndicator(
          onRefresh: () => _refresh(ref),
          child: ListView(
            physics: const AlwaysScrollableScrollPhysics(),
            padding: const EdgeInsets.all(AppSpacing.lg),
            children: [
              const SizedBox(height: AppSpacing.sm),
              Row(
                children: [
                  Expanded(
                    child: Text(
                      l10n.tutorHomeGreeting(name),
                      style: theme.textTheme.headlineSmall,
                    ),
                  ),
                  const NotificationBell(),
                ],
              ),
              const SizedBox(height: AppSpacing.lg),
              const _ProfileCard(),
              const SizedBox(height: AppSpacing.lg),
              const _BalanceCard(),
              const SizedBox(height: AppSpacing.xl),
              const _PendingSection(),
              const SizedBox(height: AppSpacing.xl),
              const _UpcomingSection(),
            ],
          ),
        ),
      ),
    );
  }
}

class _ProfileCard extends ConsumerWidget {
  const new();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final profile = ref.watch(myTutorProfileProvider);
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: profile.when(
          loading: () => const Skeleton(height: 56),
          error: (e, _) => ErrorState(
            error: e,
            onRetry: () => ref.invalidate(myTutorProfileProvider),
          ),
          data: (p) {
            final (label, tone) = switch (p?.status) {
              TutorApproval.approved => (
                l10n.tutorHomeProfileApproved,
                BadgeTone.success,
              ),
              TutorApproval.pending => (
                l10n.tutorHomeProfilePending,
                BadgeTone.warning,
              ),
              TutorApproval.rejected => (
                l10n.tutorHomeProfileRejected,
                BadgeTone.danger,
              ),
              _ => (l10n.tutorHomeProfileNone, BadgeTone.neutral),
            };
            final reason = p?.rejectionReason;
            return Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                StatusBadge(label: label, tone: tone),
                if (reason != null && reason.isNotEmpty) ...[
                  const SizedBox(height: AppSpacing.sm),
                  // Nội dung người dùng: chữ thuần.
                  Text(
                    l10n.tutorHomeProfileReason(reason),
                    style: theme.textTheme.bodyMedium,
                  ),
                ],
                const SizedBox(height: AppSpacing.sm),
                Text(
                  l10n.tutorHomeProfileWebNote,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: context.appColors.muted,
                  ),
                ),
              ],
            );
          },
        ),
      ),
    );
  }
}

class _BalanceCard extends ConsumerWidget {
  const new();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final balance = ref.watch(walletBalanceProvider);
    return Card(
      clipBehavior: Clip.antiAlias,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(height: 4, color: theme.colorScheme.primary),
          Padding(
            padding: const EdgeInsets.all(AppSpacing.lg),
            child: balance.when(
              loading: () => const Skeleton(height: 72),
              error: (e, _) => ErrorState(
                error: e,
                onRetry: () => ref.invalidate(walletBalanceProvider),
              ),
              data: (w) => Row(
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          l10n.tutorHomeBalanceTitle.toUpperCase(),
                          style: theme.textTheme.labelSmall?.copyWith(
                            color: context.appColors.muted,
                          ),
                        ),
                        const SizedBox(height: AppSpacing.xs),
                        Money(
                          w.available,
                          style: moneyDisplayStyle(
                            theme.textTheme.headlineMedium,
                          ),
                        ),
                      ],
                    ),
                  ),
                  OutlinedButton(
                    onPressed: () => context.push(AppRoutes.withdrawals),
                    child: Text(l10n.tutorHomeWithdraw),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _SectionHeader extends StatelessWidget {
  const new({required this.title, this.onSeeAll});

  final String title;
  final VoidCallback? onSeeAll;

  @override
  Widget build(BuildContext context) => Row(
    children: [
      Expanded(
        child: Text(title, style: Theme.of(context).textTheme.titleLarge),
      ),
      if (onSeeAll != null)
        TextButton(
          onPressed: onSeeAll,
          child: Text(context.l10n.tutorHomeSeeAll),
        ),
    ],
  );
}

class _SectionSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => const Column(
    children: [
      Skeleton(height: 112),
      SizedBox(height: AppSpacing.md),
    ],
  );
}

class _EmptyLine extends StatelessWidget {
  const new(this.text);

  final String text;

  @override
  Widget build(BuildContext context) => Row(
    children: [
      Icon(AppIcons.info, size: 20, color: context.appColors.muted),
      const SizedBox(width: AppSpacing.sm),
      Expanded(
        child: Text(
          text,
          style: Theme.of(context).textTheme.bodyMedium
              ?.copyWith(color: context.appColors.muted),
        ),
      ),
    ],
  );
}

class _PendingSection extends ConsumerWidget {
  const new();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final provider = teachingBookingsProvider(BookingStatus.pending);
    final state = ref.watch(provider);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        _SectionHeader(
          title: l10n.tutorHomePendingTitle,
          onSeeAll: () => context.go(AppRoutes.tutorSchedule),
        ),
        const SizedBox(height: AppSpacing.sm),
        state.when(
          loading: () => const _SectionSkeleton(),
          error: (e, _) =>
              ErrorState(error: e, onRetry: () => ref.invalidate(provider)),
          data: (d) => d.items.isEmpty
              ? _EmptyLine(l10n.tutorHomePendingEmpty)
              : TickingNow(
                  builder: (context, now) => Column(
                    children: [
                      for (final BookingSummary b in d.items.take(_homeLimit))
                        Padding(
                          padding: const EdgeInsets.only(bottom: AppSpacing.md),
                          child: BookingTile(
                            booking: b,
                            now: now,
                            forTutor: true,
                            action: DecisionButtons(
                              bookingId: b.id,
                              studentName: b.counterpartName,
                              amount: b.totalAmount,
                            ),
                          ),
                        ),
                    ],
                  ),
                ),
        ),
      ],
    );
  }
}

class _UpcomingSection extends ConsumerWidget {
  const new();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final provider = teachingBookingsProvider(BookingStatus.confirmed);
    final state = ref.watch(provider);
    return state.when(
      loading: () => const _SectionSkeleton(),
      error: (e, _) =>
          ErrorState(error: e, onRetry: () => ref.invalidate(provider)),
      data: (d) => TickingNow(
        builder: (context, now) {
          final split = splitConfirmed(d.items, now);
          Widget tiles(List<BookingSummary> list) => Column(
            children: [
              for (final b in list.take(_homeLimit))
                Padding(
                  padding: const EdgeInsets.only(bottom: AppSpacing.md),
                  child: BookingTile(booking: b, now: now, forTutor: true),
                ),
            ],
          );
          return Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              if (split.toClose.isNotEmpty) ...[
                _SectionHeader(title: l10n.tutorHomeToCloseTitle),
                const SizedBox(height: AppSpacing.sm),
                tiles(split.toClose),
                const SizedBox(height: AppSpacing.md),
              ],
              _SectionHeader(
                title: l10n.tutorHomeUpcomingTitle,
                onSeeAll: () => context.go(AppRoutes.tutorSchedule),
              ),
              const SizedBox(height: AppSpacing.sm),
              if (split.upcoming.isEmpty)
                _EmptyLine(l10n.tutorHomeUpcomingEmpty)
              else
                tiles(split.upcoming),
            ],
          );
        },
      ),
    );
  }
}
