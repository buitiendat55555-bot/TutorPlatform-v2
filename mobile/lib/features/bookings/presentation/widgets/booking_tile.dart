import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';
import 'package:tutorplatform/features/bookings/domain/booking_rules.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/booking_labels.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/date_tile.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/join_class_button.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Buổi dài nhất 180 phút: danh sách chỉ có giờ bắt đầu, không có giờ kết thúc.
const Duration _maxSession = Duration(minutes: 180);

/// Một dòng lịch học: ô ngày | môn, người dạy, giờ | trạng thái + hành động.
/// Chạm cả thẻ để mở chi tiết.
class BookingTile extends StatelessWidget {
  const new({
    required this.booking,
    required this.now,
    this.action,
    this.forTutor = false,
    super.key,
  });

  final BookingSummary booking;
  final DateTime now;

  /// Hành động phụ (thanh toán, viết đánh giá...).
  final Widget? action;

  /// Người xem là gia sư: đối tác là học viên.
  final bool forTutor;

  @override
  Widget build(BuildContext context) {
    final b = booking;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final l10n = context.l10n;
    final next = b.nextSessionStartsAt;
    final online =
        b.status == BookingStatus.confirmed && b.mode == BookingMode.online;
    final inWindow =
        online &&
        next != null &&
        !now.isBefore(next.subtract(joinBefore)) &&
        !now.isAfter(next.add(_maxSession + joinAfter));
    final opensAt = next?.subtract(joinBefore);
    final opensSoon =
        online &&
        opensAt != null &&
        !inWindow &&
        opensAt.isAfter(now) &&
        opensAt.difference(now) < freeCancelWindow;

    final meta = [
      if (next == null) l10n.bookingsNoNextSession else formatTime(next),
      l10n.bookingModeLabel(b.mode),
      if (b.type == BookingType.recurring)
        l10n.bookingsRecurringCount(b.sessionCount)
      else
        l10n.bookingsSessionCount(b.sessionCount),
    ].join(' · ');

    return Card(
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () => context.push('/bookings/${b.id}'),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              DateTile(time: next ?? b.createdAt, muted: next == null),
              const SizedBox(width: AppSpacing.lg),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      l10n.bookingsSubjectGrade(
                        b.subjectName,
                        b.gradeLevelName,
                      ),
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: theme.textTheme.titleMedium,
                    ),
                    Text(
                      forTutor
                          ? l10n.bookingsWithStudent(b.counterpartName)
                          : l10n.bookingsWithTutor(b.counterpartName),
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: theme.textTheme.bodyMedium?.copyWith(color: muted),
                    ),
                    const SizedBox(height: AppSpacing.xs),
                    Text(
                      meta,
                      style: theme.textTheme.bodySmall?.copyWith(color: muted),
                    ),
                    const SizedBox(height: AppSpacing.sm),
                    Wrap(
                      spacing: AppSpacing.md,
                      runSpacing: AppSpacing.sm,
                      crossAxisAlignment: WrapCrossAlignment.center,
                      children: [
                        StatusBadge(
                          label: l10n.bookingStatusLabel(b.status),
                          tone: bookingTone(b.status),
                        ),
                        Money(b.totalAmount, style: theme.textTheme.labelLarge),
                      ],
                    ),
                    if (inWindow || opensSoon || action != null) ...[
                      const SizedBox(height: AppSpacing.md),
                      if (inWindow) ListJoinButton(bookingId: b.id),
                      if (opensSoon)
                        Text(
                          l10n.bookingsJoinOpensAt(formatTime(opensAt)),
                          style: theme.textTheme.bodySmall?.copyWith(
                            color: muted,
                          ),
                        ),
                      ?action,
                    ],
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
