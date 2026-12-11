import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/features/quiz_battle/domain/battle_models.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/battle_controller.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/widgets/battle_widgets.dart';
import 'package:tutorplatform/l10n/l10n.dart';

const String _letters = 'ABCD';

/// Câu hỏi đang mở hoặc vừa đóng (hiện đáp án đúng + giải thích).
class BattleQuestionView extends ConsumerWidget {
  const new({required this.matchId, required this.myId, super.key});

  final String matchId;
  final String myId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final s = ref.watch(battleProvider(matchId));
    final q = s.question;
    if (q == null) return const SizedBox.shrink();
    final controller = ref.read(battleProvider(matchId).notifier);
    final me = s.player(myId);
    final opp = s.opponentOf(myId);
    final myName = me?.displayName.isNotEmpty ?? false
        ? me!.displayName
        : l10n.battleYou;
    final oppName = opp?.displayName ?? '';
    final reveal = s.phase == BattlePhase.reveal && s.outcome != null;
    final outcome = s.outcome;

    OptionState stateOf(int i) {
      if (reveal && outcome != null) {
        if (i == outcome.correctIndex) return OptionState.correct;
        final mine = outcome.of(myId)?.choice ?? s.myChoice;
        if (i == mine) return OptionState.wrongChosen;
        return OptionState.dim;
      }
      if (s.answered) {
        return i == s.myChoice ? OptionState.chosen : OptionState.locked;
      }
      return OptionState.idle;
    }

    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(
            AppSpacing.lg,
            AppSpacing.sm,
            AppSpacing.lg,
            AppSpacing.sm,
          ),
          child: BattleScoreboard(
            myName: myName,
            myScore: me?.score ?? 0,
            opponentName: oppName,
            opponentScore: opp?.score ?? 0,
            myAnswered: s.answered,
            opponentAnswered: s.opponentAnswered,
            showAnswered: !reveal,
          ),
        ),
        Padding(
          padding: const EdgeInsets.symmetric(horizontal: AppSpacing.lg),
          child: reveal
              ? Align(
                  alignment: Alignment.centerLeft,
                  child: Text(
                    l10n.battleQuestionOf('${q.index + 1}', '${q.total}'),
                    style: theme.textTheme.labelLarge,
                  ),
                )
              : TickingNow(
                  interval: const Duration(milliseconds: 200),
                  builder: (context, now) => Column(
                    children: [
                      Align(
                        alignment: Alignment.centerLeft,
                        child: Text(
                          l10n.battleQuestionOf('${q.index + 1}', '${q.total}'),
                          style: theme.textTheme.labelLarge,
                        ),
                      ),
                      const SizedBox(height: AppSpacing.xs),
                      BattleTimerBar(
                        remaining: s.remaining(now),
                        total: Duration(seconds: q.durationSeconds),
                      ),
                    ],
                  ),
                ),
        ),
        Expanded(
          child: ListView(
            padding: const EdgeInsets.all(AppSpacing.lg),
            children: [
              Semantics(
                header: true,
                child: MathText(q.text, style: theme.textTheme.titleLarge),
              ),
              const SizedBox(height: AppSpacing.lg),
              for (var i = 0; i < q.options.length; i++) ...[
                BattleOption(
                  letter: i < _letters.length ? _letters[i] : '${i + 1}',
                  text: q.options[i],
                  state: stateOf(i),
                  onTap: !reveal && !s.answered
                      ? () => controller.submit(i)
                      : null,
                ),
                const SizedBox(height: AppSpacing.md),
              ],
              if (!reveal)
                _Status(
                  answered: s.answered,
                  opponentName: oppName,
                  opponentAnswered: s.opponentAnswered,
                )
              else if (outcome != null)
                _RevealPanel(outcome: outcome, myId: myId, oppName: oppName),
            ],
          ),
        ),
      ],
    );
  }
}

class _Status extends StatelessWidget {
  const new({
    required this.answered,
    required this.opponentName,
    required this.opponentAnswered,
  });

  final bool answered;
  final String opponentName;
  final bool opponentAnswered;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final text = [
      if (answered) l10n.battleYouAnswered else l10n.battlePickPrompt,
      if (opponentName.isNotEmpty)
        if (opponentAnswered)
          l10n.battleOpponentAnswered(opponentName)
        else
          l10n.battleOpponentThinking(opponentName),
    ].join(' ');
    return Semantics(
      liveRegion: true,
      container: true,
      label: text,
      child: ExcludeSemantics(
        child: Text(
          text,
          style: theme.textTheme.bodyMedium?.copyWith(color: colors.muted),
        ),
      ),
    );
  }
}

class _RevealPanel extends StatelessWidget {
  const new({required this.outcome, required this.myId, required this.oppName});

  final QuestionOutcome outcome;
  final String myId;
  final String oppName;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final mine = outcome.of(myId);
    final theirs = outcome.players.where((p) => p.userId != myId).firstOrNull;

    final (IconData icon, String title, Color tone) = switch (mine) {
      PlayerQuestionResult(choice: null) => (
        AppIcons.timer,
        l10n.battleTimeUp,
        colors.warning,
      ),
      PlayerQuestionResult(correct: true) => (
        AppIcons.checkCircle,
        l10n.battleCorrect,
        colors.success,
      ),
      _ => (AppIcons.close, l10n.battleWrong, theme.colorScheme.error),
    };
    final points = mine?.points ?? 0;
    final opp = theirs == null || oppName.isEmpty
        ? null
        : theirs.choice == null
        ? l10n.battleOpponentNoAnswer(oppName)
        : theirs.correct
        ? l10n.battleOpponentCorrect(oppName, '${theirs.points}')
        : l10n.battleOpponentWrongResult(oppName);

    return Semantics(
      liveRegion: true,
      container: true,
      label: [
        title,
        if (points > 0) l10n.battlePointsGained('$points'),
        if (outcome.explanation.isNotEmpty)
          '${l10n.battleExplanation}: ${outcome.explanation}',
        ?opp,
      ].join('. '),
      child: ExcludeSemantics(
        child: Container(
          padding: const EdgeInsets.all(AppSpacing.lg),
          decoration: BoxDecoration(
            color: theme.colorScheme.surface,
            borderRadius: BorderRadius.circular(AppRadius.card),
            border: Border.all(color: tone),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Icon(icon, size: 24, color: tone),
                  const SizedBox(width: AppSpacing.sm),
                  Expanded(
                    child: Text(title, style: theme.textTheme.titleMedium),
                  ),
                  if (points > 0)
                    Text(
                      l10n.battlePointsGained('$points'),
                      style: theme.textTheme.titleMedium?.copyWith(
                        color: colors.success,
                      ),
                    ),
                ],
              ),
              if (outcome.explanation.isNotEmpty) ...[
                const SizedBox(height: AppSpacing.md),
                Text(
                  l10n.battleExplanation,
                  style: theme.textTheme.labelMedium?.copyWith(
                    color: colors.muted,
                  ),
                ),
                const SizedBox(height: AppSpacing.xs),
                Text(outcome.explanation, style: theme.textTheme.bodyMedium),
              ],
              if (opp != null) ...[
                const SizedBox(height: AppSpacing.md),
                Text(
                  opp,
                  style: theme.textTheme.bodyMedium?.copyWith(
                    color: colors.muted,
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
