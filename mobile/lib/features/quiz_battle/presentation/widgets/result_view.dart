import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/quiz_battle/domain/battle_models.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/battle_controller.dart';
import 'package:tutorplatform/l10n/l10n.dart';

enum _Verdict { win, loss, draw, ended }

/// Tổng kết trận: thắng/thua/hoà + điểm hai bên.
class BattleResultView extends ConsumerWidget {
  const new({
    required this.matchId,
    required this.myId,
    required this.onPlayAgain,
    required this.onBack,
    super.key,
  });

  final String matchId;
  final String myId;
  final VoidCallback onPlayAgain;
  final VoidCallback onBack;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final s = ref.watch(battleProvider(matchId));
    final r = s.result;

    final verdict = r == null
        ? _Verdict.ended
        : r.isDraw
        ? _Verdict.draw
        : r.winnerUserId == null
        ? _Verdict.ended
        : (r.winnerUserId == myId ? _Verdict.win : _Verdict.loss);
    final byDisconnect = r?.reason == 'OpponentDisconnected';

    final (IconData icon, String title, Color tone) = switch (verdict) {
      _Verdict.win => (AppIcons.trophy, l10n.battleResultWin, colors.accent),
      _Verdict.loss => (
        AppIcons.lightbulb,
        l10n.battleResultLoss,
        theme.colorScheme.primary,
      ),
      _Verdict.draw => (AppIcons.medal, l10n.battleResultDraw, colors.muted),
      _Verdict.ended => (AppIcons.info, l10n.battleResultEnded, colors.muted),
    };
    final note = switch (verdict) {
      _Verdict.win when byDisconnect => l10n.battleResultWinByDisconnect,
      _Verdict.loss when byDisconnect => l10n.battleResultLossByDisconnect,
      _ when r?.abandoned ?? true => l10n.battleNoXpNote,
      _ => null,
    };

    final mine = r?.of(myId);
    final theirs = r?.players.where((p) => p.userId != myId).firstOrNull;
    final myName = mine?.displayName.isNotEmpty ?? false
        ? mine!.displayName
        : l10n.battleYou;

    return ListView(
      padding: const EdgeInsets.all(AppSpacing.xl),
      children: [
        const SizedBox(height: AppSpacing.lg),
        Center(
          child: Container(
            width: 88,
            height: 88,
            alignment: Alignment.center,
            decoration: BoxDecoration(
              color: tone.withValues(alpha: 0.14),
              shape: BoxShape.circle,
            ),
            child: Icon(icon, size: 44, color: tone),
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        Semantics(
          header: true,
          liveRegion: true,
          child: Text(
            title,
            textAlign: TextAlign.center,
            style: theme.textTheme.headlineMedium,
          ),
        ),
        if (note != null) ...[
          const SizedBox(height: AppSpacing.sm),
          Text(
            note,
            textAlign: TextAlign.center,
            style: theme.textTheme.bodyMedium?.copyWith(color: colors.muted),
          ),
        ],
        if (mine != null && theirs != null) ...[
          const SizedBox(height: AppSpacing.xl),
          _ScoreCard(
            name: myName,
            result: mine,
            total: s.questionCount,
            me: true,
          ),
          const SizedBox(height: AppSpacing.md),
          _ScoreCard(
            name: theirs.displayName,
            result: theirs,
            total: s.questionCount,
          ),
        ],
        const SizedBox(height: AppSpacing.xl),
        FilledButton(
          style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(56)),
          onPressed: onPlayAgain,
          child: Text(l10n.battlePlayAgain),
        ),
        const SizedBox(height: AppSpacing.md),
        OutlinedButton(
          style: OutlinedButton.styleFrom(
            minimumSize: const Size.fromHeight(56),
          ),
          onPressed: onBack,
          child: Text(l10n.battleBackToLobby),
        ),
      ],
    );
  }
}

class _ScoreCard extends StatelessWidget {
  const new({
    required this.name,
    required this.result,
    required this.total,
    this.me = false,
  });

  final String name;
  final PlayerFinal result;
  final int total;
  final bool me;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final correct = l10n.battleCorrectCount('${result.correctCount}', '$total');
    final score = l10n.battleLeaderboardScore('${result.score}');
    final label = me ? '$name (${l10n.battleYou})' : name;
    return Semantics(
      container: true,
      label:
          '$label${result.isWinner ? ', ${l10n.battleWinnerTag}' : ''}'
          ', $score, $correct',
      child: ExcludeSemantics(
        child: Container(
          padding: const EdgeInsets.all(AppSpacing.lg),
          decoration: BoxDecoration(
            color: me ? colors.primarySoft : theme.colorScheme.surface,
            borderRadius: BorderRadius.circular(AppRadius.card),
            border: Border.all(
              color: me ? theme.colorScheme.primary : theme.dividerColor,
              width: me ? 1.5 : 1,
            ),
          ),
          child: Row(
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        Flexible(
                          child: Text(
                            label,
                            style: theme.textTheme.titleSmall,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                          ),
                        ),
                        if (result.isWinner) ...[
                          const SizedBox(width: AppSpacing.sm),
                          Icon(AppIcons.crown, size: 20, color: colors.accent),
                        ],
                      ],
                    ),
                    Text(
                      correct,
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: colors.muted,
                      ),
                    ),
                  ],
                ),
              ),
              Text(
                score,
                style: theme.textTheme.titleLarge?.copyWith(
                  fontFeatures: const [FontFeature.tabularFigures()],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
