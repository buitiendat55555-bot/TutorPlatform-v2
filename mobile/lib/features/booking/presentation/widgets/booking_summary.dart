import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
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
    this.discount = 0,
    this.couponCode,
    super.key,
  });

  final String tutorName;
  final String? subjectLine;
  final BookingMode? mode;
  final List<DateTime> starts;
  final int durationMinutes;
  final int hourlyRate;

  /// Giảm giá (VND) đã áp; > 0 thì hiện dòng giảm và "Phải trả".
  final int discount;
  final String? couponCode;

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
    // Đợt 11: "vé học" — phần trên là buổi học, đường xé răng cưa, phần dưới
    // là tiền (khớp tinh thần nhận diện Vở ô li: đồ vật giấy quen thuộc).
    return PaperCard(
      tone: PaperTone.raised,
      padding: EdgeInsets.zero,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(
              AppSpacing.lg,
              AppSpacing.lg,
              AppSpacing.lg,
              AppSpacing.sm,
            ),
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
              ],
            ),
          ),
          const TicketPerforation(),
          Padding(
            padding: const EdgeInsets.fromLTRB(
              AppSpacing.lg,
              AppSpacing.sm,
              AppSpacing.lg,
              AppSpacing.lg,
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  l10n.bookHourlyRate(formatVnd(hourlyRate)),
                  style: theme.textTheme.bodySmall?.copyWith(color: muted),
                ),
                const SizedBox(height: AppSpacing.xs),
                if (discount > 0) ...[
                  _MoneyRow(label: l10n.bookTuition, amount: total),
                  const SizedBox(height: AppSpacing.xs),
                  _MoneyRow(
                    label: couponCode == null
                        ? l10n.bookDiscount
                        : l10n.bookDiscountLine(couponCode!),
                    amount: -discount,
                    color: context.appColors.success,
                  ),
                  const SizedBox(height: AppSpacing.sm),
                  _MoneyRow(
                    label: l10n.bookPayable,
                    amount: total - discount,
                    strong: true,
                  ),
                ] else
                  _MoneyRow(label: l10n.bookTotal, amount: total, strong: true),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

/// Đường xé của vé: hai khuyết bán nguyệt ở mép thẻ + nét đứt ở giữa.
class TicketPerforation extends StatelessWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return SizedBox(
      height: 24,
      child: CustomPaint(
        painter: _PerforationPainter(
          hole: theme.scaffoldBackgroundColor,
          line: theme.colorScheme.outline,
        ),
      ),
    );
  }
}

class _PerforationPainter extends CustomPainter {
  new({required this.hole, required this.line});

  final Color hole;
  final Color line;

  @override
  void paint(Canvas canvas, Size size) {
    const r = 11.0;
    final cy = size.height / 2;
    final fill = Paint()..color = hole;
    final stroke = Paint()
      ..color = line
      ..style = PaintingStyle.stroke
      ..strokeWidth = 1;
    // Tô cả hình tròn (nửa ngoài trùng màu nền), chỉ viền nửa nằm trong thẻ.
    for (final (cx, start) in [
      (0.0, -math.pi / 2),
      (size.width, math.pi / 2),
    ]) {
      final rect = Rect.fromCircle(center: Offset(cx, cy), radius: r);
      canvas
        ..drawCircle(rect.center, r + 1, fill)
        ..drawArc(rect, start, math.pi, false, stroke);
    }
    final dash = Paint()
      ..color = line
      ..strokeWidth = 1.4
      ..strokeCap = StrokeCap.round;
    for (var x = r + 8; x < size.width - r - 8; x += 10) {
      canvas.drawLine(Offset(x, cy), Offset(x + 4, cy), dash);
    }
  }

  @override
  bool shouldRepaint(_PerforationPainter old) =>
      old.hole != hole || old.line != line;
}

class _MoneyRow extends StatelessWidget {
  const new({
    required this.label,
    required this.amount,
    this.strong = false,
    this.color,
  });

  final String label;
  final int amount;
  final bool strong;
  final Color? color;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final style = (strong ? theme.textTheme.titleMedium : null)?.copyWith(
      color: color,
    );
    return Row(
      children: [
        Expanded(
          child: Text(
            label,
            style: theme.textTheme.bodyMedium?.copyWith(color: color),
          ),
        ),
        Text(
          formatVnd(amount),
          style: (style ?? theme.textTheme.bodyMedium)?.copyWith(
            color: color,
            fontFeatures: const [FontFeature.tabularFigures()],
          ),
        ),
      ],
    );
  }
}
