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
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/data/document_picker.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_document.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/tro-giang/tai-lieu`: tài liệu học (nguồn RAG) của tôi hoặc của một buổi.
class DocumentsScreen extends ConsumerStatefulWidget {
  const new({this.bookingId, super.key});

  final String? bookingId;

  @override
  ConsumerState<DocumentsScreen> createState() => _DocumentsScreenState();
}

class _DocumentsScreenState extends ConsumerState<DocumentsScreen> {
  bool _uploading = false;

  Future<void> _upload() async {
    final l10n = context.l10n;
    final messenger = ScaffoldMessenger.of(context);
    setState(() => _uploading = true);
    try {
      final picked = await ref.read(documentPickerProvider).pick();
      if (picked == null) return;
      await ref
          .read(aiRepositoryProvider)
          .uploadDocument(
            bytes: picked.bytes,
            fileName: picked.name,
            bookingId: widget.bookingId,
          );
      ref.invalidate(aiDocumentsProvider(widget.bookingId));
      messenger.showSnackBar(SnackBar(content: Text(l10n.aiDocUploaded)));
    } on Object catch (e) {
      messenger.showSnackBar(SnackBar(content: Text(errorMessage(e))));
    } finally {
      if (mounted) setState(() => _uploading = false);
    }
  }

  Future<void> _delete(LearningDocument d) async {
    final l10n = context.l10n;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(d.title),
        content: Text(l10n.aiDocDeleteConfirm),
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
      await ref
          .read(aiDocumentsProvider(widget.bookingId).notifier)
          .remove(d.id);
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
    final provider = aiDocumentsProvider(widget.bookingId);
    final docs = ref.watch(provider);
    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.aiDocsTitle),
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
                  onPressed: _uploading ? null : _upload,
                  icon: const Icon(AppIcons.uploadSimple),
                  label: Text(l10n.aiDocsUpload),
                ),
              ),
            ),
            Expanded(
              child: docs.when(
                loading: () => const Padding(
                  padding: EdgeInsets.all(AppSpacing.lg),
                  child: Column(
                    children: [
                      Skeleton(height: 72),
                      SizedBox(height: AppSpacing.md),
                      Skeleton(height: 72),
                    ],
                  ),
                ),
                error: (e, _) => ErrorState(
                  error: e,
                  onRetry: () => ref.invalidate(provider),
                ),
                data: (d) => d.items.isEmpty
                    ? EmptyState(
                        icon: AppIcons.fileText,
                        title: l10n.aiDocsEmptyTitle,
                        message: l10n.aiDocsEmptyBody,
                      )
                    : PagedListView<LearningDocument>(
                        items: d.items,
                        hasMore: d.hasMore,
                        onLoadMore: () =>
                            ref.read(provider.notifier).loadMore(),
                        onRefresh: () => ref.read(provider.notifier).refresh(),
                        itemBuilder: (context, doc) => _DocumentTile(
                          doc: doc,
                          onDelete: doc.canDelete ? () => _delete(doc) : null,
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

class _DocumentTile extends StatelessWidget {
  const new({required this.doc, this.onDelete});

  final LearningDocument doc;
  final VoidCallback? onDelete;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final (label, tone) = switch (doc.status) {
      DocumentStatus.ready => (l10n.aiDocReady, BadgeTone.success),
      DocumentStatus.processing => (l10n.aiDocProcessing, BadgeTone.info),
      DocumentStatus.failed => (l10n.aiDocFailed, BadgeTone.danger),
      _ => (l10n.aiDocPending, BadgeTone.neutral),
    };
    return Card(
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () =>
            unawaited(context.push<void>(AppRoutes.aiDocumentViewer(doc.id))),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Icon(AppIcons.fileText, color: theme.colorScheme.primary),
              const SizedBox(width: AppSpacing.md),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      doc.title,
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: theme.textTheme.titleSmall,
                    ),
                    const SizedBox(height: AppSpacing.xs),
                    Wrap(
                      spacing: AppSpacing.sm,
                      runSpacing: AppSpacing.xs,
                      crossAxisAlignment: WrapCrossAlignment.center,
                      children: [
                        StatusBadge(label: label, tone: tone),
                        if (doc.status == DocumentStatus.ready)
                          Text(
                            l10n.aiDocMeta(
                              '${doc.pageCount}',
                              '${doc.chunkCount}',
                            ),
                            style: theme.textTheme.bodySmall?.copyWith(
                              color: muted,
                            ),
                          ),
                      ],
                    ),
                    if (doc.status == DocumentStatus.failed &&
                        doc.errorCode != null)
                      Padding(
                        padding: const EdgeInsets.only(top: AppSpacing.xs),
                        child: Text(
                          errorCodeMessages[doc.errorCode] ??
                              ErrorMessages.generic,
                          style: theme.textTheme.bodySmall?.copyWith(
                            color: theme.colorScheme.error,
                          ),
                        ),
                      ),
                  ],
                ),
              ),
              if (onDelete != null)
                IconButton(
                  tooltip: l10n.commonDelete,
                  constraints: const BoxConstraints(
                    minWidth: 48,
                    minHeight: 48,
                  ),
                  icon: Icon(AppIcons.trash, color: muted),
                  onPressed: onDelete,
                ),
            ],
          ),
        ),
      ),
    );
  }
}
