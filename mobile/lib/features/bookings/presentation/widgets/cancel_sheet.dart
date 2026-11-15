import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/domain/booking_rules.dart';
import 'package:tutorplatform/features/bookings/presentation/bookings_controllers.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/sheet_frame.dart';
import 'package:tutorplatform/features/config/data/config_providers.dart';
import 'package:tutorplatform/l10n/l10n.dart';

const int cancelReasonMax = 1000;

/// Mở hộp thoại huỷ lịch; trả `true` khi đã huỷ. Hiện chính sách 24 giờ và
/// số tiền hoàn trước khi xác nhận.
Future<bool> showCancelSheet(BuildContext context, Booking booking) async {
  final done = await showModalBottomSheet<bool>(
    context: context,
    isScrollControlled: true,
    builder: (_) => CancelSheet(booking: booking),
  );
  return done ?? false;
}

class CancelSheet extends ConsumerStatefulWidget {
  const new({required this.booking, super.key});

  final Booking booking;

  @override
  ConsumerState<CancelSheet> createState() => _CancelSheetState();
}

class _CancelSheetState extends ConsumerState<CancelSheet> {
  final _reason = TextEditingController();
  late final CancelQuote _quote = cancelQuote(
    widget.booking,
    ref.read(nowProvider)().toUtc(),
  );
  bool _busy = false;
  Object? _error;
  String? _reasonError;

  @override
  void dispose() {
    _reason.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final text = _reason.text.trim();
    if (text.length > cancelReasonMax) {
      setState(() => _reasonError = context.l10n.cancelReasonTooLong);
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
      _reasonError = null;
    });
    try {
      await ref
          .read(bookingActionsProvider)
          .cancel(widget.booking.id, reason: text.isEmpty ? null : text);
      if (!mounted) return;
      final l10n = context.l10n;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(
            _quote.refund > 0
                ? l10n.cancelSuccessRefund(formatVnd(_quote.refund))
                : l10n.cancelSuccess,
          ),
        ),
      );
      Navigator.of(context).pop(true);
    } on Object catch (e) {
      if (!mounted) return;
      setState(() {
        _busy = false;
        _error = e;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final hours = ref.watch(policyProvider).freeCancellationHours.toString();
    final awaiting = widget.booking.status == BookingStatus.awaitingPayment;
    return SheetFrame(
      title: l10n.cancelTitle,
      description: l10n.cancelPolicy(hours),
      children: [
        if (_error != null) SheetError(errorMessage(_error!)),
        if (_quote.windowPassed) SheetError(l10n.cancelWindowPassed(hours)),
        DecoratedBox(
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(AppRadius.card),
            border: Border.all(color: theme.colorScheme.outline),
          ),
          child: Padding(
            padding: const EdgeInsets.all(AppSpacing.lg),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  l10n.cancelRefund,
                  style: theme.textTheme.bodySmall?.copyWith(color: muted),
                ),
                Money(
                  _quote.refund,
                  style: moneyDisplayStyle(theme.textTheme.headlineSmall),
                ),
                const SizedBox(height: AppSpacing.xs),
                Text(
                  awaiting
                      ? l10n.cancelRefundNone
                      : l10n.cancelSessionsCount(_quote.sessions),
                  style: theme.textTheme.bodySmall?.copyWith(color: muted),
                ),
              ],
            ),
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        TextField(
          controller: _reason,
          enabled: !_busy,
          minLines: 2,
          maxLines: 4,
          decoration: InputDecoration(
            labelText: l10n.cancelReasonLabel,
            hintText: l10n.cancelReasonHint,
            errorText: _reasonError,
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        FilledButton(
          style: dangerButtonStyle(context),
          onPressed: _quote.allowed && !_busy ? _submit : null,
          child: Text(_busy ? l10n.cancelSubmitting : l10n.cancelConfirm),
        ),
        const SizedBox(height: AppSpacing.sm),
        OutlinedButton(
          onPressed: _busy ? null : () => Navigator.of(context).pop(false),
          child: Text(l10n.cancelKeep),
        ),
      ],
    );
  }
}
