import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_status.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Dải dưới AppBar khi trợ giảng tắt/tạm nghỉ: nền `surface`, vạch trái
/// `warning`. Ô nhập bị khoá ở nơi dùng; lịch sử vẫn xem được.
class AiUnavailableBanner extends StatelessWidget {
  const new({required this.status, this.onRecheck, super.key});

  final AiStatus status;
  final VoidCallback? onRecheck;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    return Semantics(
      container: true,
      liveRegion: true,
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: theme.colorScheme.surface,
          border: Border(
            left: BorderSide(color: colors.warning, width: 2),
            bottom: BorderSide(color: theme.colorScheme.outline),
          ),
        ),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.md),
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Icon(AppIcons.plugsConnected, size: 20, color: colors.warning),
              const SizedBox(width: AppSpacing.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      l10n.aiBannerOffTitle,
                      style: theme.textTheme.titleSmall,
                    ),
                    const SizedBox(height: 2),
                    Text(
                      status.enabled
                          ? l10n.aiBannerOffBody
                          : l10n.aiBannerDisabled,
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: colors.muted,
                      ),
                    ),
                    if (onRecheck != null && status.enabled)
                      TextButton(
                        onPressed: onRecheck,
                        style: TextButton.styleFrom(
                          minimumSize: const Size(48, 48),
                          padding: EdgeInsets.zero,
                        ),
                        child: Text(l10n.aiRecheck),
                      ),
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
