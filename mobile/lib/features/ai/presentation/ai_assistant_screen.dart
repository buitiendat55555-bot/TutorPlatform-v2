import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/auth/safe_next.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/paged_list_view.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_conversation.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/ai_unavailable_banner.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/local_badge.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/tro-giang`: danh sách cuộc trò chuyện với trợ giảng + lối vào Tài liệu,
/// Ôn tập, Gợi ý gia sư (học viên). Cần đăng nhập (route được bảo vệ).
class AiAssistantScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<AiAssistantScreen> createState() => _AiAssistantScreenState();
}

class _AiAssistantScreenState extends ConsumerState<AiAssistantScreen> {
  bool _creating = false;

  Future<void> _create() async {
    if (_creating) return;
    final messenger = ScaffoldMessenger.of(context);
    final router = GoRouter.of(context);
    setState(() => _creating = true);
    try {
      final c = await ref.read(aiRepositoryProvider).createConversation();
      ref.invalidate(aiConversationsProvider);
      unawaited(router.push('/tro-giang/${c.id}'));
    } on Object catch (e) {
      messenger.showSnackBar(SnackBar(content: Text(errorMessage(e))));
    } finally {
      if (mounted) setState(() => _creating = false);
    }
  }

  Future<void> _confirmDelete(AiConversation c) async {
    final l10n = context.l10n;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.aiDeleteChat),
        content: Text(l10n.aiDeleteChatConfirm),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(false),
            child: Text(l10n.commonCancel),
          ),
          FilledButton(
            onPressed: () => Navigator.of(ctx).pop(true),
            child: Text(l10n.commonDelete),
          ),
        ],
      ),
    );
    if (ok != true || !mounted) return;
    try {
      await ref.read(aiConversationsProvider.notifier).remove(c.id);
    } on Object catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(errorMessage(e))));
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final auth = ref.watch(authControllerProvider);
    final signedIn = auth is AuthAuthenticated;
    final isStudent = signedIn && auth.activeRole == AppRole.student;
    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.aiTitle),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go(AppRoutes.home),
        ),
        actions: [
          if (signedIn)
            IconButton(
              tooltip: l10n.aiNewChat,
              constraints: const BoxConstraints(minWidth: 48, minHeight: 48),
              icon: const Icon(AppIcons.plus),
              onPressed: _creating ? null : _create,
            ),
        ],
      ),
      body: SafeArea(
        child: !signedIn
            ? EmptyState(
                icon: AppIcons.robot,
                title: l10n.aiLoginPrompt,
                actionLabel: l10n.homeLogin,
                onAction: () =>
                    context.push(loginLocation(AppRoutes.aiAssistant)),
              )
            : _Body(
                isStudent: isStudent,
                onCreate: _create,
                onDelete: _confirmDelete,
              ),
      ),
    );
  }
}

class _Body extends ConsumerWidget {
  const new({
    required this.isStudent,
    required this.onCreate,
    required this.onDelete,
  });

  final bool isStudent;
  final VoidCallback onCreate;
  final void Function(AiConversation) onDelete;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final status = ref.watch(aiStatusProvider);
    final list = ref.watch(aiConversationsProvider);
    return Column(
      children: [
        if (status.value case final s? when !s.available)
          AiUnavailableBanner(
            status: s,
            onRecheck: () => ref.invalidate(aiStatusProvider),
          ),
        const Padding(
          padding: EdgeInsets.fromLTRB(
            AppSpacing.lg,
            AppSpacing.md,
            AppSpacing.lg,
            AppSpacing.xs,
          ),
          child: Align(alignment: Alignment.centerLeft, child: LocalBadge()),
        ),
        _EntryTile(
          icon: AppIcons.fileText,
          title: l10n.aiEntryDocuments,
          hint: l10n.aiEntryDocumentsHint,
          onTap: () => context.push(AppRoutes.aiDocuments),
        ),
        _EntryTile(
          icon: AppIcons.microphone,
          title: l10n.aiEntryVoice,
          hint: l10n.aiEntryVoiceHint,
          onTap: () => context.push(AppRoutes.aiVoice),
        ),
        _EntryTile(
          icon: AppIcons.camera,
          title: l10n.aiEntryHomework,
          hint: l10n.aiEntryHomeworkHint,
          onTap: () => context.push(AppRoutes.aiHomework),
        ),
        _EntryTile(
          icon: AppIcons.cards,
          title: l10n.aiEntryStudy,
          hint: l10n.aiEntryStudyHint,
          onTap: () => context.push(AppRoutes.aiStudy),
        ),
        if (isStudent)
          _EntryTile(
            icon: AppIcons.graduationCap,
            title: l10n.aiEntryMatch,
            hint: l10n.aiEntryMatchHint,
            onTap: () => context.push(AppRoutes.aiTutorMatch),
          ),
        if (isStudent)
          _EntryTile(
            icon: AppIcons.timer,
            title: l10n.aiEntryFocus,
            hint: l10n.aiEntryFocusHint,
            onTap: () => context.push(AppRoutes.focus),
          ),
        const Divider(height: 1),
        Expanded(
          child: list.when(
            loading: () => const Padding(
              padding: EdgeInsets.all(AppSpacing.lg),
              child: Column(
                children: [
                  Skeleton(height: 64),
                  SizedBox(height: AppSpacing.md),
                  Skeleton(height: 64),
                ],
              ),
            ),
            error: (e, _) => ErrorState(
              error: e,
              onRetry: () => ref.invalidate(aiConversationsProvider),
            ),
            data: (d) => d.items.isEmpty
                ? EmptyState(
                    icon: AppIcons.robot,
                    title: l10n.aiListEmptyTitle,
                    message: l10n.aiListEmptyBody,
                    actionLabel: l10n.aiStartChat,
                    onAction: onCreate,
                  )
                : PagedListView<AiConversation>(
                    items: d.items,
                    hasMore: d.hasMore,
                    onLoadMore: () =>
                        ref.read(aiConversationsProvider.notifier).loadMore(),
                    onRefresh: () =>
                        ref.read(aiConversationsProvider.notifier).refresh(),
                    padding: const EdgeInsets.symmetric(
                      vertical: AppSpacing.sm,
                    ),
                    separator: const Divider(height: 1),
                    itemBuilder: (context, c) => _ConversationTile(
                      conversation: c,
                      onLongPress: () => onDelete(c),
                    ),
                  ),
          ),
        ),
      ],
    );
  }
}

class _EntryTile extends StatelessWidget {
  const new({
    required this.icon,
    required this.title,
    required this.hint,
    required this.onTap,
  });

  final IconData icon;
  final String title;
  final String hint;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return ListTile(
      minTileHeight: 56,
      leading: Icon(icon, color: theme.colorScheme.primary),
      title: Text(title, style: theme.textTheme.titleSmall),
      subtitle: Text(
        hint,
        style: theme.textTheme.bodySmall?.copyWith(
          color: context.appColors.muted,
        ),
      ),
      trailing: const Icon(AppIcons.caretRight, size: 20),
      onTap: onTap,
    );
  }
}

class _ConversationTile extends StatelessWidget {
  const new({required this.conversation, required this.onLongPress});

  final AiConversation conversation;
  final VoidCallback onLongPress;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final c = conversation;
    return InkWell(
      onTap: () => context.push('/tro-giang/${c.id}'),
      onLongPress: onLongPress,
      child: Padding(
        padding: const EdgeInsets.symmetric(
          horizontal: AppSpacing.lg,
          vertical: AppSpacing.md,
        ),
        child: Row(
          children: [
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    c.title.isEmpty ? l10n.aiUntitled : c.title,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: theme.textTheme.titleSmall,
                  ),
                  const SizedBox(height: 2),
                  Text(
                    formatRelative(c.lastMessageAt, l10n),
                    style: theme.textTheme.bodySmall?.copyWith(
                      color: context.appColors.muted,
                    ),
                  ),
                ],
              ),
            ),
            const Icon(AppIcons.caretRight, size: 20),
          ],
        ),
      ),
    );
  }
}
