import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/l10n/l10n.dart';

enum OutcomeTone { success, failed, waiting }

/// Màn kết quả cho một thao tác (thanh toán thành công / thất bại / chờ):
/// biểu tượng nét theo tông, tiêu đề serif, mô tả, mã giao dịch và hành động.
class OutcomeView extends StatelessWidget {
  const new({
    required this.tone,
    required this.title,
    required this.body,
    required this.actions,
    this.reference,
    super.key,
  });

  final OutcomeTone tone;
  final String title;
  final String body;
  final String? reference;
  final List<Widget> actions;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    final (icon, color) = switch (tone) {
      OutcomeTone.success => (AppIcons.checkCircle, colors.success),
      OutcomeTone.failed => (AppIcons.warningCircle, theme.colorScheme.error),
      OutcomeTone.waiting => (AppIcons.clock, colors.warning),
    };
    return Center(
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(AppSpacing.xl),
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 420),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Icon(icon, size: 48, color: color),
              const SizedBox(height: AppSpacing.lg),
              Text(title, style: theme.textTheme.headlineSmall),
              const SizedBox(height: AppSpacing.sm),
              Text(
                body,
                style: theme.textTheme.bodyLarge?.copyWith(color: colors.muted),
              ),
              if (reference != null) ...[
                const SizedBox(height: AppSpacing.lg),
                Text(
                  context.l10n.outcomeReference(reference!),
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: colors.muted,
                  ),
                ),
              ],
              const SizedBox(height: AppSpacing.xl),
              for (final action in actions) ...[
                SizedBox(width: double.infinity, child: action),
                const SizedBox(height: AppSpacing.sm),
              ],
            ],
          ),
        ),
      ),
    );
  }
}
