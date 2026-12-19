import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:tutorplatform/core/realtime/realtime_errors.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/celebration.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';
import 'package:tutorplatform/core/widgets/ds/motion.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
import 'package:tutorplatform/core/widgets/ds/pressable.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/features/classroom/domain/live_quiz.dart';
import 'package:tutorplatform/l10n/l10n.dart';

const _tabular = [FontFeature.tabularFigures()];
const _letters = ['A', 'B', 'C', 'D', 'E', 'F'];

/// Lớp phủ "Kiểm tra nhanh" phủ kín phòng học: soạn câu (gia sư) → đếm ngược
/// → câu hỏi → đáp án → bảng xếp hạng + pháo hoa cho người đứng đầu.
class LiveQuizOverlay extends StatelessWidget {
  const new({required this.quiz, required this.studentCount, super.key});

  final LiveQuizController quiz;

  /// Số học viên của buổi (để hiện "2/3 bạn đã trả lời").
  final int studentCount;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final phase = quiz.phase;
    final q = quiz.quiz;
    final finished = q != null && phase.stage == LiveQuizStage.finished;
    final Widget body;
    if (quiz.generating) {
      body = const _Generating();
    } else if (q == null) {
      body = _ErrorBody(quiz: quiz);
    } else {
      body = switch (phase.stage) {
        LiveQuizStage.countdown => _Countdown(remaining: phase.remaining),
        LiveQuizStage.question || LiveQuizStage.reveal => _QuestionBody(
          quiz: quiz,
          data: q,
          phase: phase,
          studentCount: studentCount,
        ),
        LiveQuizStage.finished => _Results(quiz: quiz, data: q),
      };
    }
    return Material(
      color: theme.colorScheme.surface,
      child: Stack(
        children: [
          if (finished && quiz.winner != null)
            const Positioned.fill(child: IgnorePointer(child: Fireworks())),
          SafeArea(
            child: Padding(
              padding: const EdgeInsets.fromLTRB(
                AppSpacing.xl,
                AppSpacing.lg,
                AppSpacing.xl,
                AppSpacing.lg,
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    children: [
                      Container(
                        width: 36,
                        height: 36,
                        decoration: BoxDecoration(
                          color: context.appColors.accent,
                          shape: BoxShape.circle,
                        ),
                        child: Icon(
                          AppIcons.lightning,
                          size: 20,
                          color: context.appColors.accentForeground,
                        ),
                      ),
                      const SizedBox(width: AppSpacing.md),
                      Expanded(
                        child: Text(
                          l10n.liveQuizTitle,
                          style: theme.textTheme.headlineSmall,
                        ),
                      ),
                      if (quiz.asTutor && quiz.active)
                        TextButton.icon(
                          onPressed: quiz.stop,
                          icon: const Icon(AppIcons.stop, size: 20),
                          label: Text(l10n.liveQuizStop),
                        ),
                    ],
                  ),
                  const SizedBox(height: AppSpacing.lg),
                  Expanded(
                    child: AnimatedSwitcher(
                      duration: MediaQuery.disableAnimationsOf(context)
                          ? Duration.zero
                          : const Duration(milliseconds: 200),
                      child: KeyedSubtree(
                        key: ValueKey((
                          quiz.generating,
                          phase.stage,
                          phase.questionIndex,
                        )),
                        child: body,
                      ),
                    ),
                  ),
                  if (finished || (q == null && !quiz.generating))
                    FilledButton(
                      onPressed: quiz.dismiss,
                      child: Text(l10n.liveQuizClose),
                    ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _Generating extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return ListView(
      children: [
        Text(l10n.liveQuizGenerating, style: theme.textTheme.titleMedium),
        const SizedBox(height: AppSpacing.xs),
        Text(
          l10n.liveQuizGeneratingHint,
          style: theme.textTheme.bodyMedium?.copyWith(
            color: context.appColors.muted,
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        for (var i = 0; i < 3; i++) ...[
          const Skeleton(width: 220, height: 18),
          const SizedBox(height: AppSpacing.sm),
          for (var j = 0; j < 2; j++) ...[
            const Skeleton(height: 44, radius: AppRadius.control),
            const SizedBox(height: AppSpacing.sm),
          ],
          const SizedBox(height: AppSpacing.lg),
        ],
      ],
    );
  }
}

class _ErrorBody extends StatelessWidget {
  const new({required this.quiz});

  final LiveQuizController quiz;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final error = quiz.error;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Icon(AppIcons.warningCircle, color: theme.colorScheme.error, size: 28),
        const SizedBox(height: AppSpacing.sm),
        Text(l10n.liveQuizErrorTitle, style: theme.textTheme.titleMedium),
        const SizedBox(height: AppSpacing.xs),
        if (error != null)
          Text(realtimeErrorMessage(error), style: theme.textTheme.bodyMedium),
        const SizedBox(height: AppSpacing.lg),
        if (quiz.asTutor)
          OutlinedButton.icon(
            onPressed: quiz.start,
            icon: const Icon(AppIcons.arrowsClockwise, size: 20),
            label: Text(l10n.liveQuizRetry),
          ),
      ],
    );
  }
}

class _Countdown extends StatelessWidget {
  const new({required this.remaining});

  final Duration remaining;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final seconds = (remaining.inMilliseconds / 1000).ceil().clamp(1, 99);
    return Center(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            width: 176,
            height: 176,
            alignment: Alignment.center,
            decoration: BoxDecoration(
              color: context.appColors.primarySoft,
              shape: BoxShape.circle,
              border: Border.all(color: theme.colorScheme.primary, width: 3),
            ),
            child: Text(
              '$seconds',
              style: theme.textTheme.displayLarge?.copyWith(
                fontSize: 96,
                color: theme.colorScheme.primary,
                fontFeatures: _tabular,
              ),
            ),
          ),
          const SizedBox(height: AppSpacing.lg),
          Text(l10n.liveQuizGetReady, style: theme.textTheme.headlineSmall),
          const SizedBox(height: AppSpacing.sm),
          Text(
            l10n.liveQuizGetReadyHint,
            textAlign: TextAlign.center,
            style: theme.textTheme.bodyMedium?.copyWith(
              color: context.appColors.muted,
            ),
          ),
        ],
      ),
    );
  }
}

class _QuestionBody extends StatelessWidget {
  const new({
    required this.quiz,
    required this.data,
    required this.phase,
    required this.studentCount,
  });

  final LiveQuizController quiz;
  final LiveQuiz data;
  final LiveQuizPhase phase;
  final int studentCount;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final index = phase.questionIndex;
    final question = data.questions[index];
    final reveal = phase.stage == LiveQuizStage.reveal;
    final mine = quiz.myAnswer(index);
    final answered = index < data.answeredCounts.length
        ? data.answeredCounts[index]
        : 0;
    final total = question.closesAt.difference(question.opensAt);
    final seconds = (phase.remaining.inMilliseconds / 1000).ceil();
    final last = index == data.questions.length - 1;

    return ListView(
      children: [
        Row(
          children: [
            Text(
              l10n.liveQuizQuestionOf(index + 1, data.questions.length),
              style: theme.textTheme.labelLarge?.copyWith(
                color: theme.colorScheme.primary,
              ),
            ),
            const SizedBox(width: AppSpacing.sm),
            Expanded(
              child: Text(
                data.source == 'materials'
                    ? l10n.liveQuizSourceMaterials
                    : l10n.liveQuizSourceLecture,
                overflow: TextOverflow.ellipsis,
                style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
              ),
            ),
            if (!reveal)
              Text(
                l10n.liveQuizSecondsLeft(seconds),
                style: theme.textTheme.labelLarge?.copyWith(
                  fontFeatures: _tabular,
                  color: seconds <= 5 ? colors.warning : null,
                ),
              ),
          ],
        ),
        const SizedBox(height: AppSpacing.sm),
        ClipRRect(
          borderRadius: BorderRadius.circular(2),
          child: LinearProgressIndicator(
            minHeight: 4,
            value: reveal
                ? 1
                : (phase.remaining.inMilliseconds / total.inMilliseconds).clamp(
                    0,
                    1,
                  ),
            color: !reveal && seconds <= 5
                ? colors.warning
                : theme.colorScheme.primary,
            backgroundColor: colors.primarySoft,
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        DefaultTextStyle.merge(
          style: theme.textTheme.titleLarge,
          child: MarkdownText(text: question.question),
        ),
        const SizedBox(height: AppSpacing.lg),
        for (var i = 0; i < question.options.length; i++) ...[
          _OptionTile(
            letter: _letters[i % _letters.length],
            text: question.options[i],
            state: _optionState(question, i, mine, reveal),
            onTap: quiz.asTutor || reveal || mine != null
                ? null
                : () => quiz.answer(i),
          ),
          const SizedBox(height: AppSpacing.sm),
        ],
        const SizedBox(height: AppSpacing.sm),
        if (quiz.asTutor && studentCount > 0)
          Text(
            l10n.liveQuizAnswered(answered, studentCount),
            style: theme.textTheme.bodyMedium?.copyWith(color: colors.muted),
          ),
        if (!quiz.asTutor &&
            !reveal &&
            (mine != null || quiz.pendingChoice != null))
          Text(
            l10n.liveQuizWaiting,
            style: theme.textTheme.bodyMedium?.copyWith(color: colors.muted),
          ),
        if (reveal) ...[
          if (!quiz.asTutor) _Feedback(mine: mine),
          if (question.explanation case final explanation?
              when explanation.isNotEmpty) ...[
            const SizedBox(height: AppSpacing.md),
            Container(
              padding: const EdgeInsets.all(AppSpacing.md),
              decoration: BoxDecoration(
                color: colors.primarySoft,
                borderRadius: BorderRadius.circular(AppRadius.card),
              ),
              child: MarkdownText(text: explanation),
            ),
          ],
          const SizedBox(height: AppSpacing.lg),
          Text(
            last
                ? l10n.liveQuizResultIn(seconds)
                : l10n.liveQuizNextIn(seconds),
            style: theme.textTheme.bodySmall?.copyWith(
              color: colors.muted,
              fontFeatures: _tabular,
            ),
          ),
          const SizedBox(height: AppSpacing.md),
          LiveQuizLeaderboard(
            leaders: data.leaderboard.take(3).toList(),
            myId: quiz.myId,
          ),
        ],
      ],
    );
  }

  _OptionState _optionState(
    LiveQuizQuestion question,
    int i,
    LiveQuizMyAnswer? mine,
    bool reveal,
  ) {
    final correct = question.correctIndex;
    final chosen = mine?.choice == i || quiz.pendingChoice == i;
    if (quiz.asTutor) {
      return correct == i ? _OptionState.correct : _OptionState.idle;
    }
    if (reveal && correct != null) {
      if (correct == i) return _OptionState.correct;
      if (chosen) return _OptionState.wrong;
      return _OptionState.dimmed;
    }
    if (chosen) return _OptionState.chosen;
    return mine != null ? _OptionState.dimmed : _OptionState.idle;
  }
}

enum _OptionState { idle, chosen, correct, wrong, dimmed }

class _OptionTile extends StatelessWidget {
  const new({
    required this.letter,
    required this.text,
    required this.state,
    required this.onTap,
  });

  final String letter;
  final String text;
  final _OptionState state;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final colors = context.appColors;
    final (border, fill, badge) = switch (state) {
      _OptionState.idle => (scheme.outline, scheme.surface, colors.primarySoft),
      _OptionState.chosen => (
        scheme.primary,
        colors.primarySoft,
        scheme.primary,
      ),
      _OptionState.correct => (
        colors.success,
        colors.success.withValues(alpha: 0.12),
        colors.success,
      ),
      _OptionState.wrong => (
        scheme.error,
        scheme.error.withValues(alpha: 0.10),
        scheme.error,
      ),
      _OptionState.dimmed => (
        scheme.outline,
        scheme.surface,
        colors.primarySoft,
      ),
    };
    final width = state == _OptionState.idle ? 1.0 : 2.0;
    final strongBadge =
        state == _OptionState.chosen ||
        state == _OptionState.correct ||
        state == _OptionState.wrong;
    return Semantics(
      button: onTap != null,
      selected: state == _OptionState.chosen,
      label: context.l10n.liveQuizOptionLabel(letter, text),
      excludeSemantics: true,
      child: Opacity(
        opacity: state == _OptionState.dimmed ? 0.6 : 1,
        child: Pressable(
          onTap: onTap,
          borderRadius: BorderRadius.circular(AppRadius.card),
          pressedScale: 0.98,
          child: AnimatedContainer(
            duration: AppMotion.short,
            curve: AppMotion.emphasized,
            constraints: const BoxConstraints(minHeight: 60),
            padding: const EdgeInsets.symmetric(
              horizontal: AppSpacing.md,
              vertical: AppSpacing.sm,
            ),
            decoration: BoxDecoration(
              color: fill,
              borderRadius: BorderRadius.circular(AppRadius.card),
              border: Border(
                top: BorderSide(color: border, width: width),
                left: BorderSide(color: border, width: width),
                right: BorderSide(color: border, width: width),
                bottom: BorderSide(color: border, width: width + 2),
              ),
            ),
            child: Row(
              children: [
                Container(
                  width: 40,
                  height: 40,
                  alignment: Alignment.center,
                  decoration: BoxDecoration(
                    color: badge,
                    borderRadius: BorderRadius.circular(AppRadius.control),
                  ),
                  child: Text(
                    letter,
                    style: theme.textTheme.titleMedium?.copyWith(
                      color: strongBadge ? scheme.onPrimary : scheme.primary,
                    ),
                  ),
                ),
                const SizedBox(width: AppSpacing.md),
                Expanded(child: MarkdownText(text: text)),
                if (state == _OptionState.correct)
                  Icon(AppIcons.checkCircle, color: colors.success, size: 28)
                else if (state == _OptionState.wrong)
                  Icon(AppIcons.close, color: scheme.error, size: 28),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _Feedback extends StatelessWidget {
  const new({required this.mine});

  final LiveQuizMyAnswer? mine;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final answer = mine;
    final (icon, color, text) = answer == null
        ? (AppIcons.hourglass, colors.muted, l10n.liveQuizMissed)
        : answer.correct
        ? (
            AppIcons.checkCircle,
            colors.success,
            l10n.liveQuizCorrect(answer.points),
          )
        : (AppIcons.warningCircle, theme.colorScheme.error, l10n.liveQuizWrong);
    final row = Row(
      children: [
        // Đợt 16: trả lời đúng ⇒ dấu tích vẽ nét (Lottie) + pháo giấy nhỏ.
        if (answer?.correct ?? false)
          SuccessCheck(size: 24, color: color)
        else
          Icon(icon, color: color),
        const SizedBox(width: AppSpacing.sm),
        Expanded(
          child: Text(
            text,
            style: theme.textTheme.titleSmall?.copyWith(color: color),
          ),
        ),
      ],
    );
    return (answer?.correct ?? false)
        ? ConfettiBurst(pieces: 18, child: row)
        : row;
  }
}

/// Bảng xếp hạng (hạng, tên, số câu đúng, điểm); dòng của mình được tô nhẹ.
class LiveQuizLeaderboard extends StatelessWidget {
  const new({required this.leaders, required this.myId, super.key});

  final List<LiveQuizLeader> leaders;
  final String myId;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.liveQuizLeaderboard, style: theme.textTheme.labelLarge),
        const SizedBox(height: AppSpacing.sm),
        PaperCard(
          tone: PaperTone.raised,
          padding: EdgeInsets.zero,
          clip: true,
          child: Column(
            children: [
              for (final (i, l) in leaders.indexed)
                Container(
                  decoration: BoxDecoration(
                    color: l.userId == myId ? colors.primarySoft : null,
                    border: i == 0
                        ? null
                        : Border(
                            top: BorderSide(color: theme.colorScheme.outline),
                          ),
                  ),
                  padding: const EdgeInsets.symmetric(
                    horizontal: AppSpacing.md,
                    vertical: AppSpacing.sm + 2,
                  ),
                  child: Row(
                    children: [
                      SizedBox(
                        width: 32,
                        child: l.rank <= 3 && l.score > 0
                            ? Icon(
                                l.rank == 1 ? AppIcons.crown : AppIcons.medal,
                                color: switch (l.rank) {
                                  1 => colors.accent,
                                  2 => colors.muted,
                                  _ => colors.warning,
                                },
                                size: 24,
                              )
                            : Text(
                                '${l.rank}',
                                style: theme.textTheme.labelLarge?.copyWith(
                                  fontFeatures: _tabular,
                                  color: colors.muted,
                                ),
                              ),
                      ),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              l.userId == myId ? l10n.liveQuizYou : l.name,
                              overflow: TextOverflow.ellipsis,
                              style: theme.textTheme.titleSmall,
                            ),
                            Text(
                              l10n.liveQuizCorrectCount(l.correctCount),
                              style: theme.textTheme.bodySmall?.copyWith(
                                color: colors.muted,
                              ),
                            ),
                          ],
                        ),
                      ),
                      Text(
                        l10n.liveQuizPoints(l.score),
                        style: theme.textTheme.titleSmall?.copyWith(
                          fontFeatures: _tabular,
                        ),
                      ),
                    ],
                  ),
                ),
            ],
          ),
        ),
      ],
    );
  }
}

class _Results extends StatelessWidget {
  const new({required this.quiz, required this.data});

  final LiveQuizController quiz;
  final LiveQuiz data;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final winner = quiz.winner;
    final headline = winner == null
        ? l10n.liveQuizNoWinner
        : quiz.iWon
        ? l10n.liveQuizWinnerYou
        : quiz.iAmTop3
        ? l10n.liveQuizTop3You(winner.name)
        : l10n.liveQuizWinner(winner.name);
    return ListView(
      children: [
        const SizedBox(height: AppSpacing.lg),
        if (quiz.iWon)
          ConfettiBurst(
            child: SizedBox(
              height: 136,
              child: Center(
                child: CelebrationStamp(label: l10n.liveQuizStampWin),
              ),
            ),
          )
        else if (quiz.iAmTop3)
          // Đợt 16: hạng 2–3 cũng có pháo giấy.
          ConfettiBurst(
            child: SizedBox(
              height: 136,
              child: Center(
                child: CelebrationStamp(label: l10n.liveQuizStampTop3),
              ),
            ),
          )
        else if (winner == null)
          Icon(AppIcons.medal, size: 56, color: colors.muted)
        else
          const Center(child: Illustration(IllustrationKind.trophy, size: 112)),
        const SizedBox(height: AppSpacing.md),
        Text(
          headline,
          textAlign: TextAlign.center,
          style: theme.textTheme.headlineMedium,
        ),
        const SizedBox(height: AppSpacing.xs),
        Text(
          data.stopped ? l10n.liveQuizStopped : l10n.liveQuizFinished,
          textAlign: TextAlign.center,
          style: theme.textTheme.bodyMedium?.copyWith(color: colors.muted),
        ),
        const SizedBox(height: AppSpacing.xl),
        LiveQuizLeaderboard(leaders: data.leaderboard, myId: quiz.myId),
      ],
    );
  }
}

/// Pháo hoa vẽ tay bằng màu token (không thư viện ngoài), chỉ ở phần trên
/// màn (quanh cúp, không đè bảng xếp hạng): vài chùm nổ lần
/// lượt rồi tắt. "Giảm chuyển động" ⇒ chỉ vẽ một khung tĩnh.
class Fireworks extends StatefulWidget {
  const new({this.seed = 7, super.key});

  /// Hạt giống ngẫu nhiên cố định ⇒ ảnh chụp kiểm thử ổn định.
  final int seed;

  static const Duration duration = Duration(milliseconds: 3200);

  /// Thời điểm (0..1) vẽ khi bật "giảm chuyển động".
  static const double reducedMotionFrame = 0.3;

  /// Phần đầu đời một chùm: tia hiện dần, tránh 22 tia chồng tại tâm thành
  /// một vệt đậm (lỗi "vết nâu" cạnh con dấu, Đợt 11).
  static const double burstFadeIn = 0.18;

  /// Độ đục của một chùm theo tuổi `local` (0..1): hiện dần rồi tắt dần.
  @visibleForTesting
  static double burstOpacity(double local) =>
      math.min(local / burstFadeIn, 1 - local).clamp(0.0, 1.0);

  @override
  State<Fireworks> createState() => _FireworksState();
}

class _FireworksState extends State<Fireworks>
    with SingleTickerProviderStateMixin {
  late final AnimationController _controller = AnimationController(
    vsync: this,
    duration: Fireworks.duration,
  );
  late final List<_Burst> _bursts = _makeBursts(widget.seed);

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (MediaQuery.disableAnimationsOf(context)) {
      // Khung tĩnh chọn lúc không chùm nào vừa mới nổ (Đợt 12: chùm vừa nổ
      // dồn 22 tia vào một điểm thành vệt màu đậm cạnh con dấu).
      _controller.value = Fireworks.reducedMotionFrame;
    } else if (!_controller.isAnimating && _controller.value == 0) {
      _controller.forward();
    }
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  static List<_Burst> _makeBursts(int seed) {
    final r = math.Random(seed);
    return [
      for (var i = 0; i < 6; i++)
        _Burst(
          center: Offset(
            0.12 + r.nextDouble() * 0.76,
            0.05 + r.nextDouble() * 0.1,
          ),
          start: i * 0.11,
          colorIndex: i % 4,
          angles: [
            for (var j = 0; j < 22; j++)
              (j / 22) * math.pi * 2 + r.nextDouble() * 0.2,
          ],
          speeds: [for (var j = 0; j < 22; j++) 0.6 + r.nextDouble() * 0.5],
        ),
    ];
  }

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final palette = [
      Theme.of(context).colorScheme.primary,
      colors.accent,
      colors.success,
      colors.warning,
    ];
    return AnimatedBuilder(
      animation: _controller,
      builder: (context, _) => CustomPaint(
        painter: _FireworksPainter(_bursts, _controller.value, palette),
      ),
    );
  }
}

class _Burst {
  const new({
    required this.center,
    required this.start,
    required this.colorIndex,
    required this.angles,
    required this.speeds,
  });

  final Offset center;
  final double start;
  final int colorIndex;
  final List<double> angles;
  final List<double> speeds;
}

class _FireworksPainter extends CustomPainter {
  new(this.bursts, this.t, this.palette);

  final List<_Burst> bursts;
  final double t;
  final List<Color> palette;

  static const _life = 0.45;

  @override
  void paint(Canvas canvas, Size size) {
    final radius = math.min(size.width, size.height) * 0.15;
    final paint = Paint()..strokeCap = StrokeCap.round;
    for (final b in bursts) {
      final local = (t - b.start) / _life;
      if (local <= 0 || local >= 1) continue;
      final ease = 1 - math.pow(1 - local, 3).toDouble();
      final fade = Fireworks.burstOpacity(local);
      final center = Offset(
        b.center.dx * size.width,
        b.center.dy * size.height,
      );
      paint
        ..color = palette[b.colorIndex].withValues(alpha: fade)
        ..strokeWidth = 3;
      for (var i = 0; i < b.angles.length; i++) {
        final dir = Offset(math.cos(b.angles[i]), math.sin(b.angles[i]));
        final dist = radius * b.speeds[i] * ease;
        // Hạt rơi nhẹ theo trọng lực.
        final drop = Offset(0, radius * 0.35 * local * local);
        final head = center + dir * dist + drop;
        final tail = center + dir * (dist * 0.8) + drop;
        canvas.drawLine(tail, head, paint);
      }
    }
  }

  @override
  bool shouldRepaint(_FireworksPainter old) => old.t != t;
}
