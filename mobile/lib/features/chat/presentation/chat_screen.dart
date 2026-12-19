import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_providers.dart';
import 'package:tutorplatform/core/realtime/realtime_errors.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/auth_avatar.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/chat/data/dto/conversation.dart';
import 'package:tutorplatform/features/chat/data/dto/message.dart';
import 'package:tutorplatform/features/chat/domain/pending.dart';
import 'package:tutorplatform/features/chat/presentation/chat_thread_controller.dart';
import 'package:tutorplatform/features/chat/presentation/conversations_controller.dart';
import 'package:tutorplatform/features/chat/presentation/widgets/composer.dart';
import 'package:tutorplatform/features/chat/presentation/widgets/message_bubble.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Nhóm tin liên tiếp cùng người trong khoảng này: chỉ tin cuối hiện giờ.
const Duration _groupWindow = Duration(minutes: 5);

/// `/tin-nhan/:id`: khung chat 1-1. Hub chat mở trong lúc màn hình hiện (để
/// server vẫn tạo `NewMessage` khi người dùng không xem chat).
class ChatScreen extends ConsumerStatefulWidget {
  const new({required this.conversationId, super.key});

  final String conversationId;

  @override
  ConsumerState<ChatScreen> createState() => _ChatScreenState();
}

class _ChatScreenState extends ConsumerState<ChatScreen> {
  final _scroll = ScrollController();
  late final OpenConversation _open;

  String get _id => widget.conversationId;

  @override
  void initState() {
    super.initState();
    _scroll.addListener(_maybeLoadMore);
    _open = ref.read(openConversationProvider.notifier);
    unawaited(Future<void>.microtask(() => _open.set(_id)));
  }

  @override
  void dispose() {
    _scroll.dispose();
    unawaited(Future<void>.microtask(() => _open.set(null)));
    super.dispose();
  }

  void _maybeLoadMore() {
    if (!_scroll.hasClients) return;
    final p = _scroll.position;
    if (p.pixels >= p.maxScrollExtent - 240) {
      unawaited(ref.read(chatThreadProvider(_id).notifier).loadMore());
    }
  }

  bool get _foreground {
    final state = WidgetsBinding.instance.lifecycleState;
    return state == null || state == AppLifecycleState.resumed;
  }

  void _markReadIfVisible() {
    if (!_foreground) return;
    unawaited(ref.read(chatThreadProvider(_id).notifier).markRead());
  }

  Conversation? _conversation(WidgetRef ref) => ref
      .watch(conversationsProvider)
      .value
      ?.items
      .where((c) => c.id == _id)
      .firstOrNull;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    ref.watch(hubLeaseProvider(HubName.chat));
    final thread = ref.watch(chatThreadProvider(_id));
    final conversation = _conversation(ref);
    final name = conversation?.counterpart.fullName ?? l10n.chatTitleFallback;
    final status = ref.watch(hubStatusProvider(HubName.chat)).value;
    final offline =
        status == HubStatus.reconnecting ||
        status == HubStatus.disconnected ||
        status == HubStatus.limited;

    ref.listen(chatThreadProvider(_id), (previous, next) {
      final data = next.value;
      if (data == null) return;
      final before = previous?.value;
      if (before == null ||
          before.messages.length != data.messages.length ||
          before.messages.lastOrNull?.id != data.messages.lastOrNull?.id) {
        _markReadIfVisible();
      }
    });

    final profileId = conversation?.counterpart.tutorProfileId;
    return Scaffold(
      appBar: AppBar(
        title: Row(
          children: [
            AuthAvatar(
              size: 36,
              imageUrl: conversation?.counterpart.avatarUrl,
              semanticLabel: name,
            ),
            const SizedBox(width: AppSpacing.sm),
            Expanded(child: Text(name, overflow: TextOverflow.ellipsis)),
          ],
        ),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go(AppRoutes.messages),
        ),
        actions: [
          if (profileId != null)
            TextButton(
              onPressed: () => context.push('/gia-su/$profileId'),
              child: Text(l10n.chatViewProfile),
            ),
        ],
      ),
      body: SafeArea(
        bottom: false,
        child: thread.when(
          loading: () => const _ThreadSkeleton(),
          error: (e, _) => isConversationNotFound(e)
              ? EmptyState(
                  icon: AppIcons.chatCircle,
                  title: l10n.chatNotFoundTitle,
                  message: l10n.chatNotFoundBody,
                  actionLabel: l10n.chatBackToList,
                  onAction: () => context.go(AppRoutes.messages),
                )
              : ErrorState(
                  error: e,
                  onRetry: () => ref.invalidate(chatThreadProvider(_id)),
                ),
          data: (data) => Column(
            children: [
              if (offline)
                _Banner(
                  text: l10n.chatReconnecting,
                  onRetry: () =>
                      ref.read(hubManagerProvider).retry(HubName.chat),
                ),
              Expanded(
                child: _MessageList(
                  conversationId: _id,
                  data: data,
                  controller: _scroll,
                ),
              ),
              if (data.peerTyping)
                Padding(
                  padding: const EdgeInsets.symmetric(
                    horizontal: AppSpacing.lg,
                    vertical: AppSpacing.xs,
                  ),
                  child: Align(
                    alignment: Alignment.centerLeft,
                    child: Text(
                      l10n.chatTyping(name),
                      style: Theme.of(context).textTheme.bodySmall
                          ?.copyWith(color: context.appColors.muted),
                    ),
                  ),
                ),
              Composer(
                counterpartName: name,
                onSend: (text, file) {
                  unawaited(HapticFeedback.lightImpact());
                  ref
                      .read(chatThreadProvider(_id).notifier)
                      .send(text: text, file: file);
                  if (_scroll.hasClients) _scroll.jumpTo(0);
                },
                onTyping: () =>
                    ref.read(chatThreadProvider(_id).notifier).typing(),
                onStopTyping: () =>
                    ref.read(chatThreadProvider(_id).notifier).stopTyping(),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _Banner extends StatelessWidget {
  const new({required this.text, required this.onRetry});

  final String text;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    final warning = context.appColors.warning;
    return Material(
      color: warning.withValues(alpha: 0.16),
      child: Padding(
        padding: const EdgeInsets.symmetric(
          horizontal: AppSpacing.lg,
          vertical: AppSpacing.xs,
        ),
        child: Row(
          children: [
            Icon(AppIcons.wifiSlash, size: 16, color: warning),
            const SizedBox(width: AppSpacing.sm),
            Expanded(
              child: Text(text, style: Theme.of(context).textTheme.bodySmall),
            ),
            TextButton(
              onPressed: onRetry,
              child: Text(context.l10n.commonRetry),
            ),
          ],
        ),
      ),
    );
  }
}

class _ThreadSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => const Padding(
    padding: EdgeInsets.all(AppSpacing.lg),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Skeleton(width: 220, height: 44),
        SizedBox(height: AppSpacing.md),
        Align(
          alignment: Alignment.centerRight,
          child: Skeleton(width: 180, height: 44),
        ),
        SizedBox(height: AppSpacing.md),
        Skeleton(width: 140, height: 44),
      ],
    ),
  );
}

/// Một dòng của danh sách (thứ tự thời gian tăng dần, sau đó đảo để dùng
/// `ListView(reverse: true)` bám đáy).
sealed class _Row {
  const new();
}

class _DayRow extends _Row {
  const new(this.day);

  final DateTime day;
}

class _MessageRow extends _Row {
  const new({
    required this.mine,
    required this.showTime,
    this.message,
    this.pending,
    this.seen = false,
  });

  final bool mine;
  final bool showTime;
  final bool seen;
  final ChatMessage? message;
  final PendingMessage? pending;
}

List<_Row> _buildRows(ChatThreadState data, String myId) {
  final pending = visiblePending(data.pending, data.messages, myId);
  final items =
      <({DateTime at, String sender, ChatMessage? m, PendingMessage? p})>[
        for (final m in data.messages)
          (at: m.sentAt, sender: m.senderId, m: m, p: null),
        for (final p in pending) (at: p.sentAt, sender: myId, m: null, p: p),
      ];
  final lastMine = data.messages.where((m) => m.senderId == myId).lastOrNull;
  final rows = <_Row>[];
  DateTime? lastDay;
  for (var i = 0; i < items.length; i++) {
    final it = items[i];
    final vn = toVn(it.at);
    final day = DateTime.utc(vn.year, vn.month, vn.day);
    if (lastDay != day) {
      rows.add(_DayRow(day));
      lastDay = day;
    }
    final next = i + 1 < items.length ? items[i + 1] : null;
    final showTime =
        next == null ||
        next.sender != it.sender ||
        next.at.difference(it.at) > _groupWindow;
    final peerRead = data.peerReadAt;
    rows.add(
      _MessageRow(
        mine: it.sender == myId,
        showTime: showTime,
        message: it.m,
        pending: it.p,
        seen:
            it.m != null &&
            it.m!.id == lastMine?.id &&
            peerRead != null &&
            !peerRead.isBefore(it.m!.sentAt),
      ),
    );
  }
  return rows;
}

class _MessageList extends ConsumerWidget {
  const new({
    required this.conversationId,
    required this.data,
    required this.controller,
  });

  final String conversationId;
  final ChatThreadState data;
  final ScrollController controller;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final myId = ref.watch(currentUserIdProvider) ?? '';
    final rows = _buildRows(data, myId).reversed.toList();
    final notifier = ref.read(chatThreadProvider(conversationId).notifier);

    if (rows.isEmpty) {
      return EmptyState(icon: AppIcons.chatCircle, title: l10n.chatThreadEmpty);
    }
    final footer = data.loadingMore || data.loadMoreError != null ? 1 : 0;
    return ListView.builder(
      controller: controller,
      reverse: true,
      padding: const EdgeInsets.all(AppSpacing.lg),
      itemCount: rows.length + footer,
      itemBuilder: (context, i) {
        if (i >= rows.length) {
          return Padding(
            padding: const EdgeInsets.all(AppSpacing.md),
            child: data.loadMoreError != null
                ? Column(
                    children: [
                      Text(l10n.chatLoadMoreError),
                      TextButton(
                        onPressed: notifier.loadMore,
                        child: Text(l10n.commonRetry),
                      ),
                    ],
                  )
                : const Center(
                    child: SizedBox(
                      width: 20,
                      height: 20,
                      child: CircularProgressIndicator(strokeWidth: 2),
                    ),
                  ),
          );
        }
        return switch (rows[i]) {
          _DayRow(:final day) => _DayLabel(day: day),
          _MessageRow() => Padding(
            padding: EdgeInsets.only(
              top: (rows[i] as _MessageRow).showTime ? AppSpacing.sm : 2,
            ),
            child: _bubble(rows[i] as _MessageRow, notifier),
          ),
        };
      },
    );
  }

  Widget _bubble(_MessageRow r, ChatThreadController notifier) {
    final p = r.pending;
    return MessageBubble(
      mine: r.mine,
      conversationId: conversationId,
      message: r.message,
      pending: p,
      showTime: r.showTime,
      seen: r.seen,
      onRetry: p == null ? null : () => notifier.retry(p.clientMessageId),
      onDiscard: p == null ? null : () => notifier.discard(p.clientMessageId),
    );
  }
}

class _DayLabel extends StatelessWidget {
  const new({required this.day});

  final DateTime day;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final today = toVn(DateTime.now());
    final todayDay = DateTime.utc(today.year, today.month, today.day);
    final diff = todayDay.difference(day).inDays;
    final text = switch (diff) {
      0 => l10n.chatToday,
      1 => l10n.chatYesterday,
      _ => formatDate(fromVn(day)),
    };
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: AppSpacing.md),
      child: Center(
        child: Text(
          text,
          style: Theme.of(context).textTheme.bodySmall
              ?.copyWith(color: context.appColors.muted),
        ),
      ),
    );
  }
}
