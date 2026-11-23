import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/outcome_view.dart';
import 'package:tutorplatform/features/payments/data/dto/payment.dart';
import 'package:tutorplatform/features/payments/presentation/payment_poll_controller.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/payments/result?txnRef=`: kết quả thanh toán. Bỏ qua mọi `status` trên
/// URL (ai cũng sửa được); chỉ tin trạng thái giao dịch lấy từ API.
class PaymentResultScreen extends ConsumerWidget {
  const new({required this.txnRef, super.key});

  final String? txnRef;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    void toBookings() => context.go(AppRoutes.studentSchedule);

    final Widget body;
    if (txnRef == null || txnRef!.isEmpty) {
      body = OutcomeView(
        tone: OutcomeTone.waiting,
        title: l10n.resultInvalidTitle,
        body: l10n.resultInvalidBody,
        actions: [
          FilledButton(
            onPressed: toBookings,
            child: Text(l10n.resultViewBookings),
          ),
        ],
      );
    } else {
      final poll = ref.watch(paymentPollProvider(txnRef!));
      final payment = poll.payment;
      final expired =
          payment != null &&
          payment.isExpiredAt(ref.read(nowProvider)().toUtc());
      if (poll.error != null && payment == null) {
        body = ErrorState(
          error: poll.error!,
          onRetry: () =>
              ref.read(paymentPollProvider(txnRef!).notifier).retry(),
        );
      } else if (payment == null ||
          (payment.status == PaymentStatus.pending &&
              !poll.timedOut &&
              !expired)) {
        body = const _Waiting();
      } else {
        body = _outcome(
          context,
          payment,
          timedOut: poll.timedOut,
          expired: expired,
        );
      }
    }
    return Scaffold(
      appBar: AppBar(automaticallyImplyLeading: false),
      body: SafeArea(child: body),
    );
  }

  /// Thêm câu "Đã áp mã X, giảm Y." khi thanh toán có giảm giá.
  String _withCoupon(AppStrings l10n, String body, Payment p) {
    final code = p.couponCode;
    if (p.discountAmount <= 0 || code == null) return body;
    final note = l10n.resultCouponNote(code, formatVnd(p.discountAmount));
    return '$body $note';
  }

  Widget _outcome(
    BuildContext context,
    Payment p, {
    required bool timedOut,
    required bool expired,
  }) {
    final l10n = context.l10n;
    final toBookings = FilledButton(
      onPressed: () => context.go(AppRoutes.studentSchedule),
      child: Text(l10n.resultViewBookings),
    );
    final secondaryBookings = OutlinedButton(
      onPressed: () => context.go(AppRoutes.studentSchedule),
      child: Text(l10n.resultViewBookings),
    );
    final retry = FilledButton(
      onPressed: () => context.go('/bookings/${p.bookingId}/thanh-toan'),
      child: Text(l10n.resultRetry),
    );
    switch (p.status) {
      case PaymentStatus.succeeded:
        if (p.outcome == PaymentOutcome.creditedToWallet) {
          // Cổng thu tiền thành công nhưng lịch không còn nhận thanh toán:
          // tiền đã vào ví, không trỏ tới lịch như trường hợp thành công.
          return OutcomeView(
            tone: OutcomeTone.success,
            title: l10n.resultCreditedTitle,
            body: l10n.resultCreditedBody(formatVnd(p.amount)),
            reference: p.txnRef,
            actions: [
              FilledButton(
                // Có `tutorId` thì đặt lại thẳng với gia sư đó; API cũ không
                // trả thì về trang tìm gia sư.
                onPressed: () => context.go(
                  p.tutorId == null
                      ? AppRoutes.search
                      : '/dat-lich/${p.tutorId}',
                ),
                child: Text(l10n.resultRebook),
              ),
              OutlinedButton(
                onPressed: () => context.go(AppRoutes.wallet),
                child: Text(l10n.resultViewWallet),
              ),
            ],
          );
        }
        return OutcomeView(
          tone: OutcomeTone.success,
          title: l10n.resultSuccessTitle,
          body: _withCoupon(
            l10n,
            l10n.resultSuccessBody(formatVnd(p.amount)),
            p,
          ),
          reference: p.txnRef,
          actions: [
            FilledButton(
              onPressed: () => context.go('/bookings/${p.bookingId}'),
              child: Text(l10n.resultViewBooking),
            ),
            secondaryBookings,
          ],
        );
      case PaymentStatus.failed:
        final reason = l10n.paymentResponse(p.responseCode);
        return OutcomeView(
          tone: OutcomeTone.failed,
          title: l10n.resultFailedTitle,
          body: reason == null
              ? l10n.resultFailedBody
              : '$reason ${l10n.resultFailedBody}',
          reference: p.txnRef,
          actions: [retry, secondaryBookings],
        );
      case PaymentStatus.pending:
      case PaymentStatus.unknown:
        if (expired) {
          return OutcomeView(
            tone: OutcomeTone.waiting,
            title: l10n.resultExpiredTitle,
            body: l10n.resultExpiredBody,
            reference: p.txnRef,
            actions: [retry, secondaryBookings],
          );
        }
        return OutcomeView(
          tone: OutcomeTone.waiting,
          title: l10n.resultTimeoutTitle,
          body: l10n.resultTimeoutBody,
          reference: p.txnRef,
          actions: [toBookings],
        );
    }
  }
}

class _Waiting extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return Semantics(
      liveRegion: true,
      child: Center(
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.xl),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const SizedBox(
                width: 36,
                height: 36,
                child: CircularProgressIndicator(strokeWidth: 3),
              ),
              const SizedBox(height: AppSpacing.xl),
              Text(
                l10n.resultPendingTitle,
                style: theme.textTheme.headlineSmall,
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: AppSpacing.sm),
              Text(
                l10n.resultPendingBody,
                style: theme.textTheme.bodyLarge?.copyWith(
                  color: context.appColors.muted,
                ),
                textAlign: TextAlign.center,
              ),
            ],
          ),
        ),
      ),
    );
  }
}
