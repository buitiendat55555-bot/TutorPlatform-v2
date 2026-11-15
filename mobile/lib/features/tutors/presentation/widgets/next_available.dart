import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// "Trống hôm nay 19:00" từ `nextAvailableAt` (giờ VN). Không có mốc (null)
/// thì không vẽ gì: không bịa dữ liệu.
class NextAvailable extends ConsumerWidget {
  const new({required this.at, super.key});

  final DateTime? at;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final value = at;
    if (value == null) return const SizedBox.shrink();
    final theme = Theme.of(context);
    final color = context.appColors.success;
    final text = formatNextAvailable(
      value,
      context.l10n,
      now: ref.watch(nowProvider)(),
    );
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(AppIcons.clock, size: 16, color: color),
        const SizedBox(width: AppSpacing.xs),
        Flexible(
          child: Text(
            text,
            maxLines: 1,
            overflow: TextOverflow.ellipsis,
            style: theme.textTheme.bodySmall?.copyWith(
              color: color,
              fontWeight: FontWeight.w600,
            ),
          ),
        ),
      ],
    );
  }
}
