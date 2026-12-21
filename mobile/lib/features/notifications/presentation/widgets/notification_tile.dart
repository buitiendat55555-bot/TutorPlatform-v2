import 'package:flutter/material.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/l10n/l10n.dart';

IconData? _icon(NotificationType t) => switch (t) {
  NotificationType.badgeEarned => AppIcons.trophy,
  NotificationType.assignmentAssigned ||
  NotificationType.assignmentSubmitted ||
  NotificationType.assignmentGraded => AppIcons.clipboardText,
  NotificationType.lectureSummaryReady => AppIcons.sparkle,
  NotificationType.sessionReviewReady => AppIcons.cards,
  NotificationType.sessionReviewFailed => AppIcons.warningCircle,
  _ => null,
};

/// Một thông báo. Chưa đọc: chữ đậm + chấm nhấn (accent). Đã đọc: chữ thường.
class NotificationTile extends StatelessWidget {
  const new({
    required this.notification,
    required this.onTap,
    this.now,
    super.key,
  });

  final NotificationDto notification;

  /// Mốc "bây giờ" để tính giờ tương đối (test truyền giá trị cố định).
  final DateTime? now;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final n = notification;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final unread = !n.read;
    return Semantics(
      label: unread
          ? '${context.l10n.notificationsUnreadMark}: ${n.title}'
          : null,
      child: Material(
        // Chưa đọc: nền surface nổi nhẹ trên nền trang + chấm accent + chữ đậm.
        color: unread ? theme.colorScheme.surface : Colors.transparent,
        child: InkWell(
          onTap: onTap,
          child: Padding(
            padding: const EdgeInsets.symmetric(
              horizontal: AppSpacing.lg,
              vertical: AppSpacing.md,
            ),
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Padding(
                  padding: const EdgeInsets.only(top: 6, right: AppSpacing.md),
                  child: SizedBox(
                    width: 8,
                    height: 8,
                    child: unread
                        ? DecoratedBox(
                            decoration: BoxDecoration(
                              color: context.appColors.accent,
                              shape: BoxShape.circle,
                            ),
                          )
                        : null,
                  ),
                ),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      if (_icon(n.type) case final icon?)
                        Padding(
                          padding: const EdgeInsets.only(bottom: AppSpacing.xs),
                          child: Icon(
                            icon,
                            size: 20,
                            color: Theme.of(context).colorScheme.primary,
                          ),
                        ),
                      Text(
                        n.title,
                        style: theme.textTheme.titleSmall?.copyWith(
                          fontWeight: unread
                              ? FontWeight.w700
                              : FontWeight.w500,
                        ),
                      ),
                      const SizedBox(height: AppSpacing.xs),
                      Text(
                        n.body,
                        style: theme.textTheme.bodyMedium?.copyWith(
                          color: unread ? null : muted,
                        ),
                      ),
                      const SizedBox(height: AppSpacing.xs),
                      Text(
                        formatAgo(n.createdAt, context.l10n, now: now),
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: muted,
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
