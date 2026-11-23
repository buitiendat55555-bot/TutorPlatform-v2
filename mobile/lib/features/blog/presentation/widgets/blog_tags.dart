import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Chủ đề của bài: chip viền chỉ để đọc (không bấm), dùng ở thẻ và bài.
class BlogTagChips extends StatelessWidget {
  const new({required this.tags, required this.label, super.key});

  final List<String> tags;

  /// Nhãn trợ năng của cả nhóm ("Chủ đề").
  final String label;

  @override
  Widget build(BuildContext context) {
    if (tags.isEmpty) return const SizedBox.shrink();
    final theme = Theme.of(context);
    return Semantics(
      container: true,
      label: label,
      child: Wrap(
        spacing: AppSpacing.sm,
        runSpacing: AppSpacing.sm,
        children: [
          for (final tag in tags)
            Container(
              padding: const EdgeInsets.symmetric(
                horizontal: AppSpacing.md,
                vertical: AppSpacing.xs,
              ),
              decoration: BoxDecoration(
                borderRadius: BorderRadius.circular(AppRadius.control),
                border: Border.all(color: theme.colorScheme.outline),
              ),
              child: Text(
                tag,
                style: theme.textTheme.labelMedium?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
            ),
        ],
      ),
    );
  }
}
