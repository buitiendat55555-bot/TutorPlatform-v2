import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_transitions.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
import 'package:tutorplatform/features/classroom/domain/break_timer.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `mm:ss` (hoặc `h:mm:ss` khi ≥ 1 giờ), làm tròn lên giây để không hiện
/// `00:00` trước khi đổi pha.
String formatCountdown(Duration d) {
  final total = (d.inMilliseconds / 1000).ceil().clamp(0, 359999);
  final h = total ~/ 3600;
  final m = (total % 3600) ~/ 60;
  final s = total % 60;
  String two(int v) => v.toString().padLeft(2, '0');
  return h > 0 ? '$h:${two(m)}:${two(s)}' : '${two(m)}:${two(s)}';
}

/// Đồng hồ nhỏ nổi ở góc phòng học, kéo được (giữ trong khung cha). Chạm ⇒
/// [onTap] (mở bảng chi tiết / cài đặt).
class FloatingBreakTimer extends StatefulWidget {
  const new({required this.timer, required this.onTap, super.key});

  final BreakTimerController timer;
  final VoidCallback onTap;

  /// Kích thước tối thiểu; chiều cao kéo thả dùng [maxHeight] (chữ phóng to).
  static const Size size = Size(148, 48);
  static const double maxHeight = 80;

  @override
  State<FloatingBreakTimer> createState() => _FloatingBreakTimerState();
}

class _FloatingBreakTimerState extends State<FloatingBreakTimer> {
  /// Toạ độ góc trên-trái; `null` ⇒ mặc định góc trên phải.
  Offset? _pos;

  @override
  Widget build(BuildContext context) {
    return LayoutBuilder(
      builder: (context, constraints) {
        const size = FloatingBreakTimer.size;
        final maxX = math.max(0, constraints.maxWidth - size.width).toDouble();
        final maxY = math
            .max(0, constraints.maxHeight - FloatingBreakTimer.maxHeight)
            .toDouble();
        final pos = _pos ?? Offset(maxX - AppSpacing.lg, AppSpacing.xxxl + 8);
        final clamped = Offset(pos.dx.clamp(0, maxX), pos.dy.clamp(0, maxY));
        return Stack(
          children: [
            Positioned(
              left: clamped.dx,
              top: clamped.dy,
              child: GestureDetector(
                onPanUpdate: (d) => setState(() => _pos = clamped + d.delta),
                child: ListenableBuilder(
                  listenable: widget.timer,
                  builder: (context, _) => _TimerChip(
                    status: widget.timer.status,
                    onTap: widget.onTap,
                  ),
                ),
              ),
            ),
          ],
        );
      },
    );
  }
}

class _TimerChip extends StatelessWidget {
  const new({required this.status, required this.onTap});

  final BreakStatus status;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final rest = status.phase == BreakPhase.rest;
    final phase = rest ? l10n.breakTimerPhaseRest : l10n.breakTimerPhaseStudy;
    final time = formatCountdown(status.remaining);
    return ConstrainedBox(
      // Rộng cố định, cao theo chữ (chữ lớn không tràn), tối thiểu 48.
      constraints: BoxConstraints(
        minWidth: FloatingBreakTimer.size.width,
        maxWidth: FloatingBreakTimer.size.width,
        minHeight: FloatingBreakTimer.size.height,
      ),
      child: PaperCard(
        tone: PaperTone.raised,
        onTap: onTap,
        semanticLabel: l10n.breakTimerChipSemantics(phase, time),
        padding: const EdgeInsets.symmetric(
          horizontal: AppSpacing.md,
          vertical: AppSpacing.xs,
        ),
        child: ExcludeSemantics(
          child: Row(
            children: [
              Icon(
                rest ? AppIcons.coffee : AppIcons.timer,
                size: 20,
                color: scheme.primary,
              ),
              const SizedBox(width: AppSpacing.sm),
              Expanded(
                child: Column(
                  mainAxisAlignment: MainAxisAlignment.center,
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      time,
                      style: theme.textTheme.titleMedium?.copyWith(
                        fontFeatures: AppTypography.tabular,
                        height: 1.1,
                      ),
                    ),
                    Text(
                      phase,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: theme.textTheme.labelSmall?.copyWith(
                        color: context.appColors.muted,
                        height: 1.1,
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

/// Bảng đồng hồ giải lao: gia sư chọn chu kỳ, bắt đầu/đặt lại/dừng; học viên
/// chỉ xem.
Future<void> showBreakTimerSheet(
  BuildContext context, {
  required bool isTutor,
  required BreakTimerController timer,
  required Future<void> Function(int study, int rest) onStart,
  required Future<void> Function() onStop,
}) => showModalBottomSheet<void>(
  context: context,
  isScrollControlled: true,
  showDragHandle: true,
  builder: (ctx) => _BreakTimerSheet(
    isTutor: isTutor,
    timer: timer,
    onStart: onStart,
    onStop: onStop,
  ),
);

class _BreakTimerSheet extends StatefulWidget {
  const new({
    required this.isTutor,
    required this.timer,
    required this.onStart,
    required this.onStop,
  });

  final bool isTutor;
  final BreakTimerController timer;
  final Future<void> Function(int study, int rest) onStart;
  final Future<void> Function() onStop;

  @override
  State<_BreakTimerSheet> createState() => _BreakTimerSheetState();
}

class _BreakTimerSheetState extends State<_BreakTimerSheet> {
  late int _study = widget.timer.config.studyMinutes;
  late int _rest = widget.timer.config.breakMinutes;
  bool _busy = false;

  static const _presets = [(25, 5), (50, 10), (1, 1)];

  Future<void> _run(Future<void> Function() action) async {
    setState(() => _busy = true);
    unawaited(HapticFeedback.selectionClick());
    try {
      await action();
    } finally {
      if (mounted) Navigator.of(context).pop();
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final running = widget.timer.running;
    final config = widget.timer.config;
    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(
          AppSpacing.xl,
          0,
          AppSpacing.xl,
          AppSpacing.xl,
        ),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(l10n.breakTimerOpen, style: theme.textTheme.titleLarge),
            const SizedBox(height: AppSpacing.sm),
            Text(
              widget.isTutor
                  ? l10n.breakTimerSetupHint
                  : l10n.breakTimerStudentInfo(
                      config.studyMinutes,
                      config.breakMinutes,
                    ),
              style: theme.textTheme.bodyMedium?.copyWith(
                color: context.appColors.muted,
              ),
            ),
            if (running) ...[
              const SizedBox(height: AppSpacing.lg),
              ListenableBuilder(
                listenable: widget.timer,
                builder: (context, _) {
                  final s = widget.timer.status;
                  final phase = s.phase == BreakPhase.rest
                      ? l10n.breakTimerPhaseRest
                      : l10n.breakTimerPhaseStudy;
                  return Text(
                    '$phase · ${formatCountdown(s.remaining)}',
                    style: theme.textTheme.titleMedium?.copyWith(
                      fontFeatures: AppTypography.tabular,
                    ),
                  );
                },
              ),
            ],
            if (widget.isTutor) ...[
              const SizedBox(height: AppSpacing.xl),
              Text(l10n.breakTimerPresets, style: theme.textTheme.labelLarge),
              const SizedBox(height: AppSpacing.sm),
              Wrap(
                spacing: AppSpacing.sm,
                runSpacing: AppSpacing.sm,
                children: [
                  for (final (s, r) in _presets)
                    ChoiceChip(
                      label: Text(
                        s == 1 ? l10n.breakTimerPresetQuick : '$s / $r',
                        style: const TextStyle(
                          fontFeatures: AppTypography.tabular,
                        ),
                      ),
                      selected: _study == s && _rest == r,
                      onSelected: (_) => setState(() {
                        _study = s;
                        _rest = r;
                      }),
                    ),
                ],
              ),
              const SizedBox(height: AppSpacing.lg),
              _Stepper(
                label: l10n.breakTimerStudy,
                value: _study,
                min: 1,
                max: 120,
                step: 5,
                onChanged: (v) => setState(() => _study = v),
              ),
              const SizedBox(height: AppSpacing.sm),
              _Stepper(
                label: l10n.breakTimerRest,
                value: _rest,
                min: 1,
                max: 60,
                step: 1,
                onChanged: (v) => setState(() => _rest = v),
              ),
              const SizedBox(height: AppSpacing.xl),
              Row(
                children: [
                  if (running) ...[
                    Expanded(
                      child: OutlinedButton(
                        onPressed: _busy ? null : () => _run(widget.onStop),
                        child: Text(l10n.breakTimerStop),
                      ),
                    ),
                    const SizedBox(width: AppSpacing.md),
                  ],
                  Expanded(
                    child: FilledButton(
                      onPressed: _busy
                          ? null
                          : () => _run(() => widget.onStart(_study, _rest)),
                      child: Text(
                        running ? l10n.breakTimerRestart : l10n.breakTimerStart,
                      ),
                    ),
                  ),
                ],
              ),
            ],
          ],
        ),
      ),
    );
  }
}

class _Stepper extends StatelessWidget {
  const new({
    required this.label,
    required this.value,
    required this.min,
    required this.max,
    required this.step,
    required this.onChanged,
  });

  final String label;
  final int value;
  final int min;
  final int max;
  final int step;
  final ValueChanged<int> onChanged;

  int _down() {
    // 25 → 20 → … → 5 → 1 (bước nhỏ nhất về 1 phút).
    final next = value - step;
    return next < min ? min : (value > step ? next : min);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return Row(
      children: [
        Expanded(child: Text(label, style: theme.textTheme.bodyLarge)),
        IconButton.outlined(
          tooltip: l10n.breakTimerDecrease(label),
          onPressed: value > min ? () => onChanged(_down()) : null,
          icon: const Icon(AppIcons.minus),
        ),
        SizedBox(
          width: 88,
          child: Text(
            l10n.breakTimerMinutes(value),
            textAlign: TextAlign.center,
            style: theme.textTheme.titleMedium?.copyWith(
              fontFeatures: AppTypography.tabular,
            ),
          ),
        ),
        IconButton.outlined(
          tooltip: l10n.breakTimerIncrease(label),
          onPressed: value < max
              ? () => onChanged(
                  math.min(max, value == 1 && step > 1 ? step : value + step),
                )
              : null,
          icon: const Icon(AppIcons.plus),
        ),
      ],
    );
  }
}

/// Màn giải lao phủ phòng học: đếm ngược tới giờ học lại + bài tập mắt (tự
/// chuyển bài mỗi 20 giây, có nút bài tiếp). Đóng sớm bằng "Quay lại lớp".
class BreakScreen extends StatefulWidget {
  const new({required this.timer, required this.onClose, super.key});

  final BreakTimerController timer;
  final VoidCallback onClose;

  @override
  State<BreakScreen> createState() => _BreakScreenState();
}

class _BreakScreenState extends State<BreakScreen> {
  int _step = 0;
  Timer? _auto;

  static const _stepEvery = Duration(seconds: 20);

  @override
  void initState() {
    super.initState();
    _auto = Timer.periodic(_stepEvery, (_) => _next());
  }

  void _next() {
    if (!mounted) return;
    setState(() => _step = (_step + 1) % 4);
  }

  @override
  void dispose() {
    _auto?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final steps = [
      (AppIcons.eye, l10n.eyeFarTitle, l10n.eyeFarBody),
      (AppIcons.eyes, l10n.eyeBlinkTitle, l10n.eyeBlinkBody),
      (AppIcons.circle, l10n.eyeFollowTitle, l10n.eyeFollowBody),
      (AppIcons.handPalm, l10n.eyePalmTitle, l10n.eyePalmBody),
    ];
    final (icon, title, body) = steps[_step];
    final reduce = MediaQuery.disableAnimationsOf(context);
    return Material(
      color: theme.colorScheme.surface,
      child: SafeArea(
        child: LayoutBuilder(
          builder: (context, box) => SingleChildScrollView(
            padding: const EdgeInsets.all(AppSpacing.xl),
            child: ConstrainedBox(
              constraints: BoxConstraints(
                minHeight: box.maxHeight - AppSpacing.xl * 2,
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    children: [
                      Icon(AppIcons.coffee, color: theme.colorScheme.primary),
                      const SizedBox(width: AppSpacing.sm),
                      Expanded(
                        child: Text(
                          l10n.breakScreenTitle,
                          style: theme.textTheme.headlineSmall,
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: AppSpacing.md),
                  ListenableBuilder(
                    listenable: widget.timer,
                    builder: (context, _) {
                      final s = widget.timer.status;
                      final config = widget.timer.config;
                      final totalMin = s.phase == BreakPhase.rest
                          ? config.breakMinutes
                          : config.studyMinutes;
                      final total = Duration(minutes: math.max(1, totalMin));
                      final value =
                          (s.remaining.inMilliseconds / total.inMilliseconds)
                              .clamp(0.0, 1.0);
                      return Column(
                        children: [
                          _BreakRing(
                            value: value,
                            time: formatCountdown(s.remaining),
                          ),
                          const SizedBox(height: AppSpacing.sm),
                          Text(
                            l10n.breakScreenRemaining(
                              formatCountdown(s.remaining),
                            ),
                            style: theme.textTheme.titleMedium?.copyWith(
                              color: colors.muted,
                              fontFeatures: AppTypography.tabular,
                            ),
                          ),
                        ],
                      );
                    },
                  ),
                  const SizedBox(height: AppSpacing.md),
                  Center(
                    child: HandNote(
                      l10n.breakScreenHandNote,
                      textAlign: TextAlign.center,
                    ),
                  ),
                  const SizedBox(height: AppSpacing.lg),
                  AnimatedSwitcher(
                    duration: reduce
                        ? Duration.zero
                        : const Duration(milliseconds: 220),
                    switchInCurve: SoftPageTransitionsBuilder.easing,
                    child: _ExerciseCard(
                      key: ValueKey(_step),
                      icon: icon,
                      title: title,
                      body: body,
                      animateDot: _step == 2 && !reduce,
                      label: l10n.breakScreenStep(_step + 1, steps.length),
                    ),
                  ),
                  const SizedBox(height: AppSpacing.lg),
                  Row(
                    children: [
                      Expanded(
                        child: OutlinedButton(
                          onPressed: () {
                            _auto?.cancel();
                            _auto = Timer.periodic(_stepEvery, (_) => _next());
                            _next();
                          },
                          child: Text(l10n.breakScreenNext),
                        ),
                      ),
                      const SizedBox(width: AppSpacing.md),
                      Expanded(
                        child: FilledButton(
                          onPressed: widget.onClose,
                          child: Text(l10n.breakScreenBack),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// Vòng tiến trình lớn của màn giải lao: số đếm `display` ở giữa, chậu cây
/// nhỏ phía trên; vòng tụt dần theo thời gian còn lại.
class _BreakRing extends StatelessWidget {
  const new({required this.value, required this.time});

  final double value;
  final String time;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    return SizedBox(
      width: 200,
      height: 200,
      child: Stack(
        alignment: Alignment.center,
        children: [
          CustomPaint(
            size: const Size.square(200),
            painter: _RingPainter(
              value: value,
              track: colors.surfaceAlt,
              color: theme.colorScheme.primary,
            ),
          ),
          Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Illustration(IllustrationKind.plant, size: 64),
              Text(
                time,
                style: theme.textTheme.displayMedium?.copyWith(
                  fontFeatures: AppTypography.tabular,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

class _RingPainter extends CustomPainter {
  const new({required this.value, required this.track, required this.color});

  final double value;
  final Color track;
  final Color color;

  @override
  void paint(Canvas canvas, Size size) {
    const stroke = 12.0;
    final rect = (Offset.zero & size).deflate(stroke / 2);
    final base = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = stroke
      ..strokeCap = StrokeCap.round
      ..color = track;
    canvas.drawArc(rect, 0, math.pi * 2, false, base);
    if (value > 0) {
      canvas.drawArc(
        rect,
        -math.pi / 2,
        math.pi * 2 * value,
        false,
        base..color = color,
      );
    }
  }

  @override
  bool shouldRepaint(_RingPainter old) =>
      old.value != value || old.track != track || old.color != color;
}

class _ExerciseCard extends StatelessWidget {
  const new({
    required this.icon,
    required this.title,
    required this.body,
    required this.animateDot,
    required this.label,
    super.key,
  });

  final IconData icon;
  final String title;
  final String body;
  final bool animateDot;
  final String label;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    return PaperCard(
      tone: PaperTone.soft,
      radius: AppRadius.hero,
      padding: const EdgeInsets.all(AppSpacing.xl),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            label,
            style: theme.textTheme.labelMedium?.copyWith(
              color: scheme.primary,
              fontFeatures: AppTypography.tabular,
            ),
          ),
          const SizedBox(height: AppSpacing.sm),
          Text(title, style: theme.textTheme.titleLarge),
          const SizedBox(height: AppSpacing.xs),
          Text(body, style: theme.textTheme.bodyLarge),
          const SizedBox(height: AppSpacing.md),
          SizedBox(
            height: 72,
            child: Center(
              child: animateDot
                  ? const _FollowDot()
                  : Icon(icon, size: 48, color: scheme.primary),
            ),
          ),
        ],
      ),
    );
  }
}

/// Chấm tròn chạy theo hình số 8 để mắt dõi theo (chỉ transform).
class _FollowDot extends StatefulWidget {
  const new();

  @override
  State<_FollowDot> createState() => _FollowDotState();
}

class _FollowDotState extends State<_FollowDot>
    with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(seconds: 6),
  )..repeat();

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final color = Theme.of(context).colorScheme.primary;
    return LayoutBuilder(
      builder: (context, c) {
        final w = math.min(c.maxWidth, 280) / 2 - 16;
        final h = math.min(c.maxHeight, 160) / 2 - 16;
        return AnimatedBuilder(
          animation: _c,
          builder: (context, child) {
            final t = _c.value * 2 * math.pi;
            return Transform.translate(
              offset: Offset(w * math.sin(t), h * math.sin(2 * t) / 1.5),
              child: child,
            );
          },
          child: Container(
            width: 24,
            height: 24,
            decoration: BoxDecoration(color: color, shape: BoxShape.circle),
          ),
        );
      },
    );
  }
}

/// Hướng dẫn cấp quyền khi chuông hết giờ có thể không reo lúc app ở nền
/// (Đợt 10). Mỗi thiếu sót một dòng + nút "Cho phép"; ẩn được.
class BreakAlertIssuesCard extends StatefulWidget {
  const new({required this.timer, super.key});

  final BreakTimerController timer;

  @override
  State<BreakAlertIssuesCard> createState() => _BreakAlertIssuesCardState();
}

class _BreakAlertIssuesCardState extends State<BreakAlertIssuesCard> {
  bool _hidden = false;

  @override
  Widget build(BuildContext context) {
    final issues = widget.timer.alertIssues;
    if (_hidden || issues.isEmpty || !widget.timer.running) {
      return const SizedBox.shrink();
    }
    final l10n = context.l10n;
    final theme = Theme.of(context);
    String text(BreakAlertIssue i) => switch (i) {
      BreakAlertIssue.notifications => l10n.breakAlertIssueNotifications,
      BreakAlertIssue.exactAlarm => l10n.breakAlertIssueExact,
      BreakAlertIssue.fullScreen => l10n.breakAlertIssueFullScreen,
    };
    return Align(
      alignment: Alignment.topCenter,
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.md),
        child: Material(
          elevation: 3,
          color: theme.colorScheme.surface,
          borderRadius: BorderRadius.circular(AppRadius.card),
          child: Container(
            decoration: BoxDecoration(
              border: Border.all(color: context.appColors.warning),
              borderRadius: BorderRadius.circular(AppRadius.card),
            ),
            padding: const EdgeInsets.fromLTRB(
              AppSpacing.md,
              AppSpacing.sm,
              AppSpacing.xs,
              AppSpacing.sm,
            ),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  children: [
                    Icon(AppIcons.bell, color: context.appColors.warning),
                    const SizedBox(width: AppSpacing.sm),
                    Expanded(
                      child: Text(
                        l10n.breakAlertIssuesTitle,
                        style: theme.textTheme.titleSmall,
                      ),
                    ),
                    IconButton(
                      tooltip: l10n.breakAlertIssuesHide,
                      icon: const Icon(AppIcons.close),
                      onPressed: () => setState(() => _hidden = true),
                    ),
                  ],
                ),
                for (final issue in issues)
                  Row(
                    children: [
                      Expanded(
                        child: Text(
                          text(issue),
                          style: theme.textTheme.bodySmall,
                        ),
                      ),
                      TextButton(
                        onPressed: () =>
                            unawaited(widget.timer.fixAlertIssue(issue)),
                        child: Text(l10n.breakAlertIssueFix),
                      ),
                    ],
                  ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

/// Lớp phủ nhấp nháy viền + nền khi vừa đổi pha (thấy được khi máy tắt
/// tiếng). Không chặn chạm. Giảm chuyển động ⇒ viền đứng yên, không nháy.
class BreakFlashOverlay extends StatefulWidget {
  const new({required this.active, super.key});

  final bool active;

  @override
  State<BreakFlashOverlay> createState() => _BreakFlashOverlayState();
}

class _BreakFlashOverlayState extends State<BreakFlashOverlay>
    with SingleTickerProviderStateMixin {
  late final AnimationController _pulse = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 450),
  );

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    _sync();
  }

  @override
  void didUpdateWidget(BreakFlashOverlay oldWidget) {
    super.didUpdateWidget(oldWidget);
    _sync();
  }

  void _sync() {
    final still = MediaQuery.disableAnimationsOf(context);
    if (widget.active && !still) {
      if (!_pulse.isAnimating) _pulse.repeat(reverse: true);
    } else {
      _pulse
        ..stop()
        ..value = widget.active ? 1 : 0;
    }
  }

  @override
  void dispose() {
    _pulse.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    if (!widget.active) return const SizedBox.shrink();
    final color = context.appColors.warning;
    return IgnorePointer(
      child: AnimatedBuilder(
        animation: _pulse,
        builder: (context, _) => DecoratedBox(
          key: const ValueKey('break-flash'),
          decoration: BoxDecoration(
            color: color.withValues(alpha: 0.18 * _pulse.value),
            border: Border.all(color: color, width: 6 + 4 * _pulse.value),
          ),
        ),
      ),
    );
  }
}
