import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Bottom sheet nguồn trích dẫn: tên tài liệu (serif), trang và đoạn trích
/// (văn bản thuần). Đoạn đầy đủ lấy từ `GET /api/ai/documents/{id}/chunks/{id}`;
/// trong lúc tải hiện `snippet` của sự kiện SSE nếu có.
Future<void> showCitationSheet(BuildContext context, AiCitation citation) =>
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => CitationSheet(citation: citation),
    );

class CitationSheet extends ConsumerWidget {
  const new({required this.citation, super.key});

  final AiCitation citation;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final chunk = ref.watch(
      chunkProvider((citation.documentId, citation.chunkId)),
    );
    final page = chunk.value?.page ?? citation.page;
    return SafeArea(
      child: ConstrainedBox(
        constraints: BoxConstraints(
          maxHeight: MediaQuery.sizeOf(context).height * .7,
        ),
        child: SingleChildScrollView(
          padding: const EdgeInsets.fromLTRB(
            AppSpacing.xl,
            0,
            AppSpacing.xl,
            AppSpacing.xl,
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            mainAxisSize: MainAxisSize.min,
            children: [
              Text(
                chunk.value?.documentTitle ?? citation.title,
                style: theme.textTheme.titleLarge,
              ),
              if (page != null) ...[
                const SizedBox(height: AppSpacing.xs),
                Text(
                  l10n.aiCitationPage('$page'),
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: context.appColors.muted,
                  ),
                ),
              ],
              const SizedBox(height: AppSpacing.lg),
              chunk.when(
                loading: () => citation.snippet != null
                    ? Text(citation.snippet!, style: theme.textTheme.bodyMedium)
                    : const Column(
                        children: [
                          Skeleton(height: 14),
                          SizedBox(height: AppSpacing.sm),
                          Skeleton(height: 14),
                          SizedBox(height: AppSpacing.sm),
                          Skeleton(width: 140, height: 14),
                        ],
                      ),
                error: (_, _) => Text(
                  citation.snippet ?? l10n.aiCitationFailed,
                  style: theme.textTheme.bodyMedium,
                ),
                data: (c) => Text(c.content, style: theme.textTheme.bodyMedium),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
