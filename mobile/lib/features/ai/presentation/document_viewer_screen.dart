import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_document.dart';
import 'package:tutorplatform/features/ai/domain/document_view.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/tro-giang/tai-lieu/:id`: xem nội dung tài liệu ngay trong app. Ghi chú
/// hiện toàn văn; PDF/DOCX hiện các đoạn đã trích dẫn (backend chưa có API
/// đọc toàn văn). Mở từ trích dẫn `[n]` thì cuộn tới và tô sáng đúng đoạn.
class DocumentViewerScreen extends ConsumerStatefulWidget {
  const new({required this.args, super.key});

  final DocumentViewArgs args;

  @override
  ConsumerState<DocumentViewerScreen> createState() =>
      _DocumentViewerScreenState();
}

class _DocumentViewerScreenState extends ConsumerState<DocumentViewerScreen> {
  final _scroll = ScrollController();
  final _search = TextEditingController();
  final _keys = <int, GlobalKey>{};
  Timer? _poll;
  int _current = 0;
  bool _didFocus = false;

  @override
  void dispose() {
    _poll?.cancel();
    _scroll.dispose();
    _search.dispose();
    super.dispose();
  }

  void _pollWhile({required bool working}) {
    if (!working) {
      _poll?.cancel();
      _poll = null;
    } else {
      _poll ??= Timer.periodic(
        const Duration(seconds: 5),
        (_) => ref.invalidate(documentViewProvider(widget.args)),
      );
    }
  }

  /// Chiều cao trung bình của các khối đã dựng (ước lượng khối chưa dựng).
  double _averageExtent() {
    var total = 0.0;
    var count = 0;
    for (final key in _keys.values) {
      final box = key.currentContext?.findRenderObject();
      if (box is RenderBox && box.hasSize) {
        total += box.size.height;
        count++;
      }
    }
    return count == 0 ? 140 : total / count;
  }

  /// Cuộn tới khối [index]: khối chưa dựng thì nhảy gần đúng rồi tinh chỉnh.
  void _scrollTo(int index, {int attempts = 12}) {
    final ctx = _keys[index]?.currentContext;
    if (ctx != null) {
      Scrollable.ensureVisible(
        ctx,
        alignment: 0.1,
        duration: const Duration(milliseconds: 200),
        curve: Curves.easeOut,
      ).ignore();
      return;
    }
    if (attempts <= 0 || !_scroll.hasClients) return;
    _scroll.jumpTo(
      (index * _averageExtent()).clamp(0, _scroll.position.maxScrollExtent),
    );
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) _scrollTo(index, attempts: attempts - 1);
    });
  }

  void _step(List<int> hits, int delta) {
    if (hits.isEmpty) return;
    setState(() => _current = (_current + delta) % hits.length);
    _scrollTo(hits[_current]);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final provider = documentViewProvider(widget.args);
    final view = ref.watch(provider);
    final data = view.value;
    _pollWhile(
      working:
          data != null &&
          (data.document.status == DocumentStatus.pending ||
              data.document.status == DocumentStatus.processing),
    );
    if (data != null &&
        data.document.status == DocumentStatus.ready &&
        !_didFocus &&
        data.focusIndex != null) {
      _didFocus = true;
      final at = data.focusIndex!;
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) _scrollTo(at);
      });
    }
    return Scaffold(
      appBar: AppBar(
        title: Text(
          data?.document.title ?? l10n.aiViewerFallbackTitle,
          overflow: TextOverflow.ellipsis,
        ),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () => context.canPop()
              ? context.pop()
              : context.go(AppRoutes.aiDocuments),
        ),
      ),
      body: SafeArea(
        child: view.when(
          loading: () => const _ViewerSkeleton(),
          error: (e, _) => AppException.from(e).status == 404
              ? EmptyState(
                  icon: AppIcons.fileText,
                  title: errorMessage(e),
                  actionLabel: l10n.commonBack,
                  onAction: () => context.canPop()
                      ? context.pop()
                      : context.go(AppRoutes.aiDocuments),
                )
              : ErrorState(error: e, onRetry: () => ref.invalidate(provider)),
          data: _body,
        ),
      ),
    );
  }

  Widget _body(DocumentViewData data) {
    final l10n = context.l10n;
    final doc = data.document;
    switch (doc.status) {
      case DocumentStatus.pending:
      case DocumentStatus.processing:
        return EmptyState(
          icon: AppIcons.hourglass,
          title: l10n.aiViewerProcessingTitle,
          message: l10n.aiViewerProcessingBody,
        );
      case DocumentStatus.failed:
        return EmptyState(
          icon: AppIcons.warningCircle,
          isError: true,
          title: l10n.aiViewerFailedTitle,
          message: errorCodeMessages[doc.errorCode] ?? ErrorMessages.generic,
        );
      case DocumentStatus.ready:
      case DocumentStatus.unknown:
        break;
    }
    if (data.blocks.isEmpty) {
      return Column(
        children: [
          if (data.focusMissing)
            _Note(text: l10n.aiViewerFocusMissing, warn: true),
          Expanded(
            child: EmptyState(
              icon: AppIcons.fileText,
              title: l10n.aiViewerEmptyTitle,
              message: l10n.aiViewerEmptyBody,
            ),
          ),
        ],
      );
    }
    final query = _search.text;
    final hits = searchMatches(data.blocks, query);
    final currentBlock = hits.isEmpty ? null : hits[_current % hits.length];
    final kind = switch (doc.kind) {
      DocumentKind.pdf => l10n.aiViewerKindPdf,
      DocumentKind.docx => l10n.aiViewerKindDocx,
      _ => l10n.aiViewerKindNote,
    };
    return Column(
      children: [
        if (data.partial) _Note(text: l10n.aiViewerPartialNote(kind)),
        if (data.focusMissing)
          _Note(text: l10n.aiViewerFocusMissing, warn: true),
        _SearchBar(
          controller: _search,
          hits: hits.length,
          current: hits.isEmpty ? 0 : _current % hits.length + 1,
          searching: query.trim().isNotEmpty,
          onChanged: (_) {
            setState(() => _current = 0);
            final first = searchMatches(data.blocks, _search.text);
            if (first.isNotEmpty) {
              WidgetsBinding.instance.addPostFrameCallback((_) {
                if (mounted) _scrollTo(first.first);
              });
            }
          },
          onPrev: () => _step(hits, -1 + hits.length),
          onNext: () => _step(hits, 1),
        ),
        Expanded(
          child: ListView.builder(
            controller: _scroll,
            padding: const EdgeInsets.fromLTRB(
              AppSpacing.lg,
              AppSpacing.sm,
              AppSpacing.lg,
              AppSpacing.xl,
            ),
            itemCount: data.blocks.length,
            itemBuilder: (context, i) => KeyedSubtree(
              key: _keys.putIfAbsent(i, GlobalKey.new),
              child: _BlockTile(
                block: data.blocks[i],
                query: query.trim(),
                isCurrentHit: currentBlock == i,
              ),
            ),
          ),
        ),
      ],
    );
  }
}

class _ViewerSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => const Padding(
    padding: EdgeInsets.all(AppSpacing.lg),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Skeleton(height: 48),
        SizedBox(height: AppSpacing.lg),
        Skeleton(height: 14),
        SizedBox(height: AppSpacing.sm),
        Skeleton(height: 14),
        SizedBox(height: AppSpacing.sm),
        Skeleton(width: 200, height: 14),
      ],
    ),
  );
}

class _Note extends StatelessWidget {
  const new({required this.text, this.warn = false});

  final String text;
  final bool warn;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    return Padding(
      padding: const EdgeInsets.fromLTRB(
        AppSpacing.lg,
        AppSpacing.sm,
        AppSpacing.lg,
        0,
      ),
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: theme.colorScheme.surface,
          border: Border(
            left: BorderSide(
              color: warn ? colors.warning : theme.colorScheme.primary,
              width: 2,
            ),
            top: BorderSide(color: theme.colorScheme.outline),
            right: BorderSide(color: theme.colorScheme.outline),
            bottom: BorderSide(color: theme.colorScheme.outline),
          ),
        ),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.md),
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Icon(AppIcons.info, size: 20, color: colors.muted),
              const SizedBox(width: AppSpacing.md),
              Expanded(child: Text(text, style: theme.textTheme.bodySmall)),
            ],
          ),
        ),
      ),
    );
  }
}

class _SearchBar extends StatelessWidget {
  const new({
    required this.controller,
    required this.hits,
    required this.current,
    required this.searching,
    required this.onChanged,
    required this.onPrev,
    required this.onNext,
  });

  final TextEditingController controller;
  final int hits;
  final int current;
  final bool searching;
  final ValueChanged<String> onChanged;
  final VoidCallback onPrev;
  final VoidCallback onNext;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    return Padding(
      padding: const EdgeInsets.fromLTRB(
        AppSpacing.lg,
        AppSpacing.md,
        AppSpacing.lg,
        0,
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          TextField(
            controller: controller,
            onChanged: onChanged,
            textInputAction: TextInputAction.search,
            decoration: InputDecoration(
              hintText: l10n.aiViewerSearchHint,
              prefixIcon: Icon(AppIcons.magnifyingGlass, color: muted),
              suffixIcon: searching
                  ? IconButton(
                      tooltip: l10n.aiViewerSearchClear,
                      constraints: const BoxConstraints(
                        minWidth: 48,
                        minHeight: 48,
                      ),
                      icon: Icon(AppIcons.close, color: muted),
                      onPressed: () {
                        controller.clear();
                        onChanged('');
                      },
                    )
                  : null,
            ),
          ),
          if (searching)
            Row(
              children: [
                Expanded(
                  child: Text(
                    hits == 0
                        ? l10n.aiViewerSearchNone
                        : l10n.aiViewerSearchCount('$current', '$hits'),
                    style: theme.textTheme.bodySmall?.copyWith(color: muted),
                  ),
                ),
                IconButton(
                  tooltip: l10n.aiViewerPrev,
                  constraints: const BoxConstraints(
                    minWidth: 48,
                    minHeight: 48,
                  ),
                  icon: const Icon(AppIcons.caretLeft),
                  onPressed: hits == 0 ? null : onPrev,
                ),
                IconButton(
                  tooltip: l10n.aiViewerNext,
                  constraints: const BoxConstraints(
                    minWidth: 48,
                    minHeight: 48,
                  ),
                  icon: const Icon(AppIcons.caretRight),
                  onPressed: hits == 0 ? null : onNext,
                ),
              ],
            ),
        ],
      ),
    );
  }
}

class _BlockTile extends StatelessWidget {
  const new({
    required this.block,
    required this.query,
    required this.isCurrentHit,
  });

  final ViewerBlock block;
  final String query;
  final bool isCurrentHit;

  List<TextSpan> _spans(TextStyle? base, Color hit) {
    if (query.isEmpty) return [TextSpan(text: block.text, style: base)];
    final lower = block.text.toLowerCase();
    final q = query.toLowerCase();
    final out = <TextSpan>[];
    var from = 0;
    while (true) {
      final at = lower.indexOf(q, from);
      if (at < 0) break;
      if (at > from) {
        out.add(TextSpan(text: block.text.substring(from, at), style: base));
      }
      out.add(
        TextSpan(
          text: block.text.substring(at, at + q.length),
          style: base?.copyWith(backgroundColor: hit),
        ),
      );
      from = at + q.length;
    }
    if (from < block.text.length) {
      out.add(TextSpan(text: block.text.substring(from), style: base));
    }
    return out;
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final cited = block.cited;
    final label = [
      if (block.page != null) l10n.aiCitationPage('${block.page}'),
      ?block.section,
    ].join(' · ');
    return Padding(
      padding: const EdgeInsets.only(top: AppSpacing.md),
      child: DecoratedBox(
        key: cited ? const Key('viewer-cited') : null,
        decoration: BoxDecoration(
          color: cited ? colors.primarySoft : null,
          border: Border(
            left: BorderSide(
              color: cited || isCurrentHit
                  ? theme.colorScheme.primary
                  : Colors.transparent,
              width: 3,
            ),
          ),
        ),
        child: Padding(
          padding: const EdgeInsets.symmetric(
            horizontal: AppSpacing.md,
            vertical: AppSpacing.sm,
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              if (cited)
                Padding(
                  padding: const EdgeInsets.only(bottom: AppSpacing.xs),
                  child: Text(
                    l10n.aiViewerCited,
                    style: theme.textTheme.labelMedium?.copyWith(
                      color: theme.colorScheme.primary,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                ),
              if (label.isNotEmpty)
                Padding(
                  padding: const EdgeInsets.only(bottom: AppSpacing.xs),
                  child: Text(
                    label,
                    style: theme.textTheme.bodySmall?.copyWith(
                      color: colors.muted,
                    ),
                  ),
                ),
              Text.rich(
                TextSpan(
                  children: _spans(
                    theme.textTheme.bodyLarge?.copyWith(height: 1.6),
                    colors.accent.withValues(alpha: 0.35),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
