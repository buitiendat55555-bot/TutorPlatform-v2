import 'package:flutter/material.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Ô ngày kiểu "trang lịch" (thứ, số to bằng serif, tháng): chữ ký thị giác
/// của Lịch học. [time] rỗng ⇒ ô gạch ngang.
class DateTile extends StatelessWidget {
  const new({required this.time, this.muted = false, super.key});

  final DateTime? time;
  final bool muted;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    final border = BoxDecoration(
      borderRadius: BorderRadius.circular(AppRadius.control),
      border: Border.all(color: theme.colorScheme.outline),
    );
    final t = time;
    if (t == null) {
      return Container(
        width: 56,
        height: 68,
        alignment: Alignment.center,
        decoration: border,
        child: Text('—', style: TextStyle(color: colors.muted)),
      );
    }
    final vn = toVn(t);
    final l10n = context.l10n;
    final color = muted ? colors.muted : theme.colorScheme.onSurface;
    return Semantics(
      label: formatDate(t),
      excludeSemantics: true,
      child: Container(
        width: 56,
        padding: const EdgeInsets.symmetric(vertical: AppSpacing.sm),
        decoration: border,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(
              l10n.dayShort(vn.weekday % 7).toUpperCase(),
              style: theme.textTheme.labelSmall?.copyWith(color: colors.muted),
            ),
            Text(
              '${vn.day}',
              style: theme.textTheme.titleLarge?.copyWith(
                color: color,
                fontFeatures: const [FontFeature.tabularFigures()],
              ),
            ),
            Text(
              l10n.bookingsMonthShort(vn.month),
              style: theme.textTheme.labelSmall?.copyWith(color: colors.muted),
            ),
          ],
        ),
      ),
    );
  }
}
