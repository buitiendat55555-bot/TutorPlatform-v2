import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/l10n/l10n.dart';

const List<FontFeature> _tabular = [FontFeature.tabularFigures()];

/// Dải thông báo trạng thái (mất kết nối, đối thủ ngắt…): biểu tượng + chữ.
class BattleBanner extends StatelessWidget {
  const new({
    required this.icon,
    required this.text,
    this.danger = false,
    super.key,
  });

  final IconData icon;
  final String text;
  final bool danger;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    final tone = danger ? theme.colorScheme.error : colors.warning;
    return Semantics(
      liveRegion: true,
      container: true,
      label: text,
      child: ExcludeSemantics(
        child: Container(
          width: double.infinity,
          padding: const EdgeInsets.symmetric(
            horizontal: AppSpacing.lg,
            vertical: AppSpacing.md,
          ),
          decoration: BoxDecoration(
            color: tone.withValues(alpha: 0.12),
            border: Border(bottom: BorderSide(color: tone)),
          ),
          child: Row(
            children: [
              Icon(icon, size: 20, color: tone),
              const SizedBox(width: AppSpacing.md),
              Expanded(child: Text(text, style: theme.textTheme.bodyMedium)),
            ],
          ),
        ),
      ),
    );
  }
}

/// Tỉ số hai bên ở đầu màn câu hỏi. [opponentAnswered] ⇒ dấu tích cạnh đối thủ.
class BattleScoreboard extends StatelessWidget {
  const new({
    required this.myName,
    required this.myScore,
    required this.opponentName,
    required this.opponentScore,
    this.myAnswered = false,
    this.opponentAnswered = false,
    this.showAnswered = false,
    super.key,
  });

  final String myName;
  final int myScore;
  final String opponentName;
  final int opponentScore;
  final bool myAnswered;
  final bool opponentAnswered;
  final bool showAnswered;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final opp = showAnswered
        ? (opponentAnswered
              ? l10n.battleOpponentAnswered(opponentName)
              : l10n.battleOpponentThinking(opponentName))
        : opponentName;
    return Semantics(
      container: true,
      label:
          '$myName: ${l10n.battleLeaderboardScore('$myScore')}. '
          '$opp: ${l10n.battleLeaderboardScore('$opponentScore')}',
      child: ExcludeSemantics(
        child: Row(
          children: [
            Expanded(
              child: _Side(
                name: myName,
                score: myScore,
                done: showAnswered && myAnswered,
                highlight: true,
              ),
            ),
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: _Side(
                name: opponentName,
                score: opponentScore,
                done: showAnswered && opponentAnswered,
                alignEnd: true,
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _Side extends StatelessWidget {
  const new({
    required this.name,
    required this.score,
    required this.done,
    this.highlight = false,
    this.alignEnd = false,
  });

  final String name;
  final int score;
  final bool done;
  final bool highlight;
  final bool alignEnd;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    return Container(
      padding: const EdgeInsets.symmetric(
        horizontal: AppSpacing.md,
        vertical: AppSpacing.sm,
      ),
      decoration: BoxDecoration(
        color: highlight ? colors.primarySoft : theme.colorScheme.surface,
        borderRadius: BorderRadius.circular(AppRadius.card),
        border: Border.all(
          color: highlight ? theme.colorScheme.primary : theme.dividerColor,
        ),
      ),
      child: Column(
        crossAxisAlignment: alignEnd
            ? CrossAxisAlignment.end
            : CrossAxisAlignment.start,
        children: [
          Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              if (done && !alignEnd) ...[
                Icon(AppIcons.check, size: 16, color: colors.success),
                const SizedBox(width: AppSpacing.xs),
              ],
              Flexible(
                child: Text(
                  name,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: theme.textTheme.labelMedium?.copyWith(
                    color: colors.muted,
                  ),
                ),
              ),
              if (done && alignEnd) ...[
                const SizedBox(width: AppSpacing.xs),
                Icon(AppIcons.check, size: 16, color: colors.success),
              ],
            ],
          ),
          Text(
            '$score',
            style: theme.textTheme.titleLarge?.copyWith(fontFeatures: _tabular),
          ),
        ],
      ),
    );
  }
}

/// Thanh đếm ngược bám đồng hồ server (do `remaining` tính sẵn). Không hoạt
/// ảnh nội suy ⇒ tự nhiên tôn trọng "giảm chuyển động".
class BattleTimerBar extends StatelessWidget {
  const new({required this.remaining, required this.total, super.key});

  final Duration remaining;
  final Duration total;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final seconds = (remaining.inMilliseconds / 1000).ceil();
    final fraction = total.inMilliseconds == 0
        ? 0.0
        : (remaining.inMilliseconds / total.inMilliseconds).clamp(0.0, 1.0);
    final urgent = seconds <= 5;
    final tone = urgent ? theme.colorScheme.error : theme.colorScheme.primary;
    return Semantics(
      container: true,
      label: l10n.battleTimeLeftSemantic('$seconds'),
      child: ExcludeSemantics(
        child: Row(
          children: [
            Icon(AppIcons.timer, size: 20, color: tone),
            const SizedBox(width: AppSpacing.sm),
            Expanded(
              child: ClipRRect(
                borderRadius: BorderRadius.circular(AppRadius.control),
                child: LinearProgressIndicator(
                  value: fraction,
                  minHeight: 10,
                  color: tone,
                  backgroundColor: colors.primarySoft,
                ),
              ),
            ),
            const SizedBox(width: AppSpacing.sm),
            SizedBox(
              width: 40,
              child: Text(
                '$seconds',
                textAlign: TextAlign.end,
                style: theme.textTheme.titleMedium?.copyWith(
                  color: tone,
                  fontFeatures: _tabular,
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

/// Trạng thái của một ô đáp án.
enum OptionState {
  /// Chưa chọn, còn bấm được.
  idle,

  /// Đã khoá (chưa có đáp án): ô tôi chọn nổi bật, ô khác mờ.
  chosen,
  locked,

  /// Sau khi lộ đáp án.
  correct,
  wrongChosen,
  dim,
}

/// Ô đáp án lớn (cao ≥ 56dp). Không chỉ dựa vào màu: kèm biểu tượng ✓/✕.
class BattleOption extends StatelessWidget {
  const new({
    required this.letter,
    required this.text,
    required this.state,
    required this.onTap,
    super.key,
  });

  final String letter;
  final String text;
  final OptionState state;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final scheme = theme.colorScheme;

    final Color border;
    final Color fill;
    final IconData? mark;
    switch (state) {
      case OptionState.idle:
        border = scheme.outline;
        fill = scheme.surface;
        mark = null;
      case OptionState.chosen:
        border = scheme.primary;
        fill = colors.primarySoft;
        mark = AppIcons.check;
      case OptionState.locked:
        border = scheme.outline;
        fill = scheme.surface;
        mark = null;
      case OptionState.correct:
        border = colors.success;
        fill = colors.success.withValues(alpha: 0.12);
        mark = AppIcons.checkCircle;
      case OptionState.wrongChosen:
        border = scheme.error;
        fill = scheme.error.withValues(alpha: 0.10);
        mark = AppIcons.close;
      case OptionState.dim:
        border = scheme.outline;
        fill = scheme.surface;
        mark = null;
    }
    final faded = state == OptionState.locked || state == OptionState.dim;
    final stateLabel = switch (state) {
      OptionState.chosen => l10n.battleOptionChosen,
      OptionState.correct => l10n.battleOptionCorrect,
      OptionState.wrongChosen => l10n.battleOptionWrong,
      _ => null,
    };
    final emphasised =
        state == OptionState.chosen ||
        state == OptionState.correct ||
        state == OptionState.wrongChosen;
    return Semantics(
      button: true,
      enabled: onTap != null,
      selected: state == OptionState.chosen,
      label: [l10n.battleOptionLabel(letter, text), ?stateLabel].join('. '),
      child: ExcludeSemantics(
        child: Opacity(
          opacity: faded ? 0.6 : 1,
          child: Material(
            color: fill,
            borderRadius: BorderRadius.circular(AppRadius.card),
            child: InkWell(
              borderRadius: BorderRadius.circular(AppRadius.card),
              onTap: onTap,
              child: Container(
                constraints: const BoxConstraints(minHeight: 60),
                padding: const EdgeInsets.symmetric(
                  horizontal: AppSpacing.lg,
                  vertical: AppSpacing.md,
                ),
                decoration: BoxDecoration(
                  borderRadius: BorderRadius.circular(AppRadius.card),
                  border: Border.all(color: border, width: emphasised ? 2 : 1),
                ),
                child: Row(
                  children: [
                    Container(
                      width: 32,
                      height: 32,
                      alignment: Alignment.center,
                      decoration: BoxDecoration(
                        shape: BoxShape.circle,
                        border: Border.all(color: border),
                      ),
                      child: Text(letter, style: theme.textTheme.labelLarge),
                    ),
                    const SizedBox(width: AppSpacing.md),
                    Expanded(
                      child: MathText(text, style: theme.textTheme.bodyLarge),
                    ),
                    if (mark != null) ...[
                      const SizedBox(width: AppSpacing.sm),
                      Icon(mark, size: 24, color: border),
                    ],
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}
