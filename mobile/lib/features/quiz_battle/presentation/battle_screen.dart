import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/battle_controller.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/widgets/battle_widgets.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/widgets/question_view.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/widgets/result_view.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/dau-tri/tran/:matchId`: phòng chờ, đếm ngược, từng câu hỏi và tổng kết,
/// toàn màn hình. Nút quay lại giữa trận phải xác nhận.
class BattleScreen extends ConsumerStatefulWidget {
  const new({required this.matchId, super.key});

  final String matchId;

  @override
  ConsumerState<BattleScreen> createState() => _BattleScreenState();
}

class _BattleScreenState extends ConsumerState<BattleScreen> {
  bool _leaving = false;

  static bool _inPlay(BattlePhase p) =>
      p == BattlePhase.countdown ||
      p == BattlePhase.question ||
      p == BattlePhase.reveal;

  void _exit() {
    if (context.canPop()) {
      context.pop();
    } else {
      context.go(AppRoutes.quizBattle);
    }
  }

  Future<void> _confirmLeave() async {
    final l10n = context.l10n;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.battleLeaveTitle),
        content: Text(l10n.battleLeaveBody),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(false),
            child: Text(l10n.battleLeaveStay),
          ),
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(true),
            child: Text(
              l10n.battleLeaveConfirm,
              style: TextStyle(color: Theme.of(ctx).colorScheme.error),
            ),
          ),
        ],
      ),
    );
    if (ok != true || !mounted) return;
    setState(() => _leaving = true);
    await ref.read(battleProvider(widget.matchId).notifier).leave();
    if (mounted) _exit();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final id = widget.matchId;
    final s = ref.watch(battleProvider(id));
    final myId = ref.watch(currentUserIdProvider) ?? '';

    ref.listen(battleProvider(id).select((v) => v.notice), (_, n) {
      if (n == null) return;
      ScaffoldMessenger.of(context)
        ..hideCurrentSnackBar()
        ..showSnackBar(SnackBar(content: Text(n.message)));
      ref.read(battleProvider(id).notifier).clearNotice();
    });

    final inPlay = _inPlay(s.phase);
    final opponent = s.opponentOf(myId);
    final hubDown =
        s.hubStatus == HubStatus.reconnecting ||
        s.hubStatus == HubStatus.disconnected ||
        s.hubStatus == HubStatus.limited;
    final opponentOffline = inPlay && opponent != null && !opponent.connected;

    return PopScope(
      canPop: !inPlay || _leaving,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop && inPlay) unawaited(_confirmLeave());
      },
      child: Scaffold(
        appBar: s.phase == BattlePhase.finished
            ? null
            : AppBar(
                title: Text(l10n.battleTitle),
                leading: IconButton(
                  tooltip: inPlay ? l10n.battleLeaveTitle : l10n.commonBack,
                  icon: Icon(inPlay ? AppIcons.close : AppIcons.arrowLeft),
                  onPressed: inPlay ? _confirmLeave : _exit,
                ),
              ),
        body: SafeArea(
          child: Column(
            children: [
              if (hubDown)
                BattleBanner(
                  icon: AppIcons.wifiSlash,
                  text: inPlay
                      ? l10n.battleReconnecting
                      : l10n.battleReconnectingShort,
                ),
              if (opponentOffline)
                BattleBanner(
                  icon: AppIcons.warningCircle,
                  text: l10n.battleOpponentOffline(opponent.displayName),
                  danger: true,
                ),
              Expanded(child: _body(context, s, myId)),
            ],
          ),
        ),
      ),
    );
  }

  Widget _body(BuildContext context, BattleState s, String myId) {
    final l10n = context.l10n;
    final id = widget.matchId;
    switch (s.phase) {
      case BattlePhase.joining:
        if (s.error != null) {
          return EmptyState(
            icon: AppIcons.warningCircle,
            title: l10n.battleJoinFailedTitle,
            message: errorMessage(s.error!),
            actionLabel: l10n.commonRetry,
            onAction: ref.read(battleProvider(id).notifier).retry,
            isError: true,
          );
        }
        return Center(
          child: Semantics(
            liveRegion: true,
            label: l10n.battleJoining,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                const CircularProgressIndicator(),
                const SizedBox(height: AppSpacing.lg),
                Text(l10n.battleJoining),
              ],
            ),
          ),
        );
      case BattlePhase.unavailable:
        return EmptyState(
          icon: AppIcons.shieldWarning,
          title: l10n.battleUnavailableTitle,
          message: l10n.battleUnavailableBody,
          actionLabel: l10n.battleBackToLobby,
          onAction: _exit,
        );
      case BattlePhase.waiting:
        return _WaitingView(matchId: id, myId: myId);
      case BattlePhase.countdown:
        return _CountdownView(state: s);
      case BattlePhase.question || BattlePhase.reveal:
        return BattleQuestionView(matchId: id, myId: myId);
      case BattlePhase.finished:
        return BattleResultView(
          matchId: id,
          myId: myId,
          onPlayAgain: _exit,
          onBack: _exit,
        );
    }
  }
}

/// Phòng chờ: mã phòng (sao chép), hai người chơi và nút Sẵn sàng.
class _WaitingView extends ConsumerWidget {
  const new({required this.matchId, required this.myId});

  final String matchId;
  final String myId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final s = ref.watch(battleProvider(matchId));
    final me = s.player(myId);
    final opp = s.opponentOf(myId);
    final controller = ref.read(battleProvider(matchId).notifier);
    final canReady = opp != null && me != null && !me.ready;

    Future<void> copy() async {
      await Clipboard.setData(ClipboardData(text: s.code));
      if (!context.mounted) return;
      ScaffoldMessenger.of(context)
        ..hideCurrentSnackBar()
        ..showSnackBar(SnackBar(content: Text(l10n.battleCodeCopied(s.code))));
    }

    return ListView(
      padding: const EdgeInsets.all(AppSpacing.xl),
      children: [
        Text(l10n.battleRoomCode, style: theme.textTheme.titleSmall),
        const SizedBox(height: AppSpacing.sm),
        Container(
          padding: const EdgeInsets.all(AppSpacing.lg),
          decoration: BoxDecoration(
            color: colors.primarySoft,
            borderRadius: BorderRadius.circular(AppRadius.card),
            border: Border.all(color: theme.colorScheme.primary),
          ),
          child: Column(
            children: [
              Semantics(
                label: l10n.battleRoomCodeSemantic(s.code.split('').join(' ')),
                child: ExcludeSemantics(
                  child: Text(
                    s.code,
                    textAlign: TextAlign.center,
                    style: theme.textTheme.displaySmall?.copyWith(
                      letterSpacing: 8,
                      color: theme.colorScheme.primary,
                    ),
                  ),
                ),
              ),
              const SizedBox(height: AppSpacing.sm),
              OutlinedButton.icon(
                style: OutlinedButton.styleFrom(minimumSize: const Size(0, 48)),
                onPressed: s.code.isEmpty ? null : copy,
                icon: const Icon(AppIcons.copy, size: 20),
                label: Text(l10n.battleCopyCode),
              ),
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.sm),
        Text(
          l10n.battleShareHint,
          style: theme.textTheme.bodyMedium?.copyWith(color: colors.muted),
        ),
        const SizedBox(height: AppSpacing.xl),
        _PlayerRow(
          name: me?.displayName.isNotEmpty ?? false
              ? me!.displayName
              : l10n.battleYou,
          ready: me?.ready ?? false,
          me: true,
        ),
        const SizedBox(height: AppSpacing.md),
        if (opp == null)
          Semantics(
            liveRegion: true,
            label: l10n.battleWaitingOpponent,
            child: ExcludeSemantics(
              child: Container(
                constraints: const BoxConstraints(minHeight: 64),
                padding: const EdgeInsets.all(AppSpacing.lg),
                decoration: BoxDecoration(
                  borderRadius: BorderRadius.circular(AppRadius.card),
                  border: Border.all(color: theme.dividerColor),
                ),
                child: Row(
                  children: [
                    const SizedBox(
                      width: 20,
                      height: 20,
                      child: CircularProgressIndicator(strokeWidth: 2),
                    ),
                    const SizedBox(width: AppSpacing.md),
                    Expanded(
                      child: Text(
                        l10n.battleWaitingOpponent,
                        style: theme.textTheme.bodyMedium,
                      ),
                    ),
                  ],
                ),
              ),
            ),
          )
        else
          _PlayerRow(name: opp.displayName, ready: opp.ready),
        const SizedBox(height: AppSpacing.xl),
        FilledButton(
          style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(56)),
          onPressed: canReady ? controller.ready : null,
          child: Text(
            me?.ready ?? false ? l10n.battleReadyDone : l10n.battleReadyButton,
          ),
        ),
        const SizedBox(height: AppSpacing.sm),
        Text(
          opp == null
              ? l10n.battleWaitingNote
              : (me?.ready ?? false)
              ? l10n.battleReadyWaiting(opp.displayName)
              : l10n.battleOpponentJoined(opp.displayName),
          textAlign: TextAlign.center,
          style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
        ),
      ],
    );
  }
}

class _PlayerRow extends StatelessWidget {
  const new({required this.name, required this.ready, this.me = false});

  final String name;
  final bool ready;
  final bool me;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final label = me ? '$name (${l10n.battleYou})' : name;
    final status = ready ? l10n.battleReadyLabel : l10n.battleNotReadyLabel;
    return Semantics(
      container: true,
      label: '$label, $status',
      child: ExcludeSemantics(
        child: Container(
          constraints: const BoxConstraints(minHeight: 64),
          padding: const EdgeInsets.symmetric(
            horizontal: AppSpacing.lg,
            vertical: AppSpacing.sm,
          ),
          decoration: BoxDecoration(
            color: me ? colors.primarySoft : theme.colorScheme.surface,
            borderRadius: BorderRadius.circular(AppRadius.card),
            border: Border.all(
              color: me ? theme.colorScheme.primary : theme.dividerColor,
            ),
          ),
          child: Row(
            children: [
              Expanded(
                child: Text(
                  label,
                  style: theme.textTheme.titleSmall,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                ),
              ),
              Icon(
                ready ? AppIcons.checkCircle : AppIcons.hourglass,
                size: 20,
                color: ready ? colors.success : colors.muted,
              ),
              const SizedBox(width: AppSpacing.xs),
              Text(
                status,
                style: theme.textTheme.labelMedium?.copyWith(
                  color: ready ? colors.success : colors.muted,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

/// Đếm ngược 3 giây tới câu đầu (hoặc chờ câu kế tiếp khi vào lại).
class _CountdownView extends StatelessWidget {
  const new({required this.state});

  final BattleState state;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    if (state.firstQuestionAt == null) {
      return Center(
        child: Semantics(
          liveRegion: true,
          label: l10n.battleNextQuestion,
          // Khung xương đúng hình câu hỏi + 4 đáp án sắp tới.
          child: Padding(
            padding: const EdgeInsets.all(AppSpacing.lg),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  l10n.battleNextQuestion,
                  style: Theme.of(context).textTheme.bodyMedium
                      ?.copyWith(color: context.appColors.muted),
                ),
                const SizedBox(height: AppSpacing.lg),
                const Skeleton(height: 20),
                const SizedBox(height: AppSpacing.sm),
                const Skeleton(width: 220, height: 20),
                const SizedBox(height: AppSpacing.xl),
                for (var i = 0; i < 4; i++) ...[
                  const Skeleton(height: 52),
                  const SizedBox(height: AppSpacing.md),
                ],
              ],
            ),
          ),
        ),
      );
    }
    return TickingNow(
      interval: const Duration(milliseconds: 100),
      builder: (context, now) {
        final seconds = (state.startsIn(now).inMilliseconds / 1000).ceil();
        return Center(
          child: Semantics(
            liveRegion: true,
            label: seconds > 0
                ? l10n.battleCountdownSemantic('$seconds')
                : l10n.battleCountdownGo,
            child: ExcludeSemantics(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Text(
                    l10n.battleStartingIn,
                    style: theme.textTheme.titleMedium?.copyWith(
                      color: colors.muted,
                    ),
                  ),
                  const SizedBox(height: AppSpacing.md),
                  Text(
                    seconds > 0 ? '$seconds' : l10n.battleCountdownGo,
                    style: theme.textTheme.displayLarge?.copyWith(
                      color: theme.colorScheme.primary,
                      fontFeatures: const [FontFeature.tabularFigures()],
                    ),
                  ),
                ],
              ),
            ),
          ),
        );
      },
    );
  }
}
