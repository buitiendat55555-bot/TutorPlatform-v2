import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/auth_avatar.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/ask_assistant_button.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/booking_assignments_card.dart';
import 'package:tutorplatform/features/booking/data/booking_api.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/domain/booking_rules.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/booking_labels.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/cancel_sheet.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/dispute_sheet.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/review_sheet.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/session_review_entry.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/session_timeline.dart';
import 'package:tutorplatform/features/chat/presentation/widgets/start_chat_button.dart';
import 'package:tutorplatform/features/tutor_home/presentation/widgets/confirm_reject_bar.dart';
import 'package:tutorplatform/features/tutor_home/presentation/widgets/session_actions.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/bookings/:id`: chi tiết một lịch, dùng chung học viên và gia sư; hành
/// động theo vai trò của người xem trong lịch. Lịch không thuộc mình ⇒ API trả
/// 404 (chống IDOR) ⇒ hiện "Không tìm thấy".
class BookingDetailScreen extends ConsumerWidget {
  const new({required this.bookingId, super.key});

  final String bookingId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final booking = ref.watch(bookingDetailProvider(bookingId));
    final auth = ref.watch(authControllerProvider);
    final userId = auth is AuthAuthenticated ? auth.user.id : null;
    final fallback =
        auth is AuthAuthenticated && auth.activeRole == AppRole.tutor
        ? AppRoutes.tutorSchedule
        : AppRoutes.studentSchedule;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.bookingDetailTitle),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go(fallback),
        ),
      ),
      body: SafeArea(
        child: booking.when(
          loading: () => const _DetailSkeleton(),
          error: (e, _) => AppException.from(e).status == 404
              ? EmptyState(
                  icon: AppIcons.calendarBlank,
                  title: l10n.detailNotFound,
                  actionLabel: l10n.detailBackToList,
                  onAction: () => context.go(fallback),
                )
              : ErrorState(
                  error: e,
                  onRetry: () =>
                      ref.invalidate(bookingDetailProvider(bookingId)),
                ),
          data: (b) => RefreshIndicator(
            onRefresh: () async {
              ref.invalidate(bookingDetailProvider(bookingId));
              await ref.read(bookingDetailProvider(bookingId).future);
            },
            child: TickingNow(
              builder: (context, now) => _DetailBody(
                booking: b,
                now: now,
                isStudent: b.studentId == userId,
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _DetailSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => const Padding(
    padding: EdgeInsets.all(AppSpacing.lg),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Skeleton(width: 220, height: 28),
        SizedBox(height: AppSpacing.sm),
        Skeleton(width: 140),
        SizedBox(height: AppSpacing.xl),
        Skeleton(height: 120),
        SizedBox(height: AppSpacing.lg),
        Skeleton(height: 160),
      ],
    ),
  );
}

class _DetailBody extends ConsumerWidget {
  const new({
    required this.booking,
    required this.now,
    required this.isStudent,
  });

  final Booking booking;
  final DateTime now;
  final bool isStudent;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final b = booking;
    final quote = cancelQuote(b, now);
    final money = paymentBreakdown(b, forStudent: isStudent);
    final showCancel = isStudent && (quote.allowed || quote.windowPassed);

    return ListView(
      physics: const AlwaysScrollableScrollPhysics(),
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        Text(
          l10n.bookingsSubjectGrade(b.subjectName, b.gradeLevelName),
          style: theme.textTheme.headlineSmall,
        ),
        const SizedBox(height: AppSpacing.xs),
        Wrap(
          spacing: AppSpacing.md,
          runSpacing: AppSpacing.sm,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                AuthAvatar(
                  size: 32,
                  imageUrl: isStudent ? b.tutorAvatarUrl : b.studentAvatarUrl,
                  semanticLabel: isStudent ? b.tutorName : b.studentName,
                ),
                const SizedBox(width: AppSpacing.sm),
                Flexible(
                  child: Text(
                    isStudent
                        ? l10n.bookingsWithTutor(b.tutorName)
                        : l10n.bookingsWithStudent(b.studentName),
                    style: theme.textTheme.bodyLarge?.copyWith(color: muted),
                  ),
                ),
              ],
            ),
            StatusBadge(
              label: l10n.bookingStatusLabel(b.status),
              tone: bookingTone(b.status),
            ),
          ],
        ),
        if (!isStudent && b.status == BookingStatus.pending) ...[
          const SizedBox(height: AppSpacing.lg),
          ConfirmRejectBar(
            bookingId: b.id,
            studentName: b.studentName,
            amount: b.totalAmount,
          ),
        ],
        const SizedBox(height: AppSpacing.lg),
        StartChatButton(
          label: isStudent ? l10n.chatMessageTutor : l10n.chatMessageStudent,
          returnTo: '/bookings/',
          tutorId: isStudent ? b.tutorId : null,
          studentId: isStudent ? null : b.studentId,
        ),
        const SizedBox(height: AppSpacing.sm),
        AskAssistantButton(bookingId: b.id),
        if (isStudent &&
            (b.status == BookingStatus.awaitingPayment || showCancel)) ...[
          const SizedBox(height: AppSpacing.lg),
          if (isStudent && b.status == BookingStatus.awaitingPayment)
            FilledButton(
              onPressed: () => context.push('/bookings/${b.id}/thanh-toan'),
              child: Text(l10n.detailPay),
            ),
          if (showCancel) ...[
            if (b.status == BookingStatus.awaitingPayment)
              const SizedBox(height: AppSpacing.sm),
            OutlinedButton(
              onPressed: () => showCancelSheet(context, b),
              child: Text(l10n.detailCancel),
            ),
          ],
        ],
        const SizedBox(height: AppSpacing.xl),
        _Section(
          title: l10n.detailSessionsTitle,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              _StatusNote(booking: b, isStudent: isStudent),
              SessionTimeline(
                booking: b,
                now: now,
                isStudent: isStudent,
                sessionAction: isStudent
                    ? studentSessionActions(b, now)
                    : tutorSessionActions(b, now),
                onDispute: (s) =>
                    showDisputeSheet(context, bookingId: b.id, session: s),
              ),
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        _Section(
          title: l10n.detailPaymentTitle,
          child: Column(
            children: [
              if (isStudent && b.discountAmount > 0) ...[
                _Row(label: l10n.bookTuition, value: Money(b.totalAmount)),
                _Row(
                  label: b.couponCode == null
                      ? l10n.bookDiscount
                      : l10n.bookDiscountLine(b.couponCode!),
                  value: Money(-b.discountAmount),
                ),
              ],
              _Row(
                label: isStudent && b.discountAmount > 0
                    ? l10n.bookPayable
                    : l10n.detailTotal,
                value: Money(
                  isStudent ? b.payableAmount : b.totalAmount,
                  style: moneyDisplayStyle(theme.textTheme.titleLarge),
                ),
              ),
              const Divider(height: AppSpacing.xl),
              if (money.held > 0)
                _Row(label: l10n.detailHeld, value: Money(money.held)),
              if (money.released > 0)
                _Row(label: l10n.detailReleased, value: Money(money.released)),
              if (money.refunded > 0)
                _Row(label: l10n.detailRefunded, value: Money(money.refunded)),
              _Row(
                label: l10n.detailHourlyRate,
                value: Text(l10n.detailPerHour(formatVnd(b.hourlyRate))),
              ),
              _Row(
                label: l10n.detailMode,
                value: Text(
                  '${l10n.bookingModeLabel(b.mode)} · '
                  '${l10n.bookingTypeLabel(b.type)}',
                ),
              ),
              _Row(
                label: l10n.detailCreatedAt,
                value: Text(formatDateTime(b.createdAt)),
              ),
            ],
          ),
        ),
        if (isStudent) ...[
          const SizedBox(height: AppSpacing.lg),
          _Section(
            title: l10n.detailReviewTitle,
            child: _ReviewBlock(booking: b),
          ),
        ],
        if (b.status == BookingStatus.pending ||
            b.status == BookingStatus.confirmed ||
            b.status == BookingStatus.completed ||
            !isStudent) ...[
          const SizedBox(height: AppSpacing.lg),
          BookingAssignmentsCard(booking: b, isStudent: isStudent),
        ],
      ],
    );
  }
}

class _Section extends StatelessWidget {
  const new({required this.title, required this.child});

  final String title;
  final Widget child;

  @override
  Widget build(BuildContext context) => Card(
    child: Padding(
      padding: const EdgeInsets.all(AppSpacing.lg),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(title, style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: AppSpacing.lg),
          child,
        ],
      ),
    ),
  );
}

class _Row extends StatelessWidget {
  const new({required this.label, required this.value});

  final String label;
  final Widget value;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: AppSpacing.xs),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.baseline,
        textBaseline: TextBaseline.alphabetic,
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text(
            label,
            style: theme.textTheme.bodyMedium?.copyWith(
              color: context.appColors.muted,
            ),
          ),
          const SizedBox(width: AppSpacing.lg),
          Flexible(
            child: DefaultTextStyle.merge(
              style: theme.textTheme.bodyMedium,
              textAlign: TextAlign.end,
              child: value,
            ),
          ),
        ],
      ),
    );
  }
}

/// Dải thông tin trạng thái ở đầu danh sách buổi học.
class _StatusNote extends StatelessWidget {
  const new({required this.booking, required this.isStudent});

  final Booking booking;
  final bool isStudent;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final b = booking;
    String? reason;
    final text = switch (b.status) {
      BookingStatus.awaitingPayment =>
        isStudent
            ? l10n.detailAwaitingPaymentInfo
            : l10n.detailAwaitingPaymentInfoTutor,
      BookingStatus.pending =>
        isStudent ? l10n.detailPendingInfo : l10n.detailPendingInfoTutor,
      BookingStatus.rejected => () {
        reason = b.rejectionReason;
        return isStudent
            ? l10n.detailRejectedInfo
            : l10n.detailRejectedInfoTutor;
      }(),
      BookingStatus.expired => l10n.detailExpiredInfo,
      BookingStatus.cancelled => () {
        reason = b.cancelReason;
        final who = b.cancelledBy == 'Tutor'
            ? l10n.detailCancelledByTutor
            : (b.cancelledBy == 'Student' && isStudent
                  ? l10n.detailCancelledByStudent
                  : '');
        final at = b.cancelledAt == null
            ? ''
            : l10n.detailCancelledAt(formatDateTime(b.cancelledAt!));
        return '$who $at'.trim();
      }(),
      _ => null,
    };
    if (text == null || text.isEmpty) return const SizedBox.shrink();
    final theme = Theme.of(context);
    return Padding(
      padding: const EdgeInsets.only(bottom: AppSpacing.lg),
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: context.appColors.primarySoft,
          borderRadius: BorderRadius.circular(AppRadius.card),
        ),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.md),
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Icon(AppIcons.info, size: 20, color: theme.colorScheme.primary),
              const SizedBox(width: AppSpacing.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(text, style: theme.textTheme.bodyMedium),
                    if (reason != null && reason!.isNotEmpty)
                      Padding(
                        padding: const EdgeInsets.only(top: AppSpacing.xs),
                        // Nội dung người dùng: chữ thuần.
                        child: Text(
                          l10n.detailReason(reason!),
                          style: theme.textTheme.bodyMedium,
                        ),
                      ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _ReviewBlock extends StatelessWidget {
  const new({required this.booking});

  final Booking booking;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = theme.textTheme.bodyMedium?.copyWith(
      color: context.appColors.muted,
    );
    final b = booking;
    if (b.hasReview) return Text(l10n.detailReviewDone, style: muted);
    if (!canReview(b)) return Text(l10n.detailReviewLocked, style: muted);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(l10n.detailReviewHint, style: muted),
        const SizedBox(height: AppSpacing.md),
        FilledButton(
          onPressed: () =>
              showReviewSheet(context, bookingId: b.id, tutorName: b.tutorName),
          child: Text(l10n.bookingsReview),
        ),
      ],
    );
  }
}
