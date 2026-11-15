import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/presentation/bookings_controllers.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/session_timeline.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/sheet_frame.dart';
import 'package:tutorplatform/features/config/data/config_providers.dart';
import 'package:tutorplatform/features/tutor_home/domain/tutor_rules.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Chốt buổi (gia sư): (Hoàn thành) (Học viên vắng) chỉ sau giờ kết thúc;
/// đang diễn ra thì hiện giờ chốt được. Hộp xác nhận vì không hoàn tác được.
class SessionActions extends StatelessWidget {
  const new({
    required this.booking,
    required this.session,
    required this.now,
    super.key,
  });

  final Booking booking;
  final BookingSession session;
  final DateTime now;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    if (canCloseSession(booking, session, now)) {
      return Padding(
        padding: const EdgeInsets.only(top: AppSpacing.sm),
        child: Wrap(
          spacing: AppSpacing.sm,
          runSpacing: AppSpacing.sm,
          children: [
            FilledButton(
              onPressed: () => showCloseSheet(
                context,
                booking: booking,
                session: session,
                noShow: false,
              ),
              child: Text(l10n.closeCompleted),
            ),
            OutlinedButton(
              onPressed: () => showCloseSheet(
                context,
                booking: booking,
                session: session,
                noShow: true,
              ),
              child: Text(l10n.closeNoShow),
            ),
          ],
        ),
      );
    }
    if (showCloseHint(booking, session, now)) {
      return Padding(
        padding: const EdgeInsets.only(top: AppSpacing.xs),
        child: Text(
          l10n.closeNotEnded(formatTime(session.endsAt)),
          style: Theme.of(context).textTheme.bodySmall
              ?.copyWith(color: context.appColors.muted),
        ),
      );
    }
    return const SizedBox.shrink();
  }
}

/// Dựng hành động chốt buổi cho [SessionTimeline.sessionAction].
SessionActionBuilder tutorSessionActions(Booking booking, DateTime now) =>
    (session) => SessionActions(booking: booking, session: session, now: now);

Future<bool> showCloseSheet(
  BuildContext context, {
  required Booking booking,
  required BookingSession session,
  required bool noShow,
}) async {
  final done = await showModalBottomSheet<bool>(
    context: context,
    isScrollControlled: true,
    builder: (_) =>
        CloseSheet(booking: booking, session: session, noShow: noShow),
  );
  return done ?? false;
}

class CloseSheet extends ConsumerStatefulWidget {
  const new({
    required this.booking,
    required this.session,
    required this.noShow,
    super.key,
  });

  final Booking booking;
  final BookingSession session;
  final bool noShow;

  @override
  ConsumerState<CloseSheet> createState() => _CloseSheetState();
}

class _CloseSheetState extends ConsumerState<CloseSheet> {
  bool _busy = false;
  Object? _error;

  Future<void> _submit() async {
    final l10n = context.l10n;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(bookingActionsProvider)
          .closeSession(
            widget.booking.id,
            widget.session.id,
            noShow: widget.noShow,
          );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(
            widget.noShow ? l10n.closeDoneNoShow : l10n.closeDoneCompleted,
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
    final s = widget.session;
    final hours = ref.watch(policyProvider).disputeWindowHours.toString();
    final when =
        '${formatTime(s.startsAt)} - ${formatTime(s.endsAt)}, '
        '${formatDate(s.startsAt)}';
    return SheetFrame(
      title: widget.noShow
          ? l10n.closeConfirmNoShowTitle
          : l10n.closeConfirmCompletedTitle,
      description: widget.noShow
          ? l10n.closeConfirmNoShowBody(when, hours)
          : l10n.closeConfirmBody(when, hours, formatVnd(s.amount)),
      children: [
        if (_error != null) SheetError(errorMessage(_error!)),
        FilledButton(
          onPressed: _busy ? null : _submit,
          child: Text(_busy ? l10n.closeSubmitting : l10n.closeSubmit),
        ),
        const SizedBox(height: AppSpacing.sm),
        OutlinedButton(
          onPressed: _busy ? null : () => Navigator.of(context).pop(false),
          child: Text(l10n.closeKeep),
        ),
      ],
    );
  }
}
