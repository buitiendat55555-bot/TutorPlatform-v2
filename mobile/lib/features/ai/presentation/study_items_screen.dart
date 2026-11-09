import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/paged_list_view.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/application/ai_tools_controllers.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_document.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';
import 'package:tutorplatform/l10n/l10n.dart';

extension StudyKindLabels on AppStrings {
  String studyKindLabel(StudyItemKind k) => switch (k) {
    StudyItemKind.quiz => aiKindQuiz,
    StudyItemKind.flashcards => aiKindFlashcards,
    StudyItemKind.summary => aiKindSummary,
    StudyItemKind.studyPlan => aiKindPlan,
    StudyItemKind.unknown => '',
  };
}

IconData studyKindIcon(StudyItemKind k) => switch (k) {
  StudyItemKind.quiz => AppIcons.listChecks,
  StudyItemKind.flashcards => AppIcons.cards,
  StudyItemKind.summary => AppIcons.fileText,
  _ => AppIcons.calendarCheck,
};

/// `/tro-giang/on-tap`: nội dung ôn tập đã tạo (trắc nghiệm, thẻ ghi nhớ,
/// tóm tắt, kế hoạch) + tạo mới.
class StudyItemsScreen extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final items = ref.watch(studyItemsProvider);
    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.aiStudyTitle),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go('/tro-giang'),
        ),
      ),
      body: SafeArea(
        child: Column(
          children: [
            Padding(
              padding: const EdgeInsets.all(AppSpacing.lg),
              child: SizedBox(
                width: double.infinity,
                child: FilledButton.icon(
                  onPressed: () => unawaited(showGenerateSheet(context)),
                  icon: const Icon(AppIcons.sparkle),
                  label: Text(l10n.aiStudyCreate),
                ),
              ),
            ),
            Expanded(
              child: items.when(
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
                  onRetry: () => ref.invalidate(studyItemsProvider),
                ),
                data: (d) => d.items.isEmpty
                    ? EmptyState(
                        icon: AppIcons.cards,
                        title: l10n.aiStudyEmptyTitle,
                        message: l10n.aiStudyEmptyBody,
                      )
                    : PagedListView<StudyItemSummary>(
                        items: d.items,
                        hasMore: d.hasMore,
                        onLoadMore: () =>
                            ref.read(studyItemsProvider.notifier).loadMore(),
                        onRefresh: () =>
                            ref.read(studyItemsProvider.notifier).refresh(),
                        itemBuilder: (context, it) => Card(
                          clipBehavior: Clip.antiAlias,
                          child: ListTile(
                            minTileHeight: 64,
                            leading: Icon(
                              studyKindIcon(it.kind),
                              color: Theme.of(context).colorScheme.primary,
                            ),
                            title: Text(
                              it.title,
                              maxLines: 2,
                              overflow: TextOverflow.ellipsis,
                            ),
                            subtitle: Text(
                              '${l10n.studyKindLabel(it.kind)} · '
                              '${l10n.aiItemCount('${it.itemCount}')}',
                            ),
                            trailing: const Icon(AppIcons.caretRight, size: 20),
                            onTap: () =>
                                context.push('${AppRoutes.aiStudy}/${it.id}'),
                          ),
                        ),
                      ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

Future<void> showGenerateSheet(BuildContext context) =>
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => const GenerateSheet(),
    );

/// Sheet tạo bài ôn tập: loại, chủ đề, tài liệu nguồn. Sinh chậm nên có
/// tiến trình và nút Huỷ (ngắt kết nối).
class GenerateSheet extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<GenerateSheet> createState() => _GenerateSheetState();
}

class _GenerateSheetState extends ConsumerState<GenerateSheet> {
  StudyItemKind _kind = StudyItemKind.quiz;
  final _topic = TextEditingController();
  final Set<String> _docs = {};
  String? _error;

  @override
  void dispose() {
    _topic.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final l10n = context.l10n;
    final topic = _topic.text.trim();
    if (topic.isEmpty && _docs.isEmpty) {
      setState(() => _error = l10n.aiGenNeedSource);
      return;
    }
    setState(() => _error = null);
    final nav = Navigator.of(context);
    final router = GoRouter.of(context);
    final item = await ref
        .read(generateControllerProvider.notifier)
        .run(
          kind: _kind,
          documentIds: _docs.toList(),
          topic: topic.isEmpty ? null : topic,
        );
    if (item != null) {
      nav.pop();
      unawaited(router.push('${AppRoutes.aiStudy}/${item.id}'));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final gen = ref.watch(generateControllerProvider);
    final busy = gen is AsyncLoading;
    final docs = ref
        .watch(aiDocumentsProvider(null))
        .value
        ?.items
        .where((d) => d.status == DocumentStatus.ready)
        .toList();
    return SafeArea(
      child: Padding(
        padding: EdgeInsets.only(
          left: AppSpacing.xl,
          right: AppSpacing.xl,
          bottom: MediaQuery.viewInsetsOf(context).bottom + AppSpacing.xl,
        ),
        child: SingleChildScrollView(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            mainAxisSize: MainAxisSize.min,
            children: [
              Text(l10n.aiGenTitle, style: theme.textTheme.titleLarge),
              const SizedBox(height: AppSpacing.lg),
              Wrap(
                spacing: AppSpacing.sm,
                children: [
                  for (final k in [
                    StudyItemKind.quiz,
                    StudyItemKind.flashcards,
                  ])
                    ChoiceChip(
                      label: Text(l10n.studyKindLabel(k)),
                      selected: _kind == k,
                      showCheckmark: false,
                      onSelected: busy
                          ? null
                          : (_) => setState(() => _kind = k),
                    ),
                ],
              ),
              const SizedBox(height: AppSpacing.lg),
              TextField(
                controller: _topic,
                enabled: !busy,
                maxLength: 200,
                decoration: InputDecoration(
                  labelText: l10n.aiGenTopic,
                  hintText: l10n.aiGenTopicHint,
                  counterText: '',
                ),
              ),
              const SizedBox(height: AppSpacing.lg),
              Text(l10n.aiGenDocs, style: theme.textTheme.titleSmall),
              if (docs == null || docs.isEmpty)
                Padding(
                  padding: const EdgeInsets.only(top: AppSpacing.sm),
                  child: Text(
                    l10n.aiGenNoDocs,
                    style: theme.textTheme.bodySmall?.copyWith(
                      color: context.appColors.muted,
                    ),
                  ),
                )
              else
                for (final d in docs)
                  CheckboxListTile(
                    contentPadding: EdgeInsets.zero,
                    dense: true,
                    value: _docs.contains(d.id),
                    title: Text(
                      d.title,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                    onChanged: busy
                        ? null
                        : (v) => setState(
                            () => v ?? false
                                ? _docs.add(d.id)
                                : _docs.remove(d.id),
                          ),
                  ),
              if (_error != null || gen is AsyncError)
                Padding(
                  padding: const EdgeInsets.only(top: AppSpacing.md),
                  child: Text(
                    _error ?? errorMessage((gen! as AsyncError).error),
                    style: TextStyle(color: theme.colorScheme.error),
                  ),
                ),
              const SizedBox(height: AppSpacing.lg),
              if (busy) ...[
                const LinearProgressIndicator(minHeight: 3),
                const SizedBox(height: AppSpacing.sm),
                Text(l10n.aiGenCreating, style: theme.textTheme.bodySmall),
                const SizedBox(height: AppSpacing.md),
                OutlinedButton(
                  onPressed: ref
                      .read(generateControllerProvider.notifier)
                      .cancel,
                  child: Text(l10n.commonCancel),
                ),
              ] else
                SizedBox(
                  width: double.infinity,
                  child: FilledButton(
                    onPressed: _submit,
                    child: Text(l10n.aiGenSubmit),
                  ),
                ),
            ],
          ),
        ),
      ),
    );
  }
}
