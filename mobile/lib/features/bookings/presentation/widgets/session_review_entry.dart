import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/session_timeline.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Buổi 1-1 trực tuyến đã hết giờ (không huỷ) ⇒ học viên tạo được bài ôn từ
/// lời giảng của buổi (Đợt 7). Có lời giảng hay không do máy chủ kiểm.
bool canReviewSession(Booking booking, BookingSession session, DateTime now) =>
    booking.mode == BookingMode.online &&
    session.status != SessionStatus.cancelled &&
    !now.isBefore(session.endsAt);

/// Nút "Tạo bài ôn từ buổi này" dưới từng buổi ([SessionTimeline]).
SessionActionBuilder studentSessionActions(Booking booking, DateTime now) =>
    (session) => canReviewSession(booking, session, now)
    ? SessionReviewEntry(
        sessionId: session.id,
        title: '${booking.subjectName} · ${formatDate(session.startsAt)}',
      )
    : const SizedBox.shrink();

class SessionReviewEntry extends StatelessWidget {
  const new({required this.sessionId, required this.title, super.key});

  final String sessionId;
  final String title;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.only(top: AppSpacing.xs),
    child: Align(
      alignment: Alignment.centerLeft,
      child: TextButton.icon(
        style: TextButton.styleFrom(
          padding: EdgeInsets.zero,
          minimumSize: const Size(0, 48),
        ),
        onPressed: () =>
            context.push(AppRoutes.sessionReviewOf(sessionId, title: title)),
        icon: const Icon(AppIcons.sparkle, size: 18),
        label: Text(context.l10n.lessonReviewEntry),
      ),
    ),
  );
}
