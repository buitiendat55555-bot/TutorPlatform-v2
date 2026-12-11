import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/navigation.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/domain/notification_target.dart';
import 'package:tutorplatform/features/notifications/presentation/notifications_controller.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_tile.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/thong-bao`: danh sách thông báo (20 mục/trang + "Xem thêm"). Bấm một mục
/// ⇒ đánh dấu đã đọc + điều hướng theo loại.
class NotificationsScreen extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final list = ref.watch(notificationsProvider);
    final now = ref.watch(nowProvider)();
    final auth = ref.watch(authControllerProvider);
    final role = auth is AuthAuthenticated ? auth.activeRole : null;
    final hasUnread = list.value?.items.any((n) => !n.read) ?? false;

    void open(NotificationDto n) {
      if (!n.read) {
        unawaited(ref.read(notificationsProvider.notifier).markRead(n.id));
      }
      final target = notificationTarget(n, role);
      if (target != null) unawaited(openLocationFrom<void>(context, target));
    }

    Future<void> markAll() async {
      final messenger = ScaffoldMessenger.of(context);
      try {
        await ref.read(notificationsProvider.notifier).markAllRead();
      } on Object catch (e) {
        messenger.showSnackBar(SnackBar(content: Text(errorMessage(e))));
      }
    }

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.notificationsTitle),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () => context.canPop() ? context.pop() : context.go('/'),
        ),
        actions: [
          if (hasUnread)
            TextButton(
              onPressed: markAll,
              child: Text(l10n.notificationsMarkAll),
            ),
        ],
      ),
      body: SafeArea(
        child: list.when(
          loading: () => const _Skeletons(),
          error: (e, _) => ErrorState(
            error: e,
            onRetry: () => ref.invalidate(notificationsProvider),
          ),
          data: (d) => d.items.isEmpty
              ? EmptyState(
                  icon: AppIcons.bell,
                  title: l10n.notificationsEmptyTitle,
                  message: l10n.notificationsEmptyBody,
                )
              : RefreshIndicator(
                  onRefresh: () =>
                      ref.read(notificationsProvider.notifier).refresh(),
                  child: ListView.separated(
                    physics: const AlwaysScrollableScrollPhysics(),
                    itemCount: d.items.length + (d.hasMore ? 1 : 0),
                    separatorBuilder: (_, _) => const Divider(height: 1),
                    itemBuilder: (context, i) {
                      if (i >= d.items.length) {
                        return Padding(
                          padding: const EdgeInsets.all(AppSpacing.lg),
                          child: d.loadingMore
                              ? const Center(
                                  child: SizedBox(
                                    width: 24,
                                    height: 24,
                                    child: CircularProgressIndicator(
                                      strokeWidth: 2,
                                    ),
                                  ),
                                )
                              : OutlinedButton(
                                  onPressed: () => ref
                                      .read(notificationsProvider.notifier)
                                      .loadMore(),
                                  child: Text(l10n.notificationsMore),
                                ),
                        );
                      }
                      final n = d.items[i];
                      final heading = formatDayHeading(
                        n.createdAt,
                        l10n,
                        now: now,
                      );
                      final first =
                          i == 0 ||
                          formatDayHeading(
                                d.items[i - 1].createdAt,
                                l10n,
                                now: now,
                              ) !=
                              heading;
                      final tile = NotificationTile(
                        notification: n,
                        now: now,
                        onTap: () => open(n),
                      );
                      if (!first) return tile;
                      return Column(
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          Padding(
                            padding: const EdgeInsets.fromLTRB(
                              AppSpacing.lg,
                              AppSpacing.lg,
                              AppSpacing.lg,
                              AppSpacing.sm,
                            ),
                            child: Semantics(
                              header: true,
                              child: Text(
                                heading.toUpperCase(),
                                style: Theme.of(context).textTheme.labelSmall
                                    ?.copyWith(
                                      color: context.appColors.muted,
                                      letterSpacing: 0.6,
                                    ),
                              ),
                            ),
                          ),
                          tile,
                        ],
                      );
                    },
                  ),
                ),
        ),
      ),
    );
  }
}

class _Skeletons extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => const Padding(
    padding: EdgeInsets.all(AppSpacing.lg),
    child: Column(
      children: [
        Skeleton(height: 64),
        SizedBox(height: AppSpacing.md),
        Skeleton(height: 64),
        SizedBox(height: AppSpacing.md),
        Skeleton(height: 64),
      ],
    ),
  );
}
