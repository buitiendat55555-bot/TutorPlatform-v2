import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Làm quiz: một câu một màn, lựa chọn là thẻ cao 56dp, thanh tiến độ mảnh,
/// nút dính đáy. Chấm ở server (`quiz-attempts`); đúng/sai luôn có chữ.
class QuizView extends ConsumerStatefulWidget {
  const new({required this.item, super.key});

  final StudyItem item;

  @override
  ConsumerState<QuizView> createState() => _QuizViewState();
}

class _QuizViewState extends ConsumerState<QuizView> {
  late List<int> _answers;
  int _index = 0;
  QuizAttempt? _attempt;
  bool _submitting = false;
  String? _error;

  List<QuizQuestion> get _questions => widget.item.quiz?.questions ?? const [];

  @override
  void initState() {
    super.initState();
    _reset(keepAttempt: true);
  }

  void _reset({bool keepAttempt = false}) {
    _answers = List<int>.filled(_questions.length, -1);
    _index = 0;
    _error = null;
    _attempt = keepAttempt ? widget.item.lastAttempt : null;
  }

  Future<void> _submit() async {
    setState(() {
      _submitting = true;
      _error = null;
    });
    try {
      final attempt = await ref
          .read(aiRepositoryProvider)
          .submitQuiz(widget.item.id, _answers);
      if (mounted) setState(() => _attempt = attempt);
    } on Object catch (e) {
      if (mounted) setState(() => _error = errorMessage(e));
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final attempt = _attempt;
    if (attempt != null) {
      return _QuizResult(
        questions: _questions,
        attempt: attempt,
        onRetry: () => setState(_reset),
      );
    }
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final q = _questions[_index];
    final last = _index == _questions.length - 1;
    return Column(
      children: [
        LinearProgressIndicator(
          value: (_index + 1) / _questions.length,
          minHeight: 3,
          backgroundColor: theme.colorScheme.outline,
        ),
        Expanded(
          child: ListView(
            padding: const EdgeInsets.all(AppSpacing.lg),
            children: [
              Text(
                l10n.aiQuizProgress('${_index + 1}', '${_questions.length}'),
                style: theme.textTheme.bodySmall?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
              const SizedBox(height: AppSpacing.sm),
              MathText(q.question, style: theme.textTheme.titleLarge),
              const SizedBox(height: AppSpacing.lg),
              for (var i = 0; i < q.options.length; i++)
                Padding(
                  padding: const EdgeInsets.only(bottom: AppSpacing.sm),
                  child: _OptionTile(
                    letter: String.fromCharCode(65 + i),
                    text: q.options[i],
                    selected: _answers[_index] == i,
                    onTap: () => setState(() => _answers[_index] = i),
                  ),
                ),
              if (_error != null)
                Padding(
                  padding: const EdgeInsets.only(top: AppSpacing.sm),
                  child: Text(
                    _error!,
                    style: TextStyle(color: theme.colorScheme.error),
                  ),
                ),
            ],
          ),
        ),
        SafeArea(
          top: false,
          child: Padding(
            padding: const EdgeInsets.all(AppSpacing.lg),
            child: SizedBox(
              width: double.infinity,
              child: FilledButton(
                onPressed: _submitting
                    ? null
                    : () {
                        if (last) {
                          unawaited(_submit());
                        } else {
                          setState(() => _index++);
                        }
                      },
                child: Text(last ? l10n.aiQuizSubmit : l10n.aiQuizNext),
              ),
            ),
          ),
        ),
      ],
    );
  }
}

class _OptionTile extends StatelessWidget {
  const new({
    required this.letter,
    required this.text,
    required this.selected,
    required this.onTap,
  });

  final String letter;
  final String text;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final color = selected
        ? theme.colorScheme.primary
        : theme.colorScheme.outline;
    return Semantics(
      button: true,
      selected: selected,
      child: Material(
        color: selected
            ? context.appColors.primarySoft
            : theme.colorScheme.surface,
        borderRadius: BorderRadius.circular(AppRadius.card),
        child: InkWell(
          borderRadius: BorderRadius.circular(AppRadius.card),
          onTap: onTap,
          child: Container(
            constraints: const BoxConstraints(minHeight: 56),
            padding: const EdgeInsets.symmetric(
              horizontal: AppSpacing.lg,
              vertical: AppSpacing.md,
            ),
            decoration: BoxDecoration(
              borderRadius: BorderRadius.circular(AppRadius.card),
              border: Border.all(color: color, width: selected ? 2 : 1),
            ),
            child: Row(
              children: [
                Text(
                  letter,
                  style: theme.textTheme.titleSmall?.copyWith(
                    color: theme.colorScheme.primary,
                  ),
                ),
                const SizedBox(width: AppSpacing.md),
                Expanded(
                  child: MathText(text, style: theme.textTheme.bodyLarge),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _QuizResult extends StatelessWidget {
  const new({
    required this.questions,
    required this.attempt,
    required this.onRetry,
  });

  final List<QuizQuestion> questions;
  final QuizAttempt attempt;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        Text(
          l10n.aiQuizScore('${attempt.score}', '${attempt.total}'),
          style: theme.textTheme.headlineSmall,
        ),
        const SizedBox(height: AppSpacing.lg),
        for (var i = 0; i < questions.length && i < attempt.results.length; i++)
          _ResultCard(
            index: i + 1,
            question: questions[i],
            result: attempt.results[i],
            okColor: colors.success,
            badColor: theme.colorScheme.error,
          ),
        const SizedBox(height: AppSpacing.sm),
        OutlinedButton(onPressed: onRetry, child: Text(l10n.aiQuizRetry)),
      ],
    );
  }
}

class _ResultCard extends StatelessWidget {
  const new({
    required this.index,
    required this.question,
    required this.result,
    required this.okColor,
    required this.badColor,
  });

  final int index;
  final QuizQuestion question;
  final QuizAnswerResult result;
  final Color okColor;
  final Color badColor;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final skipped = result.chosen < 0;
    final label = skipped
        ? l10n.aiQuizSkipped
        : (result.correct ? l10n.aiQuizCorrect : l10n.aiQuizWrong);
    final color = result.correct ? okColor : badColor;
    final answer =
        result.correctIndex >= 0 &&
            result.correctIndex < question.options.length
        ? question.options[result.correctIndex]
        : '';
    return Padding(
      padding: const EdgeInsets.only(bottom: AppSpacing.md),
      child: Card(
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Icon(
                    result.correct
                        ? AppIcons.checkCircle
                        : AppIcons.warningCircle,
                    size: 20,
                    color: color,
                  ),
                  const SizedBox(width: AppSpacing.sm),
                  // Đúng/sai luôn có chữ, không chỉ màu.
                  Text(
                    label,
                    style: theme.textTheme.labelLarge?.copyWith(color: color),
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.sm),
              MathText(
                '$index. ${question.question}',
                style: theme.textTheme.titleSmall,
              ),
              if (!result.correct && answer.isNotEmpty) ...[
                const SizedBox(height: AppSpacing.xs),
                MathText(l10n.aiQuizCorrectAnswer(answer)),
              ],
              if (result.explanation.isNotEmpty) ...[
                const SizedBox(height: AppSpacing.xs),
                MathText(
                  result.explanation,
                  style: theme.textTheme.bodyMedium?.copyWith(
                    color: context.appColors.muted,
                  ),
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}
