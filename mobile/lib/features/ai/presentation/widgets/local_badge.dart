import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Nhãn "Chạy trên máy · không gửi dữ liệu ra ngoài": chữ 12px `muted` cùng
/// icon ổ đĩa, không tô nền.
class LocalBadge extends StatelessWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context) {
    final muted = context.appColors.muted;
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(AppIcons.hardDrives, size: 16, color: muted),
        const SizedBox(width: AppSpacing.xs + 2),
        Flexible(
          child: Text(
            context.l10n.aiLocalBadge,
            style: Theme.of(context).textTheme.bodySmall
                ?.copyWith(color: muted),
          ),
        ),
      ],
    );
  }
}
