import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/focus/data/focus_api.dart';
import 'package:tutorplatform/features/focus/domain/focus.dart';
import 'package:tutorplatform/features/focus/presentation/widgets/sapling.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/tap-trung`: Pomodoro 25 phút — cây lớn dần theo thời gian, rời app quá
/// 10 giây thì cây héo, xong phiên được cộng XP (máy chủ xác nhận giờ).
class FocusScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<FocusScreen> createState() => _FocusScreenState();
}

class _FocusScreenState extends ConsumerState<FocusScreen>
    with WidgetsBindingObserver {
  late final FocusController _controller = FocusController(
    repository: ref.read(focusRepositoryProvider),
    haptic: ref.read(focusHapticProvider),
    keepScreenOn: ref.read(focusKeepScreenOnProvider),
    now: ref.read(focusClockProvider),
  );

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    unawaited(_controller.load());
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    switch (state) {
      // `inactive` (kéo thanh thông báo, hộp thoại hệ thống) không tính.
      case AppLifecycleState.paused || AppLifecycleState.hidden:
        _controller.appLeft();
      case AppLifecycleState.resumed:
        unawaited(_controller.appReturned());
      case AppLifecycleState.inactive || AppLifecycleState.detached:
        break;
    }
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _controller.dispose();
    super.dispose();
  }

  Future<void> _confirmGiveUp() async {
    final l10n = context.l10n;
    final ok = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(l10n.focusGiveUpTitle),
        content: Text(l10n.focusGiveUpBody),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: Text(l10n.focusKeepGoing),
          ),
          TextButton(
            onPressed: () => Navigator.pop(context, true),
            child: Text(l10n.focusGiveUpConfirm),
          ),
        ],
      ),
    );
    if (ok ?? false) await _controller.giveUp();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return ListenableBuilder(
      listenable: _controller,
      builder: (context, _) {
        final s = _controller.state;
        final growing = s.stage == FocusStage.growing;
        return PopScope(
          canPop: !growing,
          onPopInvokedWithResult: (didPop, _) {
            if (!didPop) unawaited(_confirmGiveUp());
          },
          child: Scaffold(
            appBar: AppBar(title: Text(l10n.focusTitle)),
            body: SafeArea(
              child: switch (s.stage) {
                FocusStage.loading => const Center(
                  child: CircularProgressIndicator(),
                ),
                FocusStage.failed => _Failed(
                  error: s.error,
                  onRetry: () => unawaited(_controller.load()),
                ),
                FocusStage.idle => _Idle(
                  state: s,
                  onStart: () => unawaited(_controller.start()),
                ),
                FocusStage.growing => _Growing(
                  state: s,
                  onGiveUp: () => unawaited(_confirmGiveUp()),
                ),
                FocusStage.wilted || FocusStage.done => _Result(
                  state: s,
                  onAgain: _controller.again,
                ),
              },
            ),
          ),
        );
      },
    );
  }
}

String _clock(Duration d) {
  final s = d.inSeconds.clamp(0, 359999);
  return '${(s ~/ 60).toString().padLeft(2, '0')}:'
      '${(s % 60).toString().padLeft(2, '0')}';
}

class _Idle extends StatelessWidget {
  const new({required this.state, required this.onStart});

  final FocusState state;
  final VoidCallback onStart;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final sum = state.summary;
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        Text(l10n.focusHeadline, style: theme.textTheme.headlineSmall),
        const SizedBox(height: AppSpacing.sm),
        Text(
          l10n.focusIntro,
          style: theme.textTheme.bodyLarge?.copyWith(color: colors.muted),
        ),
        const SizedBox(height: AppSpacing.lg),
        const Center(child: Sapling(progress: 0.22, size: 160)),
        const SizedBox(height: AppSpacing.md),
        _Stats(summary: sum),
        const SizedBox(height: AppSpacing.lg),
        FilledButton.icon(
          onPressed: state.busy ? null : onStart,
          icon: const Icon(AppIcons.timer, size: 20),
          label: Text(l10n.focusStart),
        ),
        if (state.error != null) ...[
          const SizedBox(height: AppSpacing.sm),
          Text(
            errorMessage(state.error!),
            style: theme.textTheme.bodyMedium?.copyWith(
              color: theme.colorScheme.error,
            ),
          ),
        ],
        const SizedBox(height: AppSpacing.xl),
        _Garden(trees: sum.garden),
      ],
    );
  }
}

class _Stats extends StatelessWidget {
  const new({required this.summary});

  final FocusSummary summary;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final numbers = theme.textTheme.titleLarge?.copyWith(
      fontFeatures: const [FontFeature.tabularFigures()],
    );
    Widget cell(String value, String label) => Expanded(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(value, style: numbers),
          Text(
            label,
            style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
          ),
        ],
      ),
    );
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            cell('${summary.completedToday}', l10n.focusStatToday),
            cell('${summary.totalMinutes}', l10n.focusStatMinutes),
            cell('${summary.totalXp}', l10n.focusStatXp),
          ],
        ),
        const SizedBox(height: AppSpacing.sm),
        Text(
          summary.xpSessionsLeftToday > 0
              ? l10n.focusXpLeft(summary.xpSessionsLeftToday)
              : l10n.focusXpNone,
          style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
        ),
      ],
    );
  }
}

class _Garden extends StatelessWidget {
  const new({required this.trees});

  final List<FocusTree> trees;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(l10n.focusGarden, style: theme.textTheme.titleMedium),
        const SizedBox(height: AppSpacing.sm),
        if (trees.isEmpty)
          Text(
            l10n.focusGardenEmpty,
            style: theme.textTheme.bodyMedium?.copyWith(color: colors.muted),
          )
        else
          Wrap(
            spacing: AppSpacing.xs,
            runSpacing: AppSpacing.xs,
            children: [
              // Cũ bên trái, mới bên phải như hàng cây trồng dần.
              for (final t in trees.reversed)
                Semantics(
                  label: t.status == FocusStatus.completed
                      ? l10n.focusTreeCompleted(formatDateTime(t.startedAt))
                      : l10n.focusTreeWilted(formatDateTime(t.startedAt)),
                  child: DecoratedBox(
                    decoration: BoxDecoration(
                      color: colors.primarySoft.withValues(alpha: 0.5),
                      borderRadius: BorderRadius.circular(AppRadius.control),
                    ),
                    child: Sapling(
                      progress: 1,
                      wilted: t.status == FocusStatus.wilted,
                      size: 52,
                    ),
                  ),
                ),
            ],
          ),
      ],
    );
  }
}

class _Growing extends StatelessWidget {
  const new({required this.state, required this.onGiveUp});

  final FocusState state;
  final VoidCallback onGiveUp;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final time = _clock(state.remaining);
    return LayoutBuilder(
      builder: (context, box) {
        final ring = (box.maxWidth - AppSpacing.xl * 2).clamp(200.0, 300.0);
        return SingleChildScrollView(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            children: [
              const SizedBox(height: AppSpacing.md),
              FocusRing(
                progress: state.progress,
                size: ring,
                child: Sapling(progress: state.progress, size: ring * 0.72),
              ),
              const SizedBox(height: AppSpacing.lg),
              Semantics(
                label: l10n.focusTimeLeft(time),
                excludeSemantics: true,
                child: Text(
                  time,
                  style: theme.textTheme.displayMedium?.copyWith(
                    fontFeatures: const [FontFeature.tabularFigures()],
                  ),
                ),
              ),
              const SizedBox(height: AppSpacing.xs),
              Text(
                state.remaining == Duration.zero
                    ? l10n.focusSaving
                    : l10n.focusGrowing,
                textAlign: TextAlign.center,
                style: theme.textTheme.bodyMedium?.copyWith(
                  color: colors.muted,
                ),
              ),
              if (state.error != null) ...[
                const SizedBox(height: AppSpacing.sm),
                Text(
                  errorMessage(state.error!),
                  textAlign: TextAlign.center,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: colors.warning,
                  ),
                ),
              ],
              const SizedBox(height: AppSpacing.xl),
              OutlinedButton(
                onPressed: onGiveUp,
                child: Text(l10n.focusGiveUp),
              ),
            ],
          ),
        );
      },
    );
  }
}

class _Result extends StatelessWidget {
  const new({required this.state, required this.onAgain});

  final FocusState state;
  final VoidCallback onAgain;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final done = state.stage == FocusStage.done;
    final c = state.completion;
    final body = done
        ? [
            if (c != null && c.xpAwarded > 0)
              Text(
                l10n.focusDoneXp(c.xpAwarded),
                textAlign: TextAlign.center,
                style: theme.textTheme.headlineMedium?.copyWith(
                  color: theme.colorScheme.primary,
                ),
              )
            else
              Text(l10n.focusDoneCapped, textAlign: TextAlign.center),
            const SizedBox(height: AppSpacing.sm),
            Text(
              l10n.focusDoneToday(c?.completedToday ?? 1),
              textAlign: TextAlign.center,
              style: theme.textTheme.bodyMedium?.copyWith(color: colors.muted),
            ),
          ]
        : [
            Text(
              switch (state.wiltReason) {
                WiltReason.leftApp => l10n.focusWiltedLeft(state.awaySeconds),
                WiltReason.gaveUp => l10n.focusWiltedGaveUp,
                _ => l10n.focusWiltedInterrupted,
              },
              textAlign: TextAlign.center,
              style: theme.textTheme.bodyLarge?.copyWith(color: colors.muted),
            ),
          ];
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        const SizedBox(height: AppSpacing.md),
        Center(
          child: Sapling(
            progress: done ? 1 : state.progress.clamp(0.3, 1),
            wilted: !done,
            bloom: done,
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        Text(
          done ? l10n.focusDoneTitle : l10n.focusWiltedTitle,
          textAlign: TextAlign.center,
          style: theme.textTheme.headlineSmall,
        ),
        const SizedBox(height: AppSpacing.sm),
        ...body,
        const SizedBox(height: AppSpacing.xl),
        FilledButton(onPressed: onAgain, child: Text(l10n.focusAgain)),
        const SizedBox(height: AppSpacing.xl),
        _Garden(trees: state.summary.garden),
      ],
    );
  }
}

class _Failed extends StatelessWidget {
  const new({required this.error, required this.onRetry});

  final Object? error;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(
              error == null ? l10n.focusLoadFailed : errorMessage(error!),
              textAlign: TextAlign.center,
            ),
            const SizedBox(height: AppSpacing.md),
            OutlinedButton(onPressed: onRetry, child: Text(l10n.focusRetry)),
          ],
        ),
      ),
    );
  }
}
