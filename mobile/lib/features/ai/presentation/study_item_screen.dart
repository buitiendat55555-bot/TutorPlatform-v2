import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/flashcard_view.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/quiz_view.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/study_content_views.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/tro-giang/on-tap/:id`: làm quiz, lật thẻ, xem tóm tắt hoặc kế hoạch.
class StudyItemScreen extends ConsumerWidget {
  const new({required this.itemId, super.key});

  final String itemId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final item = ref.watch(studyItemProvider(itemId));
    return Scaffold(
      appBar: AppBar(
        title: Text(
          item.value?.title ?? l10n.aiStudyTitle,
          overflow: TextOverflow.ellipsis,
        ),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go(AppRoutes.aiStudy),
        ),
      ),
      body: SafeArea(
        child: item.when(
          loading: () => const Padding(
            padding: EdgeInsets.all(16),
            child: Skeleton(height: 160),
          ),
          error: (e, _) => AppException.from(e).status == 404
              ? EmptyState(
                  icon: AppIcons.cards,
                  title: l10n.aiStudyEmptyTitle,
                  actionLabel: l10n.commonBack,
                  onAction: () => context.go(AppRoutes.aiStudy),
                )
              : ErrorState(
                  error: e,
                  onRetry: () => ref.invalidate(studyItemProvider(itemId)),
                ),
          data: (it) => switch (it.kind) {
            StudyItemKind.quiz when (it.quiz?.questions.isNotEmpty ?? false) =>
              QuizView(item: it),
            StudyItemKind.flashcards
                when (it.flashcards?.cards.isNotEmpty ?? false) =>
              FlashcardView(deck: it.flashcards!, deckId: it.id),
            StudyItemKind.summary when it.summary != null => SummaryView(
              summary: it.summary!,
            ),
            StudyItemKind.studyPlan when it.studyPlan != null => StudyPlanView(
              plan: it.studyPlan!,
            ),
            _ => EmptyState(
              icon: AppIcons.cards,
              title: l10n.aiStudyEmptyTitle,
            ),
          },
        ),
      ),
    );
  }
}
