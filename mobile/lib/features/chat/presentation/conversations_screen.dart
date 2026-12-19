import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/auth/safe_next.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/auth_avatar.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/paged_list_view.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/chat/data/dto/conversation.dart';
import 'package:tutorplatform/features/chat/data/dto/message.dart';
import 'package:tutorplatform/features/chat/presentation/conversations_controller.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_bell.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Tab Tin nhắn: danh sách hội thoại, tin mới nhất trước.
class ConversationsScreen extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final signedIn = ref.watch(currentUserIdProvider) != null;
    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.navMessages),
        actions: const [NotificationBell()],
      ),
      body: SafeArea(
        child: !signedIn
            ? EmptyState(
                icon: AppIcons.chatCircle,
                title: l10n.chatLoginPrompt,
                actionLabel: l10n.homeLogin,
                onAction: () => context.push(loginLocation(AppRoutes.messages)),
              )
            : const _List(),
      ),
    );
  }
}

class _List extends ConsumerWidget {
  const new();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final list = ref.watch(conversationsProvider);
    final auth = ref.watch(authControllerProvider);
    // Đợt 17: gia sư không "tìm gia sư" — lời nhắn và nút theo vai trò.
    final tutor = auth is AuthAuthenticated && auth.activeRole == AppRole.tutor;
    return list.when(
      loading: () => const Padding(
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
      ),
      error: (e, _) => ErrorState(
        error: e,
        onRetry: () => ref.invalidate(conversationsProvider),
      ),
      data: (d) => d.items.isEmpty
          ? EmptyState(
              icon: AppIcons.chatCircle,
              title: l10n.chatEmptyTitle,
              message: tutor ? l10n.chatEmptyBodyTutor : l10n.chatEmptyBody,
              actionLabel: tutor ? null : l10n.chatFindTutor,
              onAction: tutor ? null : () => context.push(AppRoutes.search),
            )
          : PagedListView<Conversation>(
              items: d.items,
              hasMore: d.hasMore,
              onLoadMore: () =>
                  ref.read(conversationsProvider.notifier).loadMore(),
              onRefresh: () =>
                  ref.read(conversationsProvider.notifier).refresh(),
              padding: const EdgeInsets.symmetric(vertical: AppSpacing.sm),
              separator: const Divider(height: 1),
              itemBuilder: (context, c) => _ConversationTile(conversation: c),
            ),
    );
  }
}

class _ConversationTile extends ConsumerWidget {
  const new({required this.conversation});

  final Conversation conversation;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final c = conversation;
    final myId = ref.watch(currentUserIdProvider);
    final last = c.lastMessage;
    final unread = c.unreadCount > 0;

    final preview = last == null
        ? l10n.chatNoMessagesYet
        : '${last.senderId == myId ? l10n.chatYouPrefix : ''}'
              '${last.preview ?? switch (last.type) {
                    MessageType.image => l10n.chatPreviewImage,
                    MessageType.file => l10n.chatPreviewFile,
                    _ => '',
                  }}';
    final at = c.lastMessageAt ?? last?.sentAt;

    return Material(
      color: unread ? theme.colorScheme.surface : Colors.transparent,
      child: InkWell(
        onTap: () => context.push('/tin-nhan/${c.id}'),
        child: Padding(
          padding: const EdgeInsets.symmetric(
            horizontal: AppSpacing.lg,
            vertical: AppSpacing.md,
          ),
          child: Row(
            children: [
              AuthAvatar(
                size: 44,
                imageUrl: c.counterpart.avatarUrl,
                semanticLabel: c.counterpart.fullName,
              ),
              const SizedBox(width: AppSpacing.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        Expanded(
                          child: Text(
                            c.counterpart.fullName,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: theme.textTheme.titleSmall?.copyWith(
                              fontWeight: unread
                                  ? FontWeight.w700
                                  : FontWeight.w500,
                            ),
                          ),
                        ),
                        if (at != null)
                          Text(
                            formatAgo(
                              at,
                              context.l10n,
                              now: ref.watch(nowProvider)(),
                            ),
                            style: theme.textTheme.bodySmall?.copyWith(
                              color: muted,
                            ),
                          ),
                      ],
                    ),
                    const SizedBox(height: 2),
                    Row(
                      children: [
                        Expanded(
                          child: Text(
                            preview,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: theme.textTheme.bodyMedium?.copyWith(
                              color: unread ? null : muted,
                            ),
                          ),
                        ),
                        if (unread)
                          Container(
                            margin: const EdgeInsets.only(left: AppSpacing.sm),
                            padding: const EdgeInsets.symmetric(
                              horizontal: 7,
                              vertical: 1,
                            ),
                            decoration: BoxDecoration(
                              color: context.appColors.accent,
                              borderRadius: BorderRadius.circular(10),
                            ),
                            child: Text(
                              c.unreadCount > 99 ? '99+' : '${c.unreadCount}',
                              style: theme.textTheme.labelSmall?.copyWith(
                                color: theme.colorScheme.onSecondary,
                                fontWeight: FontWeight.w700,
                              ),
                            ),
                          ),
                      ],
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
