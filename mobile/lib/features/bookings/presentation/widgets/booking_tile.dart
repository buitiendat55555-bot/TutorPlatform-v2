import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/auth_avatar.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';
import 'package:tutorplatform/features/bookings/domain/booking_rules.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/booking_labels.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/date_tile.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/join_class_button.dart';
import 'package:tutorplatform/features/config/data/config_providers.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Một dòng lịch học: ô ngày | môn, người dạy, giờ | trạng thái + hành động.
/// Chạm cả thẻ để mở chi tiết.
class BookingTile extends ConsumerWidget {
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
  Widget build(BuildContext context, WidgetRef ref) {
    final policy = ref.watch(policyProvider);
    final b = booking;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final l10n = context.l10n;
    final next = b.nextSessionStartsAt;
    final online =
        b.status == BookingStatus.confirmed && b.mode == BookingMode.online;
    // Giờ kết thúc buổi kế tiếp do API trả (`nextSessionEndsAt`).
    final end = b.nextSessionEndsAt;
    final inWindow =
        online &&
        next != null &&
        end != null &&
        !now.isBefore(next.subtract(policy.joinBefore)) &&
        !now.isAfter(end.add(policy.joinAfter));
    final opensAt = next?.subtract(policy.joinBefore);
    final opensSoon =
        online &&
        opensAt != null &&
        !inWindow &&
        opensAt.isAfter(now) &&
        opensAt.difference(now) < joinSoonWindow;

    final meta = [
      if (next == null) l10n.bookingsNoNextSession else formatTime(next),
      l10n.bookingModeLabel(b.mode),
      if (b.type == BookingType.recurring)
        l10n.bookingsRecurringCount(b.sessionCount)
      // 0 = máy chủ chưa gửi số buổi: không hiện "0 buổi".
      else if (b.sessionCount > 0)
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
                    Row(
                      children: [
                        AuthAvatar(
                          size: 24,
                          imageUrl: b.counterpartAvatarUrl,
                          semanticLabel: b.counterpartName,
                        ),
                        const SizedBox(width: AppSpacing.sm),
                        Expanded(
                          child: Text(
                            forTutor
                                ? l10n.bookingsWithStudent(b.counterpartName)
                                : l10n.bookingsWithTutor(b.counterpartName),
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: theme.textTheme.bodyMedium?.copyWith(
                              color: muted,
                            ),
                          ),
                        ),
                      ],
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
                        Money(
                          forTutor ? b.totalAmount : b.payableAmount,
                          style: theme.textTheme.labelLarge,
                        ),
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
