import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/features/bookings/presentation/bookings_controllers.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/sheet_frame.dart';
import 'package:tutorplatform/l10n/l10n.dart';

const int rejectReasonMax = 1000;

/// Hộp thoại từ chối lịch chờ; trả `true` khi đã từ chối. Lý do bắt buộc
/// (gửi kèm thông báo cho học viên).
Future<bool> showRejectSheet(
  BuildContext context, {
  required String bookingId,
  required String studentName,
  required int amount,
}) async {
  final done = await showModalBottomSheet<bool>(
    context: context,
    isScrollControlled: true,
    builder: (_) => RejectSheet(
      bookingId: bookingId,
      studentName: studentName,
      amount: amount,
    ),
  );
  return done ?? false;
}

class RejectSheet extends ConsumerStatefulWidget {
  const new({
    required this.bookingId,
    required this.studentName,
    required this.amount,
    super.key,
  });

  final String bookingId;
  final String studentName;
  final int amount;

  @override
  ConsumerState<RejectSheet> createState() => _RejectSheetState();
}

class _RejectSheetState extends ConsumerState<RejectSheet> {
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
    if (text.isEmpty) {
      setState(() => _reasonError = l10n.rejectReasonRequired);
      return;
    }
    if (text.length > rejectReasonMax) {
      setState(() => _reasonError = l10n.rejectReasonTooLong);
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
          .reject(widget.bookingId, reason: text);
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(l10n.rejectDone)));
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
    return SheetFrame(
      title: l10n.rejectTitle,
      description: l10n.rejectBody(
        formatVnd(widget.amount),
        widget.studentName,
      ),
      children: [
        if (_error != null) SheetError(errorMessage(_error!)),
        TextField(
          controller: _reason,
          enabled: !_busy,
          minLines: 3,
          maxLines: 5,
          decoration: InputDecoration(
            labelText: l10n.rejectReasonLabel,
            hintText: l10n.rejectReasonHint,
            errorText: _reasonError,
          ),
        ),
        const SizedBox(height: 24),
        FilledButton(
          style: dangerButtonStyle(context),
          onPressed: _busy ? null : _submit,
          child: Text(_busy ? l10n.rejectSubmitting : l10n.rejectSubmit),
        ),
        const SizedBox(height: 8),
        OutlinedButton(
          onPressed: _busy ? null : () => Navigator.of(context).pop(false),
          child: Text(l10n.rejectKeep),
        ),
      ],
    );
  }
}
