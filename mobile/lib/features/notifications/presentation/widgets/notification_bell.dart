import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/notifications/presentation/notifications_controller.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Chuông thông báo với badge chưa đọc (màu nhấn accent). Khách không thấy.
class NotificationBell extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    if (ref.watch(currentUserIdProvider) == null) {
      return const SizedBox.shrink();
    }
    final l10n = context.l10n;
    final count = ref.watch(unreadCountProvider).value ?? 0;
    final colors = context.appColors;
    return IconButton(
      tooltip: count > 0
          ? l10n.notificationsBellUnread(count)
          : l10n.notificationsBell,
      onPressed: () => context.push('/thong-bao'),
      icon: Badge(
        isLabelVisible: count > 0,
        backgroundColor: colors.accent,
        textColor: Theme.of(context).colorScheme.onSecondary,
        label: Text(count > 99 ? '99+' : '$count'),
        child: const Icon(AppIcons.bell),
      ),
    );
  }
}
