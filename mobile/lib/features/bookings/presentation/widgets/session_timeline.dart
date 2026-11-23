import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/domain/booking_rules.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/booking_labels.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/join_class_button.dart';
import 'package:tutorplatform/features/config/data/config_providers.dart';
import 'package:tutorplatform/features/config/data/public_config.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hành động theo buổi do màn hình cấp (gia sư: chốt buổi).
typedef SessionActionBuilder = Widget Function(BookingSession session);

/// Giờ buổi học theo giờ VN: `HH:mm - HH:mm, dd/MM/yyyy`.
String formatSlot(BookingSession s) =>
    '${formatTime(s.startsAt)} - ${formatTime(s.endsAt)}, '
    '${formatDate(s.startsAt)}';

/// Timeline dọc các buổi: chấm đặc = đã chốt, vòng = chưa học, buổi kế tiếp
/// viền `primary`. "Vào lớp" chỉ trong cửa sổ theo cấu hình; buổi đã chốt còn
/// trong 24 giờ có "Báo vấn đề" (chỉ học viên).
class SessionTimeline extends ConsumerWidget {
  const new({
    required this.booking,
    required this.now,
    required this.isStudent,
    required this.onDispute,
    this.sessionAction,
    super.key,
  });

  final Booking booking;
  final DateTime now;
  final bool isStudent;
  final void Function(BookingSession session) onDispute;
  final SessionActionBuilder? sessionAction;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final policy = ref.watch(policyProvider);
    final sessions = [...booking.sessions]
      ..sort((a, b) => a.startsAt.compareTo(b.startsAt));
    final nextId = nextSessionId(booking, now);
    return Semantics(
      container: true,
      child: Column(
        children: [
          for (var i = 0; i < sessions.length; i++)
            _SessionRow(
              booking: booking,
              session: sessions[i],
              phase: sessionPhase(sessions[i], nextId, now),
              now: now,
              policy: policy,
              isStudent: isStudent,
              last: i == sessions.length - 1,
              onDispute: onDispute,
              sessionAction: sessionAction,
            ),
        ],
      ),
    );
  }
}

class _SessionRow extends StatelessWidget {
  const new({
    required this.booking,
    required this.session,
    required this.policy,
    required this.phase,
    required this.now,
    required this.isStudent,
    required this.last,
    required this.onDispute,
    required this.sessionAction,
  });

  final Booking booking;
  final BookingSession session;
  final SessionPhase phase;
  final DateTime now;
  final PublicConfig policy;
  final bool isStudent;
  final bool last;
  final void Function(BookingSession session) onDispute;
  final SessionActionBuilder? sessionAction;

  String _statusText(AppStrings l10n) => switch (phase) {
    SessionPhase.upcoming => l10n.sessionStatusUpcoming,
    SessionPhase.live => l10n.sessionStatusLive,
    SessionPhase.scheduled => l10n.sessionStatusScheduled,
    SessionPhase.awaitingClose => l10n.sessionStatusAwaitingClose,
    SessionPhase.done => l10n.sessionStatusLabel(session.status),
  };

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    final l10n = context.l10n;
    final s = session;
    final done = phase == SessionPhase.done;
    final highlight =
        phase == SessionPhase.upcoming || phase == SessionPhase.live;
    final dotFill = done
        ? (s.status == SessionStatus.completed ? colors.success : colors.muted)
        : highlight
        ? colors.primarySoft
        : theme.colorScheme.surface;
    final dotBorder = done
        ? dotFill
        : highlight
        ? theme.colorScheme.primary
        : theme.colorScheme.outline;
    final joinable = canJoin(booking, s, now, policy);
    final opensSoon = !joinable && joinOpensSoon(booking, s, now, policy);
    final canReport = isStudent && canDispute(s, now);
    final cancelled = s.status == SessionStatus.cancelled;

    return IntrinsicHeight(
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          SizedBox(
            width: 24,
            child: Column(
              children: [
                const SizedBox(height: 6),
                Container(
                  width: 15,
                  height: 15,
                  decoration: BoxDecoration(
                    color: dotFill,
                    shape: BoxShape.circle,
                    border: Border.all(color: dotBorder, width: 2),
                  ),
                ),
                if (!last)
                  Expanded(
                    child: Container(
                      width: 1,
                      color: theme.colorScheme.outline,
                    ),
                  ),
              ],
            ),
          ),
          Expanded(
            child: Padding(
              padding: EdgeInsets.only(bottom: last ? 0 : AppSpacing.xl),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    formatSlot(s),
                    style: theme.textTheme.titleSmall?.copyWith(
                      decoration: cancelled ? TextDecoration.lineThrough : null,
                      color: cancelled ? colors.muted : null,
                      fontFeatures: const [FontFeature.tabularFigures()],
                    ),
                  ),
                  const SizedBox(height: AppSpacing.xs),
                  Wrap(
                    spacing: AppSpacing.xs,
                    children: [
                      Text(
                        [
                          _statusText(l10n),
                          if (s.payoutStatus != PayoutStatus.unpaid)
                            l10n.payoutLabel(s.payoutStatus),
                        ].join(' · '),
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: colors.muted,
                        ),
                      ),
                      Money(
                        isStudent ? s.amount - s.discountAmount : s.amount,
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: colors.muted,
                        ),
                      ),
                    ],
                  ),
                  if (s.payoutStatus == PayoutStatus.disputed)
                    Padding(
                      padding: const EdgeInsets.only(top: AppSpacing.xs),
                      child: Row(
                        children: [
                          Icon(
                            AppIcons.warningCircle,
                            size: 16,
                            color: theme.colorScheme.error,
                          ),
                          const SizedBox(width: AppSpacing.xs),
                          Expanded(
                            child: Text(
                              l10n.detailDisputeOpen,
                              style: theme.textTheme.bodySmall,
                            ),
                          ),
                        ],
                      ),
                    ),
                  if (sessionAction != null) sessionAction!(s),
                  if (canReport)
                    Padding(
                      padding: const EdgeInsets.only(top: AppSpacing.xs),
                      child: Wrap(
                        crossAxisAlignment: WrapCrossAlignment.center,
                        spacing: AppSpacing.sm,
                        children: [
                          TextButton(
                            style: TextButton.styleFrom(
                              padding: EdgeInsets.zero,
                              minimumSize: const Size(0, 48),
                              alignment: Alignment.centerLeft,
                            ),
                            onPressed: () => onDispute(s),
                            child: Text(l10n.detailReportIssue),
                          ),
                          Text(
                            l10n.detailDisputeUntil(
                              formatDateTime(s.releaseAfter!),
                            ),
                            style: theme.textTheme.bodySmall?.copyWith(
                              color: colors.muted,
                            ),
                          ),
                        ],
                      ),
                    ),
                  if (joinable)
                    Padding(
                      padding: const EdgeInsets.only(top: AppSpacing.sm),
                      child: JoinClassButton(sessionId: s.id),
                    )
                  else if (opensSoon)
                    Padding(
                      padding: const EdgeInsets.only(top: AppSpacing.xs),
                      child: Text(
                        l10n.bookingsJoinOpensAt(
                          formatTime(joinWindow(s, policy).from),
                        ),
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: colors.muted,
                        ),
                      ),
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
