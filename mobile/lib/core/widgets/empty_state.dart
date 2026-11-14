import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Trạng thái rỗng: biểu tượng nét đơn sắc theo `primary`, tiêu đề, mô tả và
/// tối đa một hành động. Căn giữa (chỉ trạng thái rỗng mới căn giữa).
class EmptyState extends StatelessWidget {
  const new({
    required this.icon,
    required this.title,
    this.message,
    this.actionLabel,
    this.onAction,
    this.isError = false,
    super.key,
  });

  final IconData icon;
  final String title;
  final String? message;
  final String? actionLabel;
  final VoidCallback? onAction;

  /// Trạng thái lỗi: biểu tượng và đĩa nền theo tông `danger` thay vì
  /// `primary`, để lỗi không trông như trạng thái rỗng.
  final bool isError;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tone = isError ? theme.colorScheme.error : theme.colorScheme.primary;
    // Cuộn được khi bị đặt trong ô cao cố định (vd. khối gia sư nổi bật
    // 320px) với chữ phóng to, thay vì tràn.
    return Center(
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(AppSpacing.xl),
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 360),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              // Minh hoạ nét đơn sắc: icon Phosphor regular trên đĩa
              // `primarySoft` (một chỗ duy nhất trên màn, không lặp cho
              // từng mục).
              Container(
                width: 80,
                height: 80,
                alignment: Alignment.center,
                decoration: BoxDecoration(
                  color: isError
                      ? tone.withValues(alpha: 0.12)
                      : context.appColors.primarySoft,
                  shape: BoxShape.circle,
                ),
                child: Icon(icon, size: 40, color: tone),
              ),
              const SizedBox(height: AppSpacing.lg),
              Text(
                title,
                style: theme.textTheme.titleLarge,
                textAlign: TextAlign.center,
              ),
              if (message != null) ...[
                const SizedBox(height: AppSpacing.sm),
                Text(
                  message!,
                  style: theme.textTheme.bodyMedium?.copyWith(
                    color: context.appColors.muted,
                  ),
                  textAlign: TextAlign.center,
                ),
              ],
              if (actionLabel != null && onAction != null) ...[
                const SizedBox(height: AppSpacing.xl),
                FilledButton(onPressed: onAction, child: Text(actionLabel!)),
              ],
            ],
          ),
        ),
      ),
    );
  }
}
