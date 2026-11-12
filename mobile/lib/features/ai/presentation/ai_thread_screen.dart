import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/application/ai_thread_controller.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/ai_composer.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/ai_unavailable_banner.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/answer_block.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/citation_sheet.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/mode_selector.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/tro-giang/:id`: một cuộc trò chuyện. Câu hỏi là dòng đề mục, câu trả lời
/// là khối "trên giấy" (không bong bóng hai phía). Rời màn hoặc app `paused`
/// khi đang stream ⇒ huỷ yêu cầu và hiện "Đã dừng.".
class AiThreadScreen extends ConsumerStatefulWidget {
  const new({required this.conversationId, super.key});

  final String conversationId;

  @override
  ConsumerState<AiThreadScreen> createState() => _AiThreadScreenState();
}

class _AiThreadScreenState extends ConsumerState<AiThreadScreen>
    with WidgetsBindingObserver {
  final _scroll = ScrollController();
  AiMode? _mode;

  String get _id => widget.conversationId;

  AiThreadController get _thread => ref.read(aiThreadProvider(_id).notifier);

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    _scroll.addListener(_maybeLoadOlder);
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _scroll.dispose();
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.paused ||
        state == AppLifecycleState.hidden ||
        state == AppLifecycleState.detached) {
      _thread.stop();
    }
  }

  void _maybeLoadOlder() {
    if (!_scroll.hasClients) return;
    final p = _scroll.position;
    // Danh sách đảo chiều: "cuối" là đầu cuộc trò chuyện.
    if (p.pixels >= p.maxScrollExtent - 240) unawaited(_thread.loadMore());
  }

  AiMode _defaultMode() {
    final auth = ref.read(authControllerProvider);
    return auth is AuthAuthenticated && auth.activeRole == AppRole.tutor
        ? AiMode.explain
        : AiMode.hint;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final thread = ref.watch(aiThreadProvider(_id));
    final status = ref.watch(aiStatusProvider).value;
    final conversation = ref.watch(aiConversationProvider(_id)).value;
    final mode = _mode ?? _defaultMode();
    final streaming = thread.value?.streaming ?? false;

    return Scaffold(
      appBar: AppBar(
        title: Text(
          (conversation?.title.isNotEmpty ?? false)
              ? conversation!.title
              : l10n.aiThreadFallback,
          overflow: TextOverflow.ellipsis,
        ),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go('/tro-giang'),
        ),
      ),
      body: Column(
        children: [
          if (status != null && !status.available)
            AiUnavailableBanner(
              status: status,
              onRecheck: () => ref.invalidate(aiStatusProvider),
            ),
          Expanded(
            child: thread.when(
              loading: () => const _ThreadSkeleton(),
              error: (e, _) => AppException.from(e).status == 404
                  ? EmptyState(
                      icon: AppIcons.robot,
                      title: l10n.chatNotFoundTitle,
                      actionLabel: l10n.chatBackToList,
                      onAction: () => context.go('/tro-giang'),
                    )
                  : ErrorState(
                      error: e,
                      onRetry: () => ref.invalidate(aiThreadProvider(_id)),
                    ),
              data: (d) => _Entries(
                state: d,
                controller: _scroll,
                onRetry: _thread.retry,
              ),
            ),
          ),
          if (thread.hasValue) ...[
            Padding(
              padding: const EdgeInsets.only(top: AppSpacing.sm),
              child: ModeSelector(
                mode: mode,
                onChanged: (m) => setState(() => _mode = m),
              ),
            ),
            AiComposer(
              status: status,
              streaming: streaming,
              onStop: _thread.stop,
              onSend: (text) => unawaited(_thread.send(text, mode: mode)),
            ),
          ],
        ],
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
        Skeleton(width: 220, height: 20),
        SizedBox(height: AppSpacing.md),
        Skeleton(height: 120),
      ],
    ),
  );
}

class _Entries extends StatelessWidget {
  const new({
    required this.state,
    required this.controller,
    required this.onRetry,
  });

  final ThreadState state;
  final ScrollController controller;
  final Future<void> Function() onRetry;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final entries = state.entries;
    if (entries.isEmpty) {
      return EmptyState(
        icon: AppIcons.robot,
        title: l10n.aiThreadEmptyTitle,
        message: l10n.aiThreadEmptyBody,
      );
    }
    final reversed = entries.reversed.toList();
    return ListView.builder(
      controller: controller,
      reverse: true,
      padding: const EdgeInsets.all(AppSpacing.lg),
      itemCount: reversed.length + (state.hasMore ? 1 : 0),
      itemBuilder: (context, i) {
        if (i >= reversed.length) {
          return const Padding(
            padding: EdgeInsets.all(AppSpacing.lg),
            child: Center(
              child: SizedBox(
                width: 24,
                height: 24,
                child: CircularProgressIndicator(strokeWidth: 2),
              ),
            ),
          );
        }
        final e = reversed[i];
        final isLast = i == 0;
        return Padding(
          padding: EdgeInsets.only(
            top: e.kind == EntryKind.question ? AppSpacing.lg : AppSpacing.md,
          ),
          child: e.kind == EntryKind.question
              ? QuestionLine(text: e.text)
              : AnswerBlock(
                  entry: e,
                  isLast: isLast,
                  onRetry: () => unawaited(onRetry()),
                  onCitation: (c) => unawaited(showCitationSheet(context, c)),
                ),
        );
      },
    );
  }
}
