import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/format/name_initial.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/motion.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/core/widgets/status_bar_scrim.dart';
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
    final name = auth is AuthAuthenticated ? givenName(auth.user.fullName) : '';
    const page = EdgeInsets.symmetric(horizontal: AppSpacing.page);

    // Đợt 11: cùng ngôn ngữ với trang chủ học viên — dải ô li có lời chào +
    // lời nhắn viết tay, thẻ số dư kiểu "sổ" nền xanh bảng.
    return Scaffold(
      body: StatusBarScrim(
        child: RefreshIndicator(
          onRefresh: () => _refresh(ref),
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
                    child: Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                name.isEmpty
                                    ? l10n.tutorHomeGreetingNoName
                                    : l10n.tutorHomeGreeting(name),
                                maxLines: 2,
                                overflow: TextOverflow.ellipsis,
                                style: theme.textTheme.headlineMedium,
                              ),
                              const SizedBox(height: AppSpacing.xs),
                              HandNote(l10n.tutorHomeNote, size: 26),
                            ],
                          ),
                        ),
                        const NotificationBell(),
                      ],
                    ),
                  ),
                ),
              ),
              const Padding(padding: page, child: _BalanceCard()),
              const SizedBox(height: AppSpacing.md),
              const Padding(padding: page, child: _ProfileCard()),
              const SizedBox(height: AppSpacing.xl),
              const Padding(padding: page, child: _PendingSection()),
              const SizedBox(height: AppSpacing.xl),
              const Padding(padding: page, child: _UpcomingSection()),
            ].staggered(),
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
    return PaperCard(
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
    final on = context.appColors.heroForeground;
    return PaperCard(
      tone: PaperTone.primary,
      radius: AppRadius.hero,
      padding: const EdgeInsets.all(AppSpacing.page),
      child: balance.when(
        loading: () => const Skeleton(height: 72),
        error: (e, _) => ErrorState(
          error: e,
          onRetry: () => ref.invalidate(walletBalanceProvider),
        ),
        data: (w) => Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(AppIcons.wallet, size: 18, color: on),
                const SizedBox(width: AppSpacing.sm),
                Expanded(
                  child: Text(
                    l10n.tutorHomeBalanceTitle,
                    style: theme.textTheme.labelMedium?.copyWith(color: on),
                  ),
                ),
              ],
            ),
            const SizedBox(height: AppSpacing.sm),
            FittedBox(
              fit: BoxFit.scaleDown,
              alignment: Alignment.centerLeft,
              child: Money(
                w.available,
                style: moneyDisplayStyle(theme.textTheme.displaySmall)
                    ?.copyWith(color: on),
              ),
            ),
            const SizedBox(height: AppSpacing.lg),
            OutlinedButton.icon(
              style: OutlinedButton.styleFrom(
                backgroundColor: theme.colorScheme.surface,
                foregroundColor: theme.colorScheme.primary,
                side: BorderSide.none,
                shape: const StadiumBorder(),
                minimumSize: const Size(0, 44),
              ),
              onPressed: () => context.push(AppRoutes.withdrawals),
              icon: const Icon(AppIcons.bank, size: 18),
              label: Text(l10n.tutorHomeWithdraw),
            ),
          ],
        ),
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
        child: Text(title, style: Theme.of(context).textTheme.titleMedium),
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
