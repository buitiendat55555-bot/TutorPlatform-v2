import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/application/ai_thread_controller.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_document.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/ai/presentation/open_citation.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/ai_composer.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/ai_unavailable_banner.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/mode_selector.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/thread_entries.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_assistant_controller.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Route bottom sheet "Trợ giảng · Buổi này". Là route phủ lên phòng học nên
/// phòng (video, bảng trắng, hub) vẫn sống bên dưới; [ClassroomAssistantPanel]
/// huỷ luồng đang chạy khi bị gỡ (đóng ngăn, rời phòng).
ModalBottomSheetRoute<void> classroomAssistantRoute(
  BuildContext context, {
  required String bookingId,
  String? askNow,
  String? lectureSessionId,
}) {
  final navigator = Navigator.of(context);
  return ModalBottomSheetRoute<void>(
    isScrollControlled: true,
    showDragHandle: true,
    useSafeArea: true,
    capturedThemes: InheritedTheme.capture(
      from: context,
      to: navigator.context,
    ),
    barrierLabel: MaterialLocalizations.of(context).modalBarrierDismissLabel,
    builder: (_) => ClassroomAssistantPanel(
      bookingId: bookingId,
      askNow: askNow,
      lectureSessionId: lectureSessionId,
    ),
  );
}

/// Ngăn trợ giảng của phòng học cho học viên và gia sư (backend cho cả hai;
/// hội thoại luôn là của riêng người đang mở).
class ClassroomAssistantPanel extends ConsumerStatefulWidget {
  const new({
    required this.bookingId,
    this.askNow,
    this.lectureSessionId,
    super.key,
  });

  final String bookingId;

  /// Câu hỏi gửi ngay khi mở ngăn (nút "Em chưa hiểu"), chế độ Giải thích.
  final String? askNow;

  /// Buổi học để server kèm lời giảng gần nhất vào câu hỏi [askNow].
  final String? lectureSessionId;

  @override
  ConsumerState<ClassroomAssistantPanel> createState() =>
      _ClassroomAssistantPanelState();
}

class _ClassroomAssistantPanelState
    extends ConsumerState<ClassroomAssistantPanel>
    with WidgetsBindingObserver {
  final _scroll = ScrollController();
  final _docs = <String>{};
  AiMode? _mode;
  bool _creating = false;
  String? _pending;
  Object? _createError;

  String get _booking => widget.bookingId;

  /// Lớp nhóm: không có tài liệu buổi học (ADR 0023).
  bool get _group => _booking.startsWith(classroomAssistantGroupPrefix);

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    final ask = widget.askNow;
    if (ask != null) {
      // Sau khung đầu: provider và context đã sẵn sàng.
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) {
          unawaited(
            _send(
              ask,
              mode: AiMode.explain,
              lectureSessionId: widget.lectureSessionId,
            ),
          );
        }
      });
    }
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
      final id = ref.read(classroomAssistantProvider(_booking)).value;
      if (id != null) ref.read(aiThreadProvider(id).notifier).stop();
    }
  }

  AiMode _defaultMode() {
    final auth = ref.read(authControllerProvider);
    return auth is AuthAuthenticated && auth.activeRole == AppRole.tutor
        ? AiMode.explain
        : AiMode.hint;
  }

  Future<void> _send(
    String text, {
    AiMode? mode,
    String? lectureSessionId,
  }) async {
    final useMode = mode ?? _mode ?? _defaultMode();
    final docs = _docs.toList();
    setState(() {
      _createError = null;
      _pending = text;
      _creating = true;
    });
    ProviderSubscription<AsyncValue<ThreadState>>? keep;
    try {
      final id = await ref
          .read(classroomAssistantProvider(_booking).notifier)
          .ensure();
      if (!mounted) return;
      // Giữ provider sống trong lúc chờ tải lịch sử rồi stream.
      keep = ref.listenManual(aiThreadProvider(id), (_, _) {});
      await ref.read(aiThreadProvider(id).future);
      if (!mounted) return;
      setState(() {
        _creating = false;
        _pending = null;
      });
      await ref
          .read(aiThreadProvider(id).notifier)
          .send(
            text,
            mode: useMode,
            documentIds: docs,
            lectureSessionId: lectureSessionId,
          );
    } on Object catch (e) {
      if (mounted) {
        setState(() {
          _creating = false;
          _createError = e;
        });
      }
    } finally {
      // Chỉ nhả sau khi khung kế tiếp đã dựng (build sẽ tự watch provider),
      // để lỗi nhanh không làm mất khối trả lời vừa tạo.
      WidgetsBinding.instance
        ..addPostFrameCallback((_) => keep?.close())
        ..scheduleFrame();
    }
  }

  void _toggleDoc(String id) => setState(() {
    if (!_docs.remove(id)) _docs.add(id);
  });

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final media = MediaQuery.of(context);
    final convo = ref.watch(classroomAssistantProvider(_booking));
    final status = ref.watch(aiStatusProvider).value;
    final id = convo.value;
    final thread = id == null ? null : ref.watch(aiThreadProvider(id));
    final streaming = thread?.value?.streaming ?? false;
    final docs =
        (_group
                ? const <LearningDocument>[]
                : ref.watch(aiDocumentsProvider(_booking)).value?.items ?? [])
            .where((d) => d.status == DocumentStatus.ready)
            .toList();
    // Không cao quá phần còn lại khi bàn phím mở.
    final height = (media.size.height * .9).clamp(
      0.0,
      media.size.height - media.viewInsets.bottom - media.padding.top - 56,
    );

    return Padding(
      padding: EdgeInsets.only(bottom: media.viewInsets.bottom),
      child: SizedBox(
        height: height,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(
                AppSpacing.lg,
                0,
                AppSpacing.xs,
                AppSpacing.sm,
              ),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          l10n.classroomAiTitle,
                          style: theme.textTheme.titleLarge,
                        ),
                        const SizedBox(height: AppSpacing.xs),
                        Text(
                          l10n.classroomAiPrivate,
                          style: theme.textTheme.bodySmall?.copyWith(
                            color: context.appColors.muted,
                          ),
                        ),
                      ],
                    ),
                  ),
                  IconButton(
                    tooltip: l10n.classroomAiClose,
                    constraints: const BoxConstraints(
                      minWidth: 48,
                      minHeight: 48,
                    ),
                    icon: const Icon(AppIcons.close),
                    onPressed: () => Navigator.of(context).maybePop(),
                  ),
                ],
              ),
            ),
            if (status != null && !status.available)
              AiUnavailableBanner(
                status: status,
                onRecheck: () => ref.invalidate(aiStatusProvider),
              ),
            Expanded(flex: 3, child: _content(convo, thread)),
            if (_createError != null)
              _CreateError(
                error: _createError!,
                onRetry: _pending == null
                    ? null
                    : () => unawaited(_send(_pending!)),
              ),
            if (convo.hasValue) ...[
              // Cuộn được khi chữ lớn/bàn phím mở thay vì tràn khỏi ngăn.
              Flexible(
                flex: 2,
                child: SingleChildScrollView(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const SizedBox(height: AppSpacing.sm),
                      ModeSelector(
                        mode: _mode ?? _defaultMode(),
                        onChanged: (m) => setState(() => _mode = m),
                      ),
                      if (docs.isNotEmpty)
                        _DocChips(
                          docs: docs,
                          selected: _docs,
                          onToggle: _toggleDoc,
                          onManage: () => unawaited(
                            context.push<void>(
                              '${AppRoutes.aiDocuments}?bookingId=$_booking',
                            ),
                          ),
                        ),
                    ],
                  ),
                ),
              ),
              AiComposer(
                status: status,
                streaming: streaming || _creating,
                onStop: () {
                  if (id != null) {
                    ref.read(aiThreadProvider(id).notifier).stop();
                  }
                },
                onSend: (text) => unawaited(_send(text)),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _content(AsyncValue<String?> convo, AsyncValue<ThreadState>? thread) {
    final l10n = context.l10n;
    final empty = _EmptyHint(
      title: l10n.classroomAiEmptyTitle,
      body: l10n.classroomAiEmptyBody,
    );
    return convo.when(
      loading: () => const _PanelSkeleton(),
      error: (e, _) => ErrorState(
        error: e,
        onRetry: () => ref.invalidate(classroomAssistantProvider(_booking)),
      ),
      data: (id) {
        if (id == null || thread == null) {
          return ListView(controller: _scroll, children: [empty]);
        }
        return thread.when(
          loading: () => const _PanelSkeleton(),
          error: (e, _) => ErrorState(
            error: e,
            onRetry: () => ref.invalidate(aiThreadProvider(id)),
          ),
          data: (d) => ThreadEntries(
            state: d,
            controller: _scroll,
            onRetry: () => ref.read(aiThreadProvider(id).notifier).retry(),
            onCitation: (c) => unawaited(openCitation(context, d, c)),
            empty: ListView(controller: _scroll, children: [empty]),
          ),
        );
      },
    );
  }
}

class _PanelSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => const Padding(
    padding: EdgeInsets.all(AppSpacing.lg),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Skeleton(width: 200, height: 20),
        SizedBox(height: AppSpacing.md),
        Skeleton(height: 96),
      ],
    ),
  );
}

class _EmptyHint extends StatelessWidget {
  const new({required this.title, required this.body});

  final String title;
  final String body;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Padding(
      padding: const EdgeInsets.all(AppSpacing.lg),
      child: DecoratedBox(
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(AppRadius.card),
          border: Border.all(color: theme.colorScheme.outline),
        ),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(title, style: theme.textTheme.titleSmall),
              const SizedBox(height: AppSpacing.xs),
              Text(
                body,
                style: theme.textTheme.bodyMedium?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _CreateError extends StatelessWidget {
  const new({required this.error, this.onRetry});

  final Object error;
  final VoidCallback? onRetry;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: AppSpacing.lg),
      child: Row(
        children: [
          Expanded(
            child: Text(
              errorMessage(error),
              style: theme.textTheme.bodyMedium?.copyWith(
                color: theme.colorScheme.error,
              ),
            ),
          ),
          if (onRetry != null)
            TextButton(
              style: TextButton.styleFrom(minimumSize: const Size(48, 48)),
              onPressed: onRetry,
              child: Text(context.l10n.commonRetry),
            ),
        ],
      ),
    );
  }
}

/// Giới hạn câu trả lời theo vài tài liệu của buổi (không chọn = tất cả).
class _DocChips extends StatelessWidget {
  const new({
    required this.docs,
    required this.selected,
    required this.onToggle,
    required this.onManage,
  });

  final List<LearningDocument> docs;
  final Set<String> selected;
  final ValueChanged<String> onToggle;
  final VoidCallback onManage;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Padding(
          padding: const EdgeInsets.only(left: AppSpacing.lg),
          child: Row(
            children: [
              Expanded(
                child: Text(
                  l10n.classroomAiDocsLabel,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: context.appColors.muted,
                  ),
                ),
              ),
              TextButton(
                style: TextButton.styleFrom(minimumSize: const Size(48, 48)),
                onPressed: onManage,
                child: Text(l10n.classroomAiDocsManage),
              ),
            ],
          ),
        ),
        SingleChildScrollView(
          scrollDirection: Axis.horizontal,
          padding: const EdgeInsets.symmetric(horizontal: AppSpacing.lg),
          child: Row(
            children: [
              for (final d in docs) ...[
                FilterChip(
                  label: ConstrainedBox(
                    constraints: const BoxConstraints(maxWidth: 180),
                    child: Text(d.title, overflow: TextOverflow.ellipsis),
                  ),
                  selected: selected.contains(d.id),
                  showCheckmark: false,
                  selectedColor: context.appColors.primarySoft,
                  onSelected: (_) => onToggle(d.id),
                ),
                const SizedBox(width: AppSpacing.sm),
              ],
            ],
          ),
        ),
      ],
    );
  }
}
