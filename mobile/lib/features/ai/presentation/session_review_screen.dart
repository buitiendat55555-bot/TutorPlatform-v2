import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/stage_switcher.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/ai/data/session_review_api.dart';
import 'package:tutorplatform/features/ai/domain/session_review.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/local_badge.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// "Ôn lại buổi học" (Đợt 7): từ lời giảng Whisper + tóm tắt của MỘT buổi đã
/// xong, trợ giảng cục bộ soạn thẻ ghi nhớ và vài câu trắc nghiệm. Kết quả là
/// hai `StudyItem` thường, mở bằng màn thẻ/quiz sẵn có.
class SessionReviewScreen extends ConsumerStatefulWidget {
  const new({required this.sessionId, this.title, super.key});

  final String sessionId;

  /// Môn · ngày của buổi (từ màn gọi), chỉ để hiển thị.
  final String? title;

  @override
  ConsumerState<SessionReviewScreen> createState() =>
      _SessionReviewScreenState();
}

class _SessionReviewScreenState extends ConsumerState<SessionReviewScreen> {
  late final SessionReviewController _controller = SessionReviewController(
    repository: ref.read(sessionReviewRepositoryProvider),
    sessionId: widget.sessionId,
    now: ref.read(nowProvider),
  )..addListener(_onChange);

  SessionReviewStage _lastStage = SessionReviewStage.intro;

  @override
  void initState() {
    super.initState();
    // Rời màn rồi quay lại (hoặc bấm thông báo): nối tiếp việc đang soạn/đã xong.
    unawaited(_controller.resume());
  }

  void _onChange() {
    final stage = _controller.state.stage;
    if (stage == SessionReviewStage.done && _lastStage != stage) {
      unawaited(HapticFeedback.mediumImpact());
    }
    _lastStage = stage;
  }

  @override
  void dispose() {
    _controller
      ..removeListener(_onChange)
      ..dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Scaffold(
      appBar: AppBar(
        leading: IconButton(
          tooltip: MaterialLocalizations.of(context).backButtonTooltip,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () => context.canPop()
              ? context.pop()
              : context.go(AppRoutes.aiAssistant),
        ),
        title: Text(l10n.lessonReviewTitle),
      ),
      body: SafeArea(
        child: ListenableBuilder(
          listenable: _controller,
          builder: (context, _) {
            final s = _controller.state;
            return StageSwitcher(
              stageKey: s.stage,
              child: switch (s.stage) {
                SessionReviewStage.intro => _Intro(
                  title: widget.title,
                  error: s.error,
                  onCreate: () => unawaited(_controller.create()),
                ),
                SessionReviewStage.generating => _Generating(
                  startedAt: s.startedAt,
                  step: s.step,
                  queuePosition: s.queuePosition,
                  fastMode: s.fastMode,
                ),
                SessionReviewStage.done => _Done(review: s.review!),
              },
            );
          },
        ),
      ),
    );
  }
}

class _Intro extends StatelessWidget {
  const new({required this.title, required this.error, required this.onCreate});

  final String? title;
  final Object? error;
  final VoidCallback onCreate;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final failure = error;
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        const Align(alignment: Alignment.centerLeft, child: LocalBadge()),
        const SizedBox(height: AppSpacing.lg),
        if (title case final t?) ...[
          Text(
            t,
            style: theme.textTheme.labelLarge?.copyWith(
              color: theme.colorScheme.primary,
            ),
          ),
          const SizedBox(height: AppSpacing.xs),
        ],
        Text(l10n.lessonReviewHeadline, style: theme.textTheme.headlineSmall),
        const SizedBox(height: AppSpacing.sm),
        Text(
          l10n.lessonReviewIntro,
          style: theme.textTheme.bodyMedium?.copyWith(color: muted),
        ),
        const SizedBox(height: AppSpacing.xl),
        // Hai ô cao bằng nhau dù chữ một ô xuống dòng.
        IntrinsicHeight(
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Expanded(
                child: _Promise(
                  icon: AppIcons.cards,
                  text: l10n.lessonReviewGetCards,
                ),
              ),
              const SizedBox(width: AppSpacing.md),
              Expanded(
                child: _Promise(
                  icon: AppIcons.listChecks,
                  text: l10n.lessonReviewGetQuiz,
                ),
              ),
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        if (failure != null) ...[
          _ErrorNotice(text: errorMessage(failure)),
          const SizedBox(height: AppSpacing.lg),
        ],
        FilledButton.icon(
          onPressed: onCreate,
          icon: const Icon(AppIcons.sparkle),
          label: Text(l10n.lessonReviewCreate),
        ),
        const SizedBox(height: AppSpacing.md),
        Text(
          l10n.lessonReviewPrivacy,
          textAlign: TextAlign.center,
          style: theme.textTheme.bodySmall?.copyWith(color: muted),
        ),
      ],
    );
  }
}

/// Ô "sẽ nhận được": biểu tượng trên, chữ dưới.
class _Promise extends StatelessWidget {
  const new({required this.icon, required this.text});

  final IconData icon;
  final String text;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Container(
      padding: const EdgeInsets.all(AppSpacing.md),
      decoration: BoxDecoration(
        color: theme.colorScheme.primary.withValues(alpha: 0.06),
        borderRadius: BorderRadius.circular(AppRadius.card),
        border: Border.all(
          color: theme.colorScheme.primary.withValues(alpha: 0.18),
        ),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Icon(icon, color: theme.colorScheme.primary, size: 24),
          const SizedBox(height: AppSpacing.sm),
          Text(text, style: theme.textTheme.titleSmall),
        ],
      ),
    );
  }
}

class _ErrorNotice extends StatelessWidget {
  const new({required this.text});

  final String text;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final tone = theme.colorScheme.error;
    return Container(
      padding: const EdgeInsets.all(AppSpacing.md),
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(AppRadius.control),
        border: Border.all(color: tone.withValues(alpha: 0.5)),
        color: tone.withValues(alpha: 0.08),
      ),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Icon(AppIcons.warningCircle, color: tone, size: 20),
          const SizedBox(width: AppSpacing.sm),
          Expanded(child: Text(text, style: theme.textTheme.bodyMedium)),
        ],
      ),
    );
  }
}

/// Đang soạn: các bước THẬT của máy chủ (đọc lời giảng → soạn thẻ → soạn quiz;
/// bước đang làm có vòng quay, bước xong có dấu tích) + đồng hồ "Đã chờ …".
/// Việc chạy nền nên rời màn vẫn được — có thông báo khi xong.
class _Generating extends StatelessWidget {
  const new({
    required this.startedAt,
    required this.step,
    required this.queuePosition,
    this.fastMode = false,
  });

  final DateTime? startedAt;
  final ReviewStep step;
  final int queuePosition;
  final bool fastMode;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final reduce = MediaQuery.disableAnimationsOf(context);
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        const SizedBox(height: AppSpacing.xl),
        Center(child: _Pulse(animate: !reduce)),
        const SizedBox(height: AppSpacing.xl),
        Text(
          l10n.lessonReviewGenerating,
          textAlign: TextAlign.center,
          style: theme.textTheme.titleMedium,
        ),
        const SizedBox(height: AppSpacing.xs),
        Text(
          fastMode
              ? l10n.lessonReviewGeneratingHintFast
              : l10n.lessonReviewGeneratingHint,
          textAlign: TextAlign.center,
          style: theme.textTheme.bodySmall?.copyWith(color: muted),
        ),
        const SizedBox(height: AppSpacing.xs),
        TickingNow(
          interval: const Duration(seconds: 1),
          builder: (context, now) {
            final from = startedAt ?? now;
            final seconds = now.isBefore(from)
                ? 0
                : now.difference(from).inSeconds;
            return Text(
              l10n.hwSolvingElapsed(seconds),
              textAlign: TextAlign.center,
              style: theme.textTheme.bodySmall?.copyWith(
                color: muted,
                fontFeatures: const [FontFeature.tabularFigures()],
              ),
            );
          },
        ),
        const SizedBox(height: AppSpacing.xl),
        if (step == ReviewStep.queued && queuePosition > 0) ...[
          Text(
            l10n.lessonReviewQueued(queuePosition),
            textAlign: TextAlign.center,
            style: theme.textTheme.bodySmall?.copyWith(color: muted),
          ),
          const SizedBox(height: AppSpacing.md),
        ],
        const SizedBox(height: AppSpacing.lg),
        for (final (index, icon, text) in [
          (1, AppIcons.waveform, l10n.lessonReviewStepRead),
          (2, AppIcons.cards, l10n.lessonReviewStepCards),
          (3, AppIcons.listChecks, l10n.lessonReviewStepQuiz),
        ])
          _StepRow(
            icon: icon,
            text: text,
            state: _stepState(index),
            reduceMotion: reduce,
          ),
      ],
    );
  }

  /// Vị trí của bước hiện tại: chờ lượt = 0, đọc = 1, thẻ = 2, quiz = 3.
  _RowState _stepState(int index) {
    final current = switch (step) {
      ReviewStep.queued => 0,
      ReviewStep.reading => 1,
      ReviewStep.flashcards => 2,
      ReviewStep.quiz => 3,
      ReviewStep.done || ReviewStep.failed => 4,
    };
    if (index < current) return _RowState.done;
    return index == current ? _RowState.active : _RowState.pending;
  }
}

enum _RowState { pending, active, done }

class _StepRow extends StatelessWidget {
  const new({
    required this.icon,
    required this.text,
    required this.state,
    required this.reduceMotion,
  });

  final IconData icon;
  final String text;
  final _RowState state;
  final bool reduceMotion;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final primary = theme.colorScheme.primary;
    final muted = context.appColors.muted;
    final lead = switch (state) {
      _RowState.done => Icon(AppIcons.checkCircle, size: 20, color: primary),
      _RowState.active when !reduceMotion => SizedBox.square(
        dimension: 20,
        child: CircularProgressIndicator(strokeWidth: 2.5, color: primary),
      ),
      _RowState.active => Icon(icon, size: 20, color: primary),
      _RowState.pending => Icon(icon, size: 20, color: muted),
    };
    return Semantics(
      selected: state == _RowState.active,
      child: Padding(
        padding: const EdgeInsets.only(bottom: AppSpacing.md),
        child: Row(
          children: [
            lead,
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: Text(
                text,
                style: theme.textTheme.bodyMedium?.copyWith(
                  color: state == _RowState.pending ? muted : null,
                  fontWeight: state == _RowState.active
                      ? FontWeight.w600
                      : null,
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

/// Vòng tròn thở nhẹ quanh biểu tượng lấp lánh (tắt khi giảm chuyển động).
class _Pulse extends StatefulWidget {
  const new({required this.animate});

  final bool animate;

  @override
  State<_Pulse> createState() => _PulseState();
}

class _PulseState extends State<_Pulse> with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 1400),
  );

  @override
  void initState() {
    super.initState();
    if (widget.animate) _c.repeat(reverse: true);
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final primary = Theme.of(context).colorScheme.primary;
    return AnimatedBuilder(
      animation: _c,
      builder: (context, child) {
        final t = Curves.easeInOut.transform(_c.value);
        return Container(
          width: 88,
          height: 88,
          decoration: BoxDecoration(
            shape: BoxShape.circle,
            color: primary.withValues(alpha: 0.08 + 0.06 * t),
          ),
          alignment: Alignment.center,
          child: child,
        );
      },
      child: Icon(AppIcons.sparkle, size: 36, color: primary),
    );
  }
}

class _Done extends StatelessWidget {
  const new({required this.review});

  final SessionReview review;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final quiz = review.quiz;
    final firstCard = review.flashcards.flashcards?.cards.firstOrNull;
    final firstQuestion = quiz?.quiz?.questions.firstOrNull;
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        Row(
          children: [
            Container(
              width: 48,
              height: 48,
              decoration: BoxDecoration(
                shape: BoxShape.circle,
                color: theme.colorScheme.primary.withValues(alpha: 0.12),
              ),
              alignment: Alignment.center,
              child: Icon(
                AppIcons.checkCircle,
                color: theme.colorScheme.primary,
              ),
            ),
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    l10n.lessonReviewReady,
                    style: theme.textTheme.titleLarge,
                  ),
                  Text(
                    l10n.lessonReviewReadyBody(
                      (review.durationMs / 1000).round(),
                    ),
                    style: theme.textTheme.bodySmall?.copyWith(color: muted),
                  ),
                ],
              ),
            ),
          ],
        ),
        const SizedBox(height: AppSpacing.xl),
        _ResultCard(
          icon: AppIcons.cards,
          title: l10n.lessonReviewCards(review.cardCount),
          preview: firstCard?.front,
          action: l10n.lessonReviewCardsAction,
          onTap: () =>
              context.push('${AppRoutes.aiStudy}/${review.flashcards.id}'),
        ),
        const SizedBox(height: AppSpacing.md),
        if (quiz != null)
          _ResultCard(
            icon: AppIcons.listChecks,
            title: l10n.lessonReviewQuiz(review.questionCount),
            preview: firstQuestion?.question,
            action: l10n.lessonReviewQuizAction,
            onTap: () => context.push('${AppRoutes.aiStudy}/${quiz.id}'),
          )
        else
          Container(
            padding: const EdgeInsets.all(AppSpacing.md),
            decoration: BoxDecoration(
              borderRadius: BorderRadius.circular(AppRadius.card),
              border: Border.all(color: theme.dividerColor),
            ),
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Icon(AppIcons.info, size: 20, color: muted),
                const SizedBox(width: AppSpacing.sm),
                Expanded(
                  child: Text(
                    l10n.lessonReviewQuizMissing,
                    style: theme.textTheme.bodyMedium?.copyWith(color: muted),
                  ),
                ),
              ],
            ),
          ),
        const SizedBox(height: AppSpacing.xl),
        Text(
          l10n.lessonReviewSaved,
          textAlign: TextAlign.center,
          style: theme.textTheme.bodySmall?.copyWith(color: muted),
        ),
        TextButton(
          onPressed: () => context.push(AppRoutes.aiStudy),
          child: Text(l10n.lessonReviewOpenStudy),
        ),
      ],
    );
  }
}

/// Thẻ kết quả: tiêu đề có số lượng, xem trước mục đầu tiên, nút mở.
class _ResultCard extends StatelessWidget {
  const new({
    required this.icon,
    required this.title,
    required this.preview,
    required this.action,
    required this.onTap,
  });

  final IconData icon;
  final String title;
  final String? preview;
  final String action;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    return Material(
      color: scheme.surface,
      borderRadius: BorderRadius.circular(AppRadius.card),
      child: InkWell(
        borderRadius: BorderRadius.circular(AppRadius.card),
        onTap: onTap,
        child: Container(
          padding: const EdgeInsets.all(AppSpacing.lg),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(AppRadius.card),
            border: Border.all(color: theme.dividerColor),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Icon(icon, color: scheme.primary),
                  const SizedBox(width: AppSpacing.sm),
                  Expanded(
                    child: Text(title, style: theme.textTheme.titleMedium),
                  ),
                ],
              ),
              if (preview case final p? when p.trim().isNotEmpty) ...[
                const SizedBox(height: AppSpacing.md),
                Container(
                  width: double.infinity,
                  padding: const EdgeInsets.all(AppSpacing.md),
                  decoration: BoxDecoration(
                    color: scheme.primary.withValues(alpha: 0.05),
                    borderRadius: BorderRadius.circular(AppRadius.control),
                  ),
                  child: MathText(
                    p,
                    maxLines: 3,
                    overflow: TextOverflow.ellipsis,
                    style: theme.textTheme.bodyMedium,
                  ),
                ),
              ],
              const SizedBox(height: AppSpacing.md),
              Row(
                children: [
                  Text(
                    action,
                    style: theme.textTheme.labelLarge?.copyWith(
                      color: scheme.primary,
                    ),
                  ),
                  const SizedBox(width: AppSpacing.xs),
                  Icon(AppIcons.caretRight, size: 16, color: scheme.primary),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}
