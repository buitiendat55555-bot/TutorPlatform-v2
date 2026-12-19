import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/haptics.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/celebration.dart';
import 'package:tutorplatform/core/widgets/ds/motion.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/stage_switcher.dart';
import 'package:tutorplatform/features/focus/data/focus_api.dart';
import 'package:tutorplatform/features/focus/domain/focus.dart';
import 'package:tutorplatform/features/focus/presentation/widgets/sapling.dart';
import 'package:tutorplatform/features/gamification/data/gamification_api.dart';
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

  var _xpRefreshed = false;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    _controller.addListener(_refreshXpOnDone);
    unawaited(_controller.load());
  }

  /// Đợt 16: xong phiên có cộng XP ⇒ tải lại thành tích (chip cấp ở tab Tài
  /// khoản thấy lên cấp và bắn pháo giấy).
  void _refreshXpOnDone() {
    final s = _controller.state;
    if (_xpRefreshed || s.stage != FocusStage.done) return;
    if ((s.completion?.xpAwarded ?? 0) <= 0) return;
    _xpRefreshed = true;
    ref.invalidate(gamificationMeProvider);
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
    _controller
      ..removeListener(_refreshXpOnDone)
      ..dispose();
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
              child: StageSwitcher(
                // Héo và xong dùng chung màn kết quả: vẫn chuyển mượt.
                stageKey: s.stage,
                child: switch (s.stage) {
                  FocusStage.loading => const _Loading(),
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
    // Đợt 12: tiêu đề nằm trên dải giấy ô li có lề đỏ như trang chủ.
    final header = NotebookBackground(
      margin: AppSpacing.lg - 6,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(
          AppSpacing.lg + 4,
          AppSpacing.md,
          AppSpacing.lg,
          AppSpacing.lg,
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(
              l10n.focusHeadline(sum.sessionMinutes),
              style: theme.textTheme.headlineSmall,
            ),
            const SizedBox(height: AppSpacing.sm),
            Text(
              l10n.focusIntro,
              style: theme.textTheme.bodyLarge?.copyWith(color: colors.muted),
            ),
          ],
        ),
      ),
    );
    return ListView(
      padding: const EdgeInsets.fromLTRB(0, 0, 0, AppSpacing.lg),
      children: [
        header,
        Padding(
          padding: const EdgeInsets.symmetric(horizontal: AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: _body(context, l10n, theme, sum),
          ),
        ),
      ],
    );
  }

  List<Widget> _body(
    BuildContext context,
    AppStrings l10n,
    ThemeData theme,
    FocusSummary sum,
  ) {
    return [
      // "Chậu cây trên trang vở": mầm non + lời nhắn viết tay.
      PaperCard(
        tone: PaperTone.raised,
        padding: EdgeInsets.zero,
        clip: true,
        child: NotebookBackground(
          showMargin: false,
          child: Padding(
            padding: const EdgeInsets.all(AppSpacing.lg),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                const Center(child: Sapling(progress: 0.22, size: 160)),
                Center(child: HandNote(l10n.focusNote, size: 24)),
              ],
            ),
          ),
        ),
      ),
      const SizedBox(height: AppSpacing.lg),
      _Stats(summary: sum),
      const SizedBox(height: AppSpacing.lg),
      FilledButton.icon(
        onPressed: state.busy
            ? null
            : () {
                AppHaptics.important();
                onStart();
              },
        icon: const Icon(AppIcons.timer, size: 20),
        label: Text(l10n.focusStart(sum.sessionMinutes)),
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
    ];
  }
}

/// Đợt 12: ba số đọc ngay được — XP hôm nay, chuỗi ngày, phiên hôm nay —
/// dòng tổng cộng nhỏ bên dưới.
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
    Widget cell(IconData icon, Color tint, int value, String label) => Expanded(
      child: Semantics(
        label: '$value $label',
        excludeSemantics: true,
        child: Column(
          children: [
            Row(
              mainAxisSize: MainAxisSize.min,
              spacing: AppSpacing.xs,
              children: [
                Icon(icon, size: 18, color: tint),
                // Đợt 16: số thống kê đếm lên.
                CountUpText(value: value, format: (v) => '$v', style: numbers),
              ],
            ),
            Text(
              label,
              textAlign: TextAlign.center,
              style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
            ),
          ],
        ),
      ),
    );
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        PaperCard(
          tone: PaperTone.raised,
          padding: const EdgeInsets.symmetric(
            vertical: AppSpacing.md,
            horizontal: AppSpacing.sm,
          ),
          child: IntrinsicHeight(
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                cell(
                  AppIcons.lightning,
                  colors.accent,
                  summary.xpToday,
                  l10n.focusStatXpToday,
                ),
                const VerticalDivider(width: 1),
                cell(
                  AppIcons.fire,
                  theme.colorScheme.error,
                  summary.streakDays,
                  l10n.focusStatStreak,
                ),
                const VerticalDivider(width: 1),
                cell(
                  AppIcons.plant,
                  theme.colorScheme.primary,
                  summary.completedToday,
                  l10n.focusStatToday,
                ),
              ],
            ),
          ),
        ),
        const SizedBox(height: AppSpacing.sm),
        Text(
          [
            l10n.focusTotals(summary.totalMinutes, summary.totalXp),
            if (summary.xpSessionsLeftToday > 0)
              l10n.focusXpLeft(summary.xpSessionsLeftToday)
            else
              l10n.focusXpNone,
          ].join(' · '),
          style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
        ),
      ],
    );
  }
}

/// Khu vườn trên một trang vở (Đợt 12): cây đứng thành hàng trên dòng kẻ,
/// cũ bên trái, mới bên phải; lời đếm viết tay.
class _Garden extends StatelessWidget {
  const new({required this.trees});

  final List<FocusTree> trees;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final grown = trees.where((t) => t.status == FocusStatus.completed).length;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Expanded(
              child: Text(l10n.focusGarden, style: theme.textTheme.titleMedium),
            ),
            if (trees.isNotEmpty) HandNote(l10n.focusGardenCount(grown)),
          ],
        ),
        const SizedBox(height: AppSpacing.sm),
        if (trees.isEmpty)
          Text(
            l10n.focusGardenEmpty,
            style: theme.textTheme.bodyMedium?.copyWith(color: colors.muted),
          )
        else
          SizedBox(
            width: double.infinity,
            child: PaperCard(
              tone: PaperTone.raised,
              padding: EdgeInsets.zero,
              clip: true,
              child: NotebookBackground(
                fadeBottom: false,
                child: Padding(
                  padding: const EdgeInsets.fromLTRB(
                    AppSpacing.xl,
                    AppSpacing.sm,
                    AppSpacing.md,
                    AppSpacing.sm,
                  ),
                  child: Wrap(
                    spacing: AppSpacing.xs,
                    runSpacing: AppSpacing.xs,
                    children: [
                      for (final t in trees.reversed)
                        Semantics(
                          label: t.status == FocusStatus.completed
                              ? l10n.focusTreeCompleted(
                                  formatDateTime(t.startedAt),
                                )
                              : l10n.focusTreeWilted(
                                  formatDateTime(t.startedAt),
                                ),
                          child: Sapling(
                            progress: 1,
                            wilted: t.status == FocusStatus.wilted,
                            size: 56,
                          ),
                        ),
                    ],
                  ),
                ),
              ),
            ),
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
        // Đợt 12: cây trồng trên trang vở; lời nhắn viết tay đổi theo giai
        // đoạn lớn của cây; XP hôm nay + chuỗi ngày ở dưới.
        final stage = state.progress < 1 / 3
            ? l10n.focusStageSprout
            : state.progress < 2 / 3
            ? l10n.focusStageYoung
            : l10n.focusStageAlmost;
        return NotebookBackground(
          child: _growingBody(context, l10n, theme, colors, ring, time, stage),
        );
      },
    );
  }

  Widget _growingBody(
    BuildContext context,
    AppStrings l10n,
    ThemeData theme,
    AppColorsExtension colors,
    double ring,
    String time,
    String stage,
  ) {
    final sum = state.summary;
    return Builder(
      builder: (context) {
        return SingleChildScrollView(
          padding: const EdgeInsets.all(AppSpacing.lg),
          // Cột rộng hết màn: nếu không, cột co theo vòng tròn và dồn sang
          // trái trên máy thật (thấy ở ảnh máy ảo Đợt 5).
          child: SizedBox(
            width: double.infinity,
            child: Column(
              children: [
                const SizedBox(height: AppSpacing.md),
                FocusRing(
                  progress: state.progress,
                  size: ring,
                  child: GrowingSapling(
                    progress: state.progress,
                    size: ring * 0.72,
                  ),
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
                const SizedBox(height: AppSpacing.md),
                HandNote(stage, size: 24),
                const SizedBox(height: AppSpacing.lg),
                OutlinedButton(
                  onPressed: onGiveUp,
                  child: Text(l10n.focusGiveUp),
                ),
                const SizedBox(height: AppSpacing.xl),
                Row(
                  mainAxisAlignment: MainAxisAlignment.center,
                  spacing: AppSpacing.xs,
                  children: [
                    Icon(AppIcons.lightning, size: 16, color: colors.accent),
                    Icon(
                      AppIcons.fire,
                      size: 16,
                      color: theme.colorScheme.error,
                    ),
                    Flexible(
                      child: Text(
                        l10n.focusTodayLine(sum.xpToday, sum.streakDays),
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: colors.muted,
                        ),
                      ),
                    ),
                  ],
                ),
              ],
            ),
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
            if (state.streakGrew) ...[
              const SizedBox(height: AppSpacing.lg),
              StreakUnlock(days: state.summary.streakDays),
            ],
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
        if (done)
          // Cây nở hoa + con dấu bút đỏ "Xong!" + pháo giấy (một lần).
          ConfettiBurst(
            child: SizedBox(
              width: double.infinity,
              height: 220,
              child: Center(
                child: SizedBox(
                  width: 280,
                  child: Stack(
                    alignment: Alignment.center,
                    children: [
                      const Sapling(progress: 1, bloom: true),
                      Positioned(
                        right: 0,
                        top: 0,
                        child: CelebrationStamp(
                          label: l10n.focusStamp,
                          size: 96,
                        ),
                      ),
                    ],
                  ),
                ),
              ),
            ),
          )
        else
          Center(
            child: Sapling(
              progress: state.progress.clamp(0.3, 1),
              wilted: true,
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
    final error = this.error;
    return error == null
        ? EmptyState(
            icon: AppIcons.warningCircle,
            title: l10n.focusLoadFailed,
            actionLabel: l10n.focusRetry,
            onAction: onRetry,
            isError: true,
          )
        : ErrorState(error: error, onRetry: onRetry);
  }
}

/// Khung đúng hình màn bắt đầu (tiêu đề, lời dẫn, cây, 3 con số, nút) trong
/// lúc tải tóm tắt — không dùng vòng xoay.
class _Loading extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) {
    Widget stat() => const Expanded(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Skeleton(width: 36, height: 22),
          SizedBox(height: AppSpacing.xs),
          Skeleton(width: 72, height: 12),
        ],
      ),
    );
    // Trình đọc màn hình nghe "Đang tải…" (khung xương tự ẩn khỏi ngữ nghĩa).
    return Semantics(
      label: context.l10n.commonLoading,
      liveRegion: true,
      child: ListView(
        physics: const NeverScrollableScrollPhysics(),
        padding: const EdgeInsets.all(AppSpacing.lg),
        children: [
          const Skeleton(width: 240, height: 26),
          const SizedBox(height: AppSpacing.sm),
          const Skeleton(),
          const SizedBox(height: AppSpacing.xs),
          const Skeleton(width: 200),
          const SizedBox(height: AppSpacing.lg),
          const Center(child: Skeleton.circle(size: 160)),
          const SizedBox(height: AppSpacing.md),
          Row(children: [stat(), stat(), stat()]),
          const SizedBox(height: AppSpacing.lg),
          const Skeleton(height: 48, radius: AppRadius.control),
        ],
      ),
    );
  }
}

/// Mốc chuỗi ngày học có thêm chữ "Mốc mới!".
const streakMilestones = {3, 7, 14, 21, 30, 50, 100};

/// Chuỗi ngày học vừa tăng (Đợt 17): ngọn lửa bật lên + vòng sáng, số ngày,
/// lời nhắn viết tay; mốc 3/7/14/… có thêm "Mốc mới!".
class StreakUnlock extends StatelessWidget {
  const new({required this.days, super.key});

  final int days;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final flame = theme.colorScheme.error;
    final milestone = streakMilestones.contains(days);
    return PaperCard(
      tone: PaperTone.raised,
      padding: const EdgeInsets.all(AppSpacing.md),
      child: Row(
        children: [
          UnlockReveal(
            size: 72,
            glowColor: flame,
            delay: const Duration(milliseconds: 700),
            child: Icon(AppIcons.fire, size: 44, color: flame),
          ),
          const SizedBox(width: AppSpacing.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  l10n.focusStreakUp(days),
                  style: theme.textTheme.titleMedium,
                ),
                const SizedBox(height: AppSpacing.xs),
                Text(
                  days == 1 ? l10n.focusStreakStart : l10n.focusStreakNext,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: colors.muted,
                  ),
                ),
                if (milestone) ...[
                  const SizedBox(height: AppSpacing.xs),
                  HandNote(l10n.focusStreakMilestone, color: flame),
                ],
              ],
            ),
          ),
        ],
      ),
    );
  }
}
