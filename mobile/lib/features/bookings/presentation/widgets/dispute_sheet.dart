import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/presentation/bookings_controllers.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/sheet_frame.dart';
import 'package:tutorplatform/features/config/data/config_providers.dart';
import 'package:tutorplatform/l10n/l10n.dart';

const int disputeReasonMax = 2000;

/// Mở hộp thoại khiếu nại một buổi; trả `true` khi đã gửi.
Future<bool> showDisputeSheet(
  BuildContext context, {
  required String bookingId,
  required BookingSession session,
}) async {
  final done = await showModalBottomSheet<bool>(
    context: context,
    isScrollControlled: true,
    builder: (_) => DisputeSheet(bookingId: bookingId, session: session),
  );
  return done ?? false;
}

class DisputeSheet extends ConsumerStatefulWidget {
  const new({required this.bookingId, required this.session, super.key});

  final String bookingId;
  final BookingSession session;

  @override
  ConsumerState<DisputeSheet> createState() => _DisputeSheetState();
}

class _DisputeSheetState extends ConsumerState<DisputeSheet> {
  final _reason = TextEditingController();
  bool _busy = false;
  Object? _error;
  String? _reasonError;

  @override
  void dispose() {
    _reason.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final l10n = context.l10n;
    final text = _reason.text.trim();
    setState(() {
      _error = null;
      _reasonError = text.isEmpty
          ? l10n.disputeReasonRequired
          : text.length > disputeReasonMax
          ? l10n.disputeReasonTooLong
          : null;
    });
    if (_reasonError != null) return;
    setState(() => _busy = true);
    try {
      await ref
          .read(bookingActionsProvider)
          .dispute(
            widget.bookingId,
            sessionId: widget.session.id,
            reason: text,
          );
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(l10n.disputeSuccess)));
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
    final when = formatDateTime(widget.session.startsAt);
    return SheetFrame(
      title: l10n.disputeTitle,
      description: l10n.disputeDescription(
        when,
        ref.watch(policyProvider).disputeWindowHours.toString(),
      ),
      children: [
        if (_error != null) SheetError(errorMessage(_error!)),
        TextField(
          controller: _reason,
          enabled: !_busy,
          minLines: 3,
          maxLines: 5,
          decoration: InputDecoration(
            labelText: l10n.disputeReasonLabel,
            hintText: l10n.disputeReasonHint,
            errorText: _reasonError,
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        FilledButton(
          style: dangerButtonStyle(context),
          onPressed: _busy ? null : _submit,
          child: Text(_busy ? l10n.disputeSubmitting : l10n.disputeSubmit),
        ),
        const SizedBox(height: AppSpacing.sm),
        OutlinedButton(
          onPressed: _busy ? null : () => Navigator.of(context).pop(false),
          child: Text(l10n.commonCancel),
        ),
      ],
    );
  }
}
