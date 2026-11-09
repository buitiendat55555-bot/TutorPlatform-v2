import 'package:flutter/material.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/booking/domain/slot_grid.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `Thứ hai, 07/01 · 19:00–20:30` theo giờ VN.
String formatSlot(AppStrings l10n, DateTime start, int minutes) {
  final vn = toVn(start);
  final end = start.add(Duration(minutes: minutes));
  final day = formatDate(start).substring(0, 5);
  return '${l10n.dayLong(vnWeekday(start))}, $day'
      ' · ${formatTime(start)}–${formatTime(end)}'
      '${vn.day == toVn(end).day ? '' : ' (+1)'}';
}

/// `1`, `1,5`, `2`… giờ.
String formatHours(int minutes) {
  final hours = minutes / 60;
  return hours == hours.truncateToDouble()
      ? '${hours.toInt()}'
      : hours.toString().replaceAll('.', ',');
}

/// Thẻ tóm tắt lịch: gia sư, môn, hình thức, các buổi và tổng tiền.
class BookingSummary extends StatelessWidget {
  const new({
    required this.tutorName,
    required this.subjectLine,
    required this.mode,
    required this.starts,
    required this.durationMinutes,
    required this.hourlyRate,
    super.key,
  });

  final String tutorName;
  final String? subjectLine;
  final BookingMode? mode;
  final List<DateTime> starts;
  final int durationMinutes;
  final int hourlyRate;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final l10n = context.l10n;
    final total = bookingTotal(
      hourlyRate,
      durationMinutes,
      starts.isEmpty ? 1 : starts.length,
    );
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(tutorName, style: theme.textTheme.titleLarge),
            if (subjectLine != null || mode != null) ...[
              const SizedBox(height: AppSpacing.xs),
              Text(
                [
                  ?subjectLine,
                  if (mode == BookingMode.online) l10n.modeOnline,
                  if (mode == BookingMode.offline) l10n.modeOffline,
                ].join(' · '),
                style: theme.textTheme.bodyMedium?.copyWith(color: muted),
              ),
            ],
            const SizedBox(height: AppSpacing.md),
            Text(l10n.bookSessions, style: theme.textTheme.labelMedium),
            const SizedBox(height: AppSpacing.xs),
            if (starts.isEmpty)
              Text(
                l10n.bookNotChosen,
                style: theme.textTheme.bodyMedium?.copyWith(color: muted),
              )
            else
              for (final s in starts)
                Padding(
                  padding: const EdgeInsets.symmetric(vertical: 2),
                  child: Text(
                    formatSlot(l10n, s, durationMinutes),
                    style: theme.textTheme.bodyMedium?.copyWith(
                      fontFeatures: const [FontFeature.tabularFigures()],
                    ),
                  ),
                ),
            const Divider(height: AppSpacing.xl),
            Text(
              l10n.bookHourlyRate(formatVnd(hourlyRate)),
              style: theme.textTheme.bodySmall?.copyWith(color: muted),
            ),
            const SizedBox(height: AppSpacing.xs),
            Row(
              children: [
                Expanded(
                  child: Text(
                    l10n.bookTotal,
                    style: theme.textTheme.bodyMedium,
                  ),
                ),
                Money(total, style: theme.textTheme.titleMedium),
              ],
            ),
          ],
        ),
      ),
    );
  }
}
