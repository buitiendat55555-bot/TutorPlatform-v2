import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Thẻ chọn một trong hai vai trò khi đăng ký. Chọn = viền `primary` đậm, nền
/// `primarySoft` và dấu tích (không chỉ dựa vào màu).
class RoleCard extends StatelessWidget {
  const new({
    required this.title,
    required this.body,
    required this.selected,
    required this.onTap,
    super.key,
  });

  final String title;
  final String body;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    return Semantics(
      button: true,
      selected: selected,
      inMutuallyExclusiveGroup: true,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(AppRadius.card),
        child: Container(
          constraints: const BoxConstraints(minHeight: 64),
          padding: const EdgeInsets.all(AppSpacing.lg),
          decoration: BoxDecoration(
            color: selected ? context.appColors.primarySoft : scheme.surface,
            borderRadius: BorderRadius.circular(AppRadius.card),
            border: Border.all(
              color: selected ? scheme.primary : scheme.outline,
              width: selected ? 2 : 1,
            ),
          ),
          child: Row(
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(title, style: theme.textTheme.titleSmall),
                    const SizedBox(height: AppSpacing.xs),
                    Text(
                      body,
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: context.appColors.muted,
                      ),
                    ),
                  ],
                ),
              ),
              if (selected)
                Icon(AppIcons.checkCircle, color: scheme.primary, size: 24),
            ],
          ),
        ),
      ),
    );
  }
}
