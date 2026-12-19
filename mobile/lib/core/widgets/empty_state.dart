import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';

/// Trạng thái rỗng: minh hoạ "vẽ bên lề vở", tiêu đề, mô tả và tối đa một
/// hành động. Căn giữa (chỉ trạng thái rỗng mới căn giữa).
///
/// Minh hoạ lấy từ [illustration]; không truyền thì suy ra từ [icon] (lịch ⇒
/// tờ lịch, chat ⇒ bong bóng, kính lúp ⇒ tìm kiếm...), để mọi màn cũ tự có
/// minh hoạ mà không phải sửa chỗ gọi. [compact] ⇒ icon nhỏ thay cho minh hoạ
/// (dùng trong ô cao cố định).
class EmptyState extends StatelessWidget {
  const new({
    required this.icon,
    required this.title,
    this.message,
    this.actionLabel,
    this.onAction,
    this.isError = false,
    this.illustration,
    this.compact = false,
    super.key,
  });

  final IconData icon;
  final String title;
  final String? message;
  final String? actionLabel;
  final VoidCallback? onAction;

  /// Trạng thái lỗi: tiêu đề và minh hoạ theo tông lỗi, để lỗi không trông
  /// như trạng thái rỗng.
  final bool isError;
  final IllustrationKind? illustration;
  final bool compact;

  /// Ánh xạ icon → minh hoạ (null: không có minh hoạ phù hợp ⇒ vở + bút).
  static IllustrationKind kindFor(IconData icon, {bool isError = false}) {
    if (icon == AppIcons.calendarBlank || icon == AppIcons.hourglass) {
      return IllustrationKind.calendar;
    }
    if (icon == AppIcons.chatCircle || icon == AppIcons.usersThree) {
      return IllustrationKind.chat;
    }
    if (icon == AppIcons.magnifyingGlass || icon == AppIcons.user) {
      return IllustrationKind.search;
    }
    if (icon == AppIcons.wifiSlash || icon == AppIcons.globe) {
      return IllustrationKind.offline;
    }
    if (icon == AppIcons.trophy ||
        icon == AppIcons.medal ||
        icon == AppIcons.crown ||
        icon == AppIcons.check) {
      return IllustrationKind.trophy;
    }
    if (icon == AppIcons.cards ||
        icon == AppIcons.bookOpenText ||
        icon == AppIcons.fileText ||
        icon == AppIcons.graduationCap) {
      return IllustrationKind.book;
    }
    if (icon == AppIcons.bell) return IllustrationKind.bell;
    if (icon == AppIcons.wallet || icon == AppIcons.bank) {
      return IllustrationKind.wallet;
    }
    if (isError) return IllustrationKind.offline;
    return IllustrationKind.notebook;
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tone = isError ? theme.colorScheme.error : theme.colorScheme.primary;
    // Màn hình thấp (bàn phím mở, ô cao cố định, chữ phóng to) ⇒ icon nhỏ.
    final useIcon =
        compact ||
        MediaQuery.sizeOf(context).height < 520 ||
        MediaQuery.textScalerOf(context).scale(1) > 1.6;
    // Cuộn được khi bị đặt trong ô cao cố định với chữ phóng to, thay vì tràn.
    return Center(
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(AppSpacing.xl),
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 360),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              if (useIcon)
                Container(
                  width: 64,
                  height: 64,
                  alignment: Alignment.center,
                  decoration: BoxDecoration(
                    color: isError
                        ? tone.withValues(alpha: 0.12)
                        : context.appColors.primarySoft,
                    shape: BoxShape.circle,
                  ),
                  child: Icon(icon, size: 32, color: tone),
                )
              else
                Illustration(
                  illustration ?? kindFor(icon, isError: isError),
                  size: 176,
                ),
              const SizedBox(height: AppSpacing.lg),
              Text(
                title,
                style: theme.textTheme.titleLarge?.copyWith(
                  color: isError ? tone : null,
                ),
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
