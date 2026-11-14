import 'package:flutter/material.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

/// Trạng thái lỗi: thông điệp người đọc hiểu (từ [error]) và nút Thử lại.
class ErrorState extends StatelessWidget {
  const new({required this.error, this.onRetry, super.key});

  final Object error;
  final VoidCallback? onRetry;

  @override
  Widget build(BuildContext context) {
    final l10n = AppStrings.of(context);
    return EmptyState(
      icon: AppIcons.warningCircle,
      title: l10n.commonErrorTitle,
      message: errorMessage(error),
      actionLabel: onRetry == null ? null : l10n.commonRetry,
      onAction: onRetry,
      isError: true,
    );
  }
}
