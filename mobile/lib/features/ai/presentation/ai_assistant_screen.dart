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
import 'package:tutorplatform/core/widgets/ds/ds_misc.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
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
    final colors = context.appColors;
    final scheme = Theme.of(context).colorScheme;
    final header = Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const Padding(
          padding: EdgeInsets.fromLTRB(
            AppSpacing.page,
            AppSpacing.md,
            AppSpacing.page,
            0,
          ),
          child: Align(alignment: Alignment.centerLeft, child: LocalBadge()),
        ),
        SectionHeader(l10n.aiToolsTitle),
        Padding(
          padding: const EdgeInsets.symmetric(horizontal: AppSpacing.page),
          child: _ToolGrid(
            tools: [
              _Tool(
                icon: AppIcons.camera,
                color: scheme.primary,
                title: l10n.aiEntryHomework,
                hint: l10n.aiEntryHomeworkHint,
                onTap: () => context.push(AppRoutes.aiHomework),
              ),
              _Tool(
                icon: AppIcons.microphone,
                color: colors.ink,
                title: l10n.aiEntryVoice,
                hint: l10n.aiEntryVoiceHint,
                onTap: () => context.push(AppRoutes.aiVoice),
              ),
              _Tool(
                icon: AppIcons.cards,
                color: colors.warning,
                title: l10n.aiEntryStudy,
                hint: l10n.aiEntryStudyHint,
                onTap: () => context.push(AppRoutes.aiStudy),
              ),
              _Tool(
                icon: AppIcons.fileText,
                color: scheme.error,
                title: l10n.aiEntryDocuments,
                hint: l10n.aiEntryDocumentsHint,
                onTap: () => context.push(AppRoutes.aiDocuments),
              ),
              if (isStudent)
                _Tool(
                  icon: AppIcons.graduationCap,
                  color: colors.success,
                  title: l10n.aiEntryMatch,
                  hint: l10n.aiEntryMatchHint,
                  onTap: () => context.push(AppRoutes.aiTutorMatch),
                ),
              if (isStudent)
                _Tool(
                  icon: AppIcons.plant,
                  color: colors.success,
                  title: l10n.aiEntryFocus,
                  hint: l10n.aiEntryFocusHint,
                  onTap: () => context.push(AppRoutes.focus),
                ),
            ],
          ),
        ),
        SectionHeader(l10n.aiChatsTitle),
      ],
    );
    // Lưới công cụ cuộn cùng danh sách; các trạng thái tải/lỗi/rỗng nằm
    // ngay dưới lưới.
    Widget withHeader(Widget state) => ListView(
      padding: const EdgeInsets.only(bottom: AppSpacing.xl),
      children: [
        header,
        SizedBox(height: 360, child: state),
      ],
    );
    return Column(
      children: [
        if (status.value case final s? when !s.available)
          AiUnavailableBanner(
            status: s,
            onRecheck: () => ref.invalidate(aiStatusProvider),
          ),
        Expanded(
          child: list.when(
            loading: () => withHeader(
              const Padding(
                padding: EdgeInsets.symmetric(horizontal: AppSpacing.page),
                child: Column(
                  children: [
                    Skeleton(height: 64),
                    SizedBox(height: AppSpacing.md),
                    Skeleton(height: 64),
                  ],
                ),
              ),
            ),
            error: (e, _) => withHeader(
              ErrorState(
                error: e,
                onRetry: () => ref.invalidate(aiConversationsProvider),
              ),
            ),
            data: (d) => d.items.isEmpty
                ? withHeader(
                    EmptyState(
                      icon: AppIcons.robot,
                      title: l10n.aiListEmptyTitle,
                      message: l10n.aiListEmptyBody,
                      actionLabel: l10n.aiStartChat,
                      onAction: onCreate,
                    ),
                  )
                : PagedListView<AiConversation>(
                    header: header,
                    items: d.items,
                    hasMore: d.hasMore,
                    onLoadMore: () =>
                        ref.read(aiConversationsProvider.notifier).loadMore(),
                    onRefresh: () =>
                        ref.read(aiConversationsProvider.notifier).refresh(),
                    padding: const EdgeInsets.only(bottom: AppSpacing.xl),
                    separator: const SizedBox(height: AppSpacing.sm),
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

class _Tool {
  const new({
    required this.icon,
    required this.color,
    required this.title,
    required this.hint,
    required this.onTap,
  });

  final IconData icon;
  final Color color;
  final String title;
  final String hint;
  final VoidCallback onTap;
}

/// Lưới 2 cột các công cụ học; hai ô cùng hàng cao bằng nhau.
class _ToolGrid extends StatelessWidget {
  const new({required this.tools});

  final List<_Tool> tools;

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        for (var i = 0; i < tools.length; i += 2) ...[
          if (i > 0) const SizedBox(height: AppSpacing.md),
          IntrinsicHeight(
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Expanded(child: _ToolTile(tool: tools[i])),
                const SizedBox(width: AppSpacing.md),
                Expanded(
                  child: i + 1 < tools.length
                      ? _ToolTile(tool: tools[i + 1])
                      : const SizedBox.shrink(),
                ),
              ],
            ),
          ),
        ],
      ],
    );
  }
}

/// Ô công cụ: ô màu có icon, tên đậm, gợi ý ngắn; cả ô bấm được.
class _ToolTile extends StatelessWidget {
  const new({required this.tool});

  final _Tool tool;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Semantics(
      button: true,
      child: PaperCard(
        tone: PaperTone.raised,
        onTap: tool.onTap,
        padding: const EdgeInsets.all(AppSpacing.md),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            DecoratedBox(
              decoration: BoxDecoration(
                color: tool.color.withValues(alpha: 0.14),
                borderRadius: BorderRadius.circular(AppRadius.control),
              ),
              child: Padding(
                padding: const EdgeInsets.all(AppSpacing.sm + 2),
                child: Icon(tool.icon, size: 24, color: tool.color),
              ),
            ),
            const SizedBox(height: AppSpacing.md),
            Text(tool.title, style: theme.textTheme.titleSmall),
            const SizedBox(height: 2),
            Text(
              tool.hint,
              maxLines: 3,
              overflow: TextOverflow.ellipsis,
              style: theme.textTheme.bodySmall?.copyWith(
                color: context.appColors.muted,
              ),
            ),
          ],
        ),
      ),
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
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: AppSpacing.page),
      child: GestureDetector(
        onLongPress: onLongPress,
        child: PaperCard(
          onTap: () => context.push('/tro-giang/${c.id}'),
          padding: const EdgeInsets.symmetric(
            horizontal: AppSpacing.md,
            vertical: AppSpacing.md,
          ),
          child: Row(
            children: [
              DecoratedBox(
                decoration: BoxDecoration(
                  color: context.appColors.primarySoft,
                  borderRadius: BorderRadius.circular(AppRadius.control),
                ),
                child: Padding(
                  padding: const EdgeInsets.all(AppSpacing.sm),
                  child: Icon(
                    AppIcons.chatCircle,
                    size: 22,
                    color: theme.colorScheme.primary,
                  ),
                ),
              ),
              const SizedBox(width: AppSpacing.md),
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
      ),
    );
  }
}
