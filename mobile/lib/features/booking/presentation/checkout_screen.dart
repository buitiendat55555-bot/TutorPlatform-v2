import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/haptics.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/outcome_view.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/booking/data/booking_api.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/booking/presentation/checkout_controller.dart';
import 'package:tutorplatform/features/booking/presentation/widgets/booking_summary.dart';
import 'package:tutorplatform/features/booking/presentation/widgets/hold_countdown.dart';
import 'package:tutorplatform/features/config/data/config_providers.dart';
import 'package:tutorplatform/features/payments/presentation/payment_web_view_screen.dart';
import 'package:tutorplatform/features/wallet/data/wallet_api.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/bookings/:id/thanh-toan`: chọn ví hoặc VNPay, đếm ngược giữ chỗ (mốc `paymentExpiresAt`).
class CheckoutScreen extends ConsumerWidget {
  const new({required this.bookingId, super.key});

  final String bookingId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final booking = ref.watch(bookingDetailProvider(bookingId));
    return Scaffold(
      appBar: AppBar(title: Text(l10n.checkoutTitle)),
      body: SafeArea(
        child: booking.when(
          loading: () => const Padding(
            padding: EdgeInsets.all(AppSpacing.lg),
            child: Column(
              children: [
                Skeleton(height: 160),
                SizedBox(height: AppSpacing.lg),
                Skeleton(height: 72),
                SizedBox(height: AppSpacing.md),
                Skeleton(height: 72),
              ],
            ),
          ),
          error: (e, _) => AppException.from(e).status == 404
              ? EmptyState(
                  icon: AppIcons.calendarBlank,
                  title: errorMessage(e),
                  actionLabel: l10n.resultViewBookings,
                  onAction: () => context.go(AppRoutes.studentSchedule),
                )
              : ErrorState(
                  error: e,
                  onRetry: () =>
                      ref.invalidate(bookingDetailProvider(bookingId)),
                ),
          data: (b) => _CheckoutBody(booking: b),
        ),
      ),
    );
  }
}

class _CheckoutBody extends ConsumerStatefulWidget {
  const new({required this.booking});

  final Booking booking;

  @override
  ConsumerState<_CheckoutBody> createState() => _CheckoutBodyState();
}

class _CheckoutBodyState extends ConsumerState<_CheckoutBody> {
  late final DateTime _mountedAt = ref.read(nowProvider)().toUtc();

  Booking get _b => widget.booking;

  Future<void> _pay(CheckoutState state) async {
    AppHaptics.important();
    final controller = ref.read(checkoutProvider(_b.id).notifier);
    if (state.method == CheckoutMethod.wallet) {
      await controller.payWithWallet();
      if (ref.read(checkoutProvider(_b.id)).paidWithWallet) {
        unawaited(HapticFeedback.lightImpact());
      }
      return;
    }
    final url = await controller.startGateway();
    if (url != null && mounted) {
      await context.push(
        '/payments/gateway',
        extra: PaymentWebViewArgs(
          paymentUrl: url.paymentUrl,
          txnRef: url.txnRef,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final state = ref.watch(checkoutProvider(_b.id));
    final controller = ref.read(checkoutProvider(_b.id).notifier);
    final toBookings = OutlinedButton(
      onPressed: () => context.go(AppRoutes.studentSchedule),
      child: Text(l10n.resultViewBookings),
    );

    if (state.paidWithWallet) {
      return OutcomeView(
        tone: OutcomeTone.success,
        title: l10n.checkoutPaidWithWalletTitle,
        body: l10n.checkoutPaidWithWalletBody(formatVnd(_b.payableAmount)),
        actions: [
          FilledButton(
            onPressed: () => context.go('/bookings/${_b.id}'),
            child: Text(l10n.resultViewBooking),
          ),
          toBookings,
        ],
      );
    }

    final holdEnd =
        _b.paymentExpiresAt ??
        _b.createdAt.add(
          Duration(minutes: ref.watch(policyProvider).paymentTimeoutMinutes),
        );
    final expired =
        _b.status == BookingStatus.expired ||
        (_b.status == BookingStatus.awaitingPayment &&
            (state.expired || !holdEnd.isAfter(_mountedAt)));
    if (expired) {
      return OutcomeView(
        tone: OutcomeTone.waiting,
        title: l10n.checkoutExpiredTitle,
        body: l10n.checkoutExpiredBody,
        actions: [
          FilledButton(
            onPressed: () => context.go('/gia-su/${_b.tutorId}'),
            child: Text(l10n.checkoutRebook),
          ),
          toBookings,
        ],
      );
    }
    if (_b.status != BookingStatus.awaitingPayment) {
      final paid = const {
        BookingStatus.pending,
        BookingStatus.confirmed,
        BookingStatus.completed,
      }.contains(_b.status);
      return OutcomeView(
        tone: paid ? OutcomeTone.success : OutcomeTone.waiting,
        title: paid
            ? l10n.checkoutAlreadyPaidTitle
            : l10n.checkoutNotPayableTitle,
        body: paid ? l10n.checkoutAlreadyPaidBody : l10n.checkoutNotPayableBody,
        actions: [toBookings],
      );
    }

    final wallet = ref.watch(walletBalanceProvider);
    final available = wallet.value?.available;
    final walletEnough = available != null && available >= _b.payableAmount;
    final subject = '${_b.subjectName} · ${_b.gradeLevelName}';

    return Column(
      children: [
        Expanded(
          child: ListView(
            padding: const EdgeInsets.all(AppSpacing.lg),
            children: [
              HoldCountdown(
                expiresAt: holdEnd,
                onExpire: controller.markExpired,
              ),
              const SizedBox(height: AppSpacing.md),
              BookingSummary(
                tutorName: _b.tutorName,
                subjectLine: subject,
                mode: _b.mode,
                starts: [for (final s in _b.sessions) s.startsAt],
                durationMinutes: _b.sessions.isEmpty
                    ? 60
                    : _b.sessions.first.durationMinutes,
                hourlyRate: _b.hourlyRate,
                discount: _b.discountAmount,
                couponCode: _b.couponCode,
              ),
              const SizedBox(height: AppSpacing.xl),
              if (state.error != null || state.unsafeUrl) ...[
                _Notice(
                  message: state.unsafeUrl
                      ? l10n.checkoutUnsafeUrl
                      : errorMessage(state.error!),
                ),
                const SizedBox(height: AppSpacing.lg),
              ],
              Text(l10n.checkoutMethod, style: theme.textTheme.titleLarge),
              const SizedBox(height: AppSpacing.md),
              _MethodCard(
                icon: AppIcons.creditCard,
                title: l10n.checkoutVnpay,
                subtitle: l10n.checkoutVnpayHint,
                selected: state.method == CheckoutMethod.vnpay,
                onTap: () => controller.selectMethod(CheckoutMethod.vnpay),
              ),
              const SizedBox(height: AppSpacing.sm),
              _MethodCard(
                icon: AppIcons.wallet,
                title: available == null
                    ? l10n.checkoutWalletPlain
                    : l10n.checkoutWallet(formatVnd(available)),
                subtitle: wallet.hasError
                    ? l10n.checkoutWalletUnavailable
                    : available != null && !walletEnough
                    ? l10n.checkoutWalletInsufficient(
                        formatVnd(_b.payableAmount - available),
                      )
                    : l10n.checkoutWalletHint,
                selected: state.method == CheckoutMethod.wallet,
                enabled: walletEnough,
                onTap: () => controller.selectMethod(CheckoutMethod.wallet),
              ),
              const SizedBox(height: AppSpacing.lg),
              Text(
                l10n.checkoutPolicy(
                  ref.watch(policyProvider).freeCancellationHours.toString(),
                ),
                style: theme.textTheme.bodySmall?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
            ],
          ),
        ),
        DecoratedBox(
          decoration: BoxDecoration(
            border: Border(top: BorderSide(color: theme.colorScheme.outline)),
          ),
          child: Padding(
            padding: const EdgeInsets.all(AppSpacing.lg),
            child: SizedBox(
              width: double.infinity,
              child: FilledButton(
                onPressed: state.busy ? null : () => _pay(state),
                child: Text(
                  state.busy
                      ? l10n.checkoutPaying
                      : l10n.checkoutPay(formatVnd(_b.payableAmount)),
                ),
              ),
            ),
          ),
        ),
      ],
    );
  }
}

class _Notice extends StatelessWidget {
  const new({required this.message});

  final String message;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    return Semantics(
      liveRegion: true,
      child: Container(
        padding: const EdgeInsets.all(AppSpacing.md),
        decoration: BoxDecoration(
          color: scheme.surface,
          borderRadius: BorderRadius.circular(AppRadius.card),
          border: Border.all(color: scheme.error),
        ),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Icon(AppIcons.warningCircle, color: scheme.error, size: 20),
            const SizedBox(width: AppSpacing.sm),
            Expanded(child: Text(message)),
          ],
        ),
      ),
    );
  }
}

class _MethodCard extends StatelessWidget {
  const new({
    required this.icon,
    required this.title,
    required this.subtitle,
    required this.selected,
    required this.onTap,
    this.enabled = true,
  });

  final IconData icon;
  final String title;
  final String subtitle;
  final bool selected;
  final bool enabled;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final muted = context.appColors.muted;
    return Semantics(
      inMutuallyExclusiveGroup: true,
      checked: selected,
      enabled: enabled,
      button: true,
      child: InkWell(
        onTap: enabled ? onTap : null,
        borderRadius: BorderRadius.circular(AppRadius.card),
        child: Container(
          constraints: const BoxConstraints(minHeight: 72),
          padding: const EdgeInsets.all(AppSpacing.lg),
          decoration: BoxDecoration(
            color: selected ? context.appColors.primarySoft : scheme.surface,
            borderRadius: BorderRadius.circular(AppRadius.card),
            border: Border.all(
              color: selected ? scheme.primary : scheme.outline,
              width: selected ? 1.5 : 1,
            ),
          ),
          child: Row(
            children: [
              Icon(icon, color: enabled ? scheme.primary : muted),
              const SizedBox(width: AppSpacing.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      title,
                      style: theme.textTheme.titleSmall?.copyWith(
                        color: enabled ? null : muted,
                      ),
                    ),
                    Text(
                      subtitle,
                      style: theme.textTheme.bodySmall?.copyWith(color: muted),
                    ),
                  ],
                ),
              ),
              if (selected)
                Icon(AppIcons.checkCircle, color: scheme.primary, size: 22),
            ],
          ),
        ),
      ),
    );
  }
}
