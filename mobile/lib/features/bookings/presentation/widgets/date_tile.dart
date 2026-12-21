import 'package:flutter/material.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Ô ngày kiểu "lịch bloc" xé ngày (Đợt 11): dải màu trên ghi thứ (Chủ nhật
/// màu đỏ như lịch treo tường Việt Nam), số ngày to đậm, tháng bên dưới, hai
/// khoen gáy lịch. Chữ ký thị giác của Lịch học. [time] rỗng ⇒ ô gạch ngang.
class DateTile extends StatelessWidget {
  const new({required this.time, this.muted = false, super.key});

  final DateTime? time;
  final bool muted;

  static const double _width = 58;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final colors = context.appColors;
    final radius = BorderRadius.circular(AppRadius.control);
    final t = time;
    if (t == null) {
      return Container(
        width: _width,
        height: 72,
        alignment: Alignment.center,
        decoration: BoxDecoration(
          color: colors.surfaceAlt,
          borderRadius: radius,
        ),
        child: Text('—', style: TextStyle(color: colors.muted)),
      );
    }
    final vn = toVn(t);
    final l10n = context.l10n;
    final sunday = vn.weekday == DateTime.sunday;
    final band = muted
        ? colors.muted
        : sunday
        ? scheme.error
        : scheme.primary;
    final onBand = muted || !sunday ? scheme.onPrimary : scheme.onError;
    return Semantics(
      label: formatDate(t),
      excludeSemantics: true,
      child: SizedBox(
        width: _width,
        child: Stack(
          clipBehavior: Clip.none,
          children: [
            DecoratedBox(
              decoration: BoxDecoration(
                color: scheme.surface,
                borderRadius: radius,
                border: Border.all(color: scheme.outline),
              ),
              child: ClipRRect(
                borderRadius: radius,
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    ColoredBox(
                      color: band,
                      child: Padding(
                        padding: const EdgeInsets.only(top: 6, bottom: 2),
                        child: Text(
                          l10n.dayShort(vn.weekday % 7),
                          textAlign: TextAlign.center,
                          style: theme.textTheme.labelSmall?.copyWith(
                            color: muted ? scheme.surface : onBand,
                          ),
                        ),
                      ),
                    ),
                    Padding(
                      padding: const EdgeInsets.only(top: 2, bottom: 6),
                      child: Column(
                        children: [
                          Text(
                            '${vn.day}',
                            style: theme.textTheme.headlineSmall?.copyWith(
                              color: muted ? colors.muted : scheme.onSurface,
                              height: 1.1,
                              fontFeatures: AppTypography.tabular,
                            ),
                          ),
                          Text(
                            l10n.bookingsMonthShort(vn.month),
                            style: theme.textTheme.labelSmall?.copyWith(
                              color: colors.muted,
                            ),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ),
            // Hai khoen gáy lịch.
            for (final x in [14.0, _width - 20])
              Positioned(
                top: -3,
                left: x,
                child: Container(
                  width: 6,
                  height: 8,
                  decoration: BoxDecoration(
                    color: scheme.onSurface.withValues(alpha: 0.7),
                    borderRadius: BorderRadius.circular(3),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}
