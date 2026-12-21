import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/haptics.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/bookings/presentation/bookings_controllers.dart';
import 'package:tutorplatform/features/tutor_home/presentation/widgets/reject_sheet.dart';
import 'package:tutorplatform/l10n/l10n.dart';

const ButtonStyle _compact = ButtonStyle(
  padding: WidgetStatePropertyAll(
    EdgeInsets.symmetric(horizontal: AppSpacing.sm, vertical: AppSpacing.md),
  ),
);

/// Cặp nút (Từ chối) [Xác nhận] cho một lịch chờ; dùng trên thẻ danh sách và
/// trong [ConfirmRejectBar].
class DecisionButtons extends ConsumerStatefulWidget {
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
  ConsumerState<DecisionButtons> createState() => _DecisionButtonsState();
}

class _DecisionButtonsState extends ConsumerState<DecisionButtons> {
  bool _busy = false;

  Future<void> _confirm() async {
    AppHaptics.important();
    final messenger = ScaffoldMessenger.of(context);
    final l10n = context.l10n;
    setState(() => _busy = true);
    try {
      await ref.read(bookingActionsProvider).confirm(widget.bookingId);
      messenger.showSnackBar(SnackBar(content: Text(l10n.tutorConfirmed)));
    } on Object catch (e) {
      messenger.showSnackBar(SnackBar(content: Text(errorMessage(e))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Row(
      children: [
        Expanded(
          child: OutlinedButton(
            style: _compact,
            onPressed: _busy
                ? null
                : () => showRejectSheet(
                    context,
                    bookingId: widget.bookingId,
                    studentName: widget.studentName,
                    amount: widget.amount,
                  ),
            child: Text(l10n.tutorReject),
          ),
        ),
        const SizedBox(width: AppSpacing.md),
        Expanded(
          child: FilledButton(
            style: _compact,
            onPressed: _busy ? null : _confirm,
            child: Text(_busy ? l10n.tutorConfirming : l10n.tutorConfirm),
          ),
        ),
      ],
    );
  }
}

/// Thanh hành động ở đầu trang chi tiết lịch (phía gia sư): "Học viên đã thanh
/// toán — Xác nhận / Từ chối".
class ConfirmRejectBar extends StatelessWidget {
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
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return Semantics(
      container: true,
      label: l10n.tutorPaidBar,
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: theme.colorScheme.surface,
          borderRadius: BorderRadius.circular(AppRadius.card),
          border: Border.all(color: context.appColors.warning),
        ),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(l10n.tutorPaidBar, style: theme.textTheme.bodyMedium),
              const SizedBox(height: AppSpacing.md),
              DecisionButtons(
                bookingId: bookingId,
                studentName: studentName,
                amount: amount,
              ),
            ],
          ),
        ),
      ),
    );
  }
}
