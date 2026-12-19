import 'dart:async';
import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/stage_switcher.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/ai/data/homework_api.dart';
import 'package:tutorplatform/features/ai/domain/homework.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/local_badge.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/tro-giang/chup-bai`: chụp đề bài → AI đọc đề (model thị giác cục bộ) →
/// người dùng xem/sửa → gợi ý mở dần từng bước ("Gợi ý tiếp") → đáp án sau
/// cùng. Không lưu ảnh hay đề.
class HomeworkScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<HomeworkScreen> createState() => _HomeworkScreenState();
}

class _HomeworkScreenState extends ConsumerState<HomeworkScreen> {
  late final HomeworkController _controller = HomeworkController(
    repository: ref.read(homeworkRepositoryProvider),
    haptic: ref.read(homeworkHapticProvider),
    progressId: ref.read(homeworkProgressIdProvider),
  );
  final _problem = TextEditingController();

  @override
  void initState() {
    super.initState();
    _controller.addListener(_syncText);
  }

  /// Đổ đề AI đọc được vào ô sửa (chỉ khi khác, để không nhảy con trỏ).
  void _syncText() {
    final text = _controller.state.problem;
    if (_problem.text != text) _problem.text = text;
  }

  @override
  void dispose() {
    _controller
      ..removeListener(_syncText)
      ..dispose();
    _problem.dispose();
    super.dispose();
  }

  Future<void> _pick(HomeworkImageSource source) async {
    final bytes = await ref.read(homeworkImagePickerProvider).pick(source);
    if (bytes == null || !mounted) return;
    unawaited(_controller.readPhoto(bytes));
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Scaffold(
      appBar: AppBar(title: Text(l10n.hwTitle)),
      body: SafeArea(
        child: ListenableBuilder(
          listenable: _controller,
          builder: (context, _) {
            final s = _controller.state;
            return StageSwitcher(
              stageKey: s.stage,
              child: switch (s.stage) {
                HomeworkStage.start => _Start(
                  onCamera: () => _pick(HomeworkImageSource.camera),
                  onGallery: () => _pick(HomeworkImageSource.gallery),
                  onType: _controller.typeProblem,
                ),
                HomeworkStage.reading => _Reading(image: s.image),
                HomeworkStage.review => _Review(
                  state: s,
                  controller: _problem,
                  onChanged: _controller.editProblem,
                  onSolve: () => unawaited(_controller.solve()),
                  onRetake: _controller.reset,
                ),
                HomeworkStage.solving => _Solving(
                  problem: s.problem,
                  progress: s.progress,
                ),
                HomeworkStage.hints => _Hints(
                  state: s,
                  onNext: _controller.revealNext,
                  onAnswer: _controller.showAnswer,
                  onEdit: _controller.backToProblem,
                  onAnother: _controller.reset,
                ),
              },
            );
          },
        ),
      ),
    );
  }
}

const _motion = Duration(milliseconds: 220);

class _Start extends StatelessWidget {
  const new({
    required this.onCamera,
    required this.onGallery,
    required this.onType,
  });

  final VoidCallback onCamera;
  final VoidCallback onGallery;
  final VoidCallback onType;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        const Align(alignment: Alignment.centerLeft, child: LocalBadge()),
        const SizedBox(height: AppSpacing.lg),
        Text(l10n.hwHeadline, style: theme.textTheme.headlineSmall),
        const SizedBox(height: AppSpacing.sm),
        Text(
          l10n.hwIntro,
          style: theme.textTheme.bodyMedium?.copyWith(color: muted),
        ),
        const SizedBox(height: AppSpacing.xl),
        for (final (i, line) in [l10n.hwHow1, l10n.hwHow2, l10n.hwHow3].indexed)
          Padding(
            padding: const EdgeInsets.only(bottom: AppSpacing.md),
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                _StepDot(number: i + 1, active: true),
                const SizedBox(width: AppSpacing.md),
                Expanded(
                  child: Padding(
                    padding: const EdgeInsets.only(top: 3),
                    child: Text(line, style: theme.textTheme.bodyMedium),
                  ),
                ),
              ],
            ),
          ),
        const SizedBox(height: AppSpacing.lg),
        FilledButton.icon(
          onPressed: onCamera,
          icon: const Icon(AppIcons.camera),
          label: Text(l10n.hwCamera),
        ),
        const SizedBox(height: AppSpacing.md),
        OutlinedButton.icon(
          onPressed: onGallery,
          icon: const Icon(AppIcons.image),
          label: Text(l10n.hwGallery),
        ),
        const SizedBox(height: AppSpacing.sm),
        TextButton(onPressed: onType, child: Text(l10n.hwTypeInstead)),
      ],
    );
  }
}

class _Photo extends StatelessWidget {
  const new({required this.image, this.height = 200});

  final Uint8List image;
  final double height;

  @override
  Widget build(BuildContext context) => ClipRRect(
    borderRadius: BorderRadius.circular(AppRadius.card),
    child: Container(
      height: height,
      width: double.infinity,
      color: Theme.of(context).colorScheme.surfaceContainerHighest,
      child: Image.memory(
        image,
        fit: BoxFit.contain,
        semanticLabel: context.l10n.hwPhotoLabel,
        errorBuilder: (_, _, _) => const SizedBox.shrink(),
      ),
    ),
  );
}

class _Reading extends StatelessWidget {
  const new({required this.image});

  final Uint8List? image;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        if (image case final img?) _Photo(image: img),
        const SizedBox(height: AppSpacing.lg),
        Text(context.l10n.hwReading, style: theme.textTheme.titleMedium),
        const SizedBox(height: AppSpacing.xs),
        Text(
          context.l10n.hwReadingHint,
          style: theme.textTheme.bodySmall?.copyWith(
            color: context.appColors.muted,
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        const Skeleton(height: 18),
        const SizedBox(height: AppSpacing.sm),
        const Skeleton(height: 18, width: 220),
        const SizedBox(height: AppSpacing.sm),
        const Skeleton(height: 18, width: 260),
      ],
    );
  }
}

class _Notice extends StatelessWidget {
  const new({required this.text, this.warning = false});

  final String text;
  final bool warning;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final theme = Theme.of(context);
    final tone = warning ? colors.warning : theme.colorScheme.error;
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

class _Review extends StatelessWidget {
  const new({
    required this.state,
    required this.controller,
    required this.onChanged,
    required this.onSolve,
    required this.onRetake,
  });

  final HomeworkState state;
  final TextEditingController controller;
  final ValueChanged<String> onChanged;
  final VoidCallback onSolve;
  final VoidCallback onRetake;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final error = state.error;
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        if (state.image case final img?) ...[
          _Photo(image: img, height: 140),
          const SizedBox(height: AppSpacing.lg),
        ],
        if (error != null) ...[
          _Notice(
            text: state.visionUnavailable
                ? l10n.hwVisionUnavailable
                : errorMessage(error),
            warning: state.visionUnavailable,
          ),
          const SizedBox(height: AppSpacing.lg),
        ],
        Text(l10n.hwProblemLabel, style: theme.textTheme.titleMedium),
        const SizedBox(height: AppSpacing.xs),
        Text(
          state.image != null && error == null
              ? l10n.hwProblemCheck(_seconds(state.readMs))
              : l10n.hwProblemTypeHint,
          style: theme.textTheme.bodySmall?.copyWith(color: muted),
        ),
        const SizedBox(height: AppSpacing.md),
        TextField(
          controller: controller,
          onChanged: onChanged,
          minLines: 4,
          maxLines: 10,
          maxLength: HomeworkRules.problemMax,
          decoration: InputDecoration(hintText: l10n.hwProblemPlaceholder),
        ),
        if (state.problem.contains(r'$')) ...[
          const SizedBox(height: AppSpacing.sm),
          Text(l10n.hwPreview, style: theme.textTheme.labelMedium),
          const SizedBox(height: AppSpacing.xs),
          _Paper(child: MarkdownText(text: state.problem)),
        ],
        const SizedBox(height: AppSpacing.xl),
        FilledButton.icon(
          onPressed: state.problemValid ? onSolve : null,
          icon: const Icon(AppIcons.lightbulb),
          label: Text(l10n.hwSolve),
        ),
        const SizedBox(height: AppSpacing.sm),
        TextButton(
          onPressed: onRetake,
          // Tự gõ đề (không có ảnh) thì "Chụp lại" vô nghĩa: mời chụp ảnh thay.
          child: Text(
            state.image == null ? l10n.hwPhotoInstead : l10n.hwRetake,
          ),
        ),
      ],
    );
  }
}

String _seconds(int? ms) => ((ms ?? 0) / 1000).toStringAsFixed(0);

/// Khối "giấy" viền mảnh cho đề bài và đáp án.
class _Paper extends StatelessWidget {
  const new({required this.child, this.accent = false});

  final Widget child;
  final bool accent;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = context.appColors;
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.all(AppSpacing.md),
      decoration: BoxDecoration(
        color: accent ? colors.primarySoft : scheme.surface,
        borderRadius: BorderRadius.circular(AppRadius.card),
        border: Border.all(color: accent ? scheme.primary : scheme.outline),
      ),
      child: child,
    );
  }
}

class _Solving extends ConsumerStatefulWidget {
  const new({required this.problem, this.progress});

  final String problem;
  final HomeworkProgress? progress;

  @override
  ConsumerState<_Solving> createState() => _SolvingState();
}

/// Đợt 10: tiến trình THẬT từ máy chủ (chờ lượt → lập phương trình → đối
/// chiếu đề → viết gợi ý) thay cho khung chờ chung, cùng ước lượng theo đúng
/// chế độ (nhanh 3B / đầy đủ 7B). Máy chủ cũ không báo tiến trình ⇒ ước lượng
/// chung. Quá lâu so với ước lượng ⇒ nói rõ máy đang bận, không im lặng.
/// Đo bằng `nowProvider` (cùng đồng hồ với [TickingNow]) để test điều khiển
/// được.
class _SolvingState extends ConsumerState<_Solving> {
  late final DateTime _startedAt;

  /// Ước lượng trên GPU 4 GB (eval Đợt 7 + đo Đợt 10): 3B trung vị ~14 s,
  /// 7B ~81 s. Quá mức trên ⇒ báo "lâu hơn thường lệ".
  static const _fastMaxSeconds = 30;
  static const _fullMaxSeconds = 120;

  @override
  void initState() {
    super.initState();
    _startedAt = ref.read(nowProvider)().toUtc();
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final l10n = context.l10n;
    final progress = widget.progress;
    final muted = theme.textTheme.bodySmall?.copyWith(
      color: context.appColors.muted,
    );
    final estimate = switch (progress?.fastMode) {
      true => l10n.hwSolvingHintFast,
      false => l10n.hwSolvingHintFull,
      null => l10n.hwSolvingHint,
    };
    final maxSeconds = progress?.fastMode == true
        ? _fastMaxSeconds
        : _fullMaxSeconds;
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        _Paper(child: MarkdownText(text: widget.problem)),
        const SizedBox(height: AppSpacing.xl),
        Text(l10n.hwSolving, style: theme.textTheme.titleMedium),
        const SizedBox(height: AppSpacing.xs),
        Text(estimate, style: muted),
        const SizedBox(height: AppSpacing.xs),
        TickingNow(
          interval: const Duration(seconds: 1),
          builder: (context, now) {
            final seconds = now.isBefore(_startedAt)
                ? 0
                : now.difference(_startedAt).inSeconds;
            return Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  l10n.hwSolvingElapsed(seconds),
                  style: muted?.copyWith(
                    fontFeatures: const [FontFeature.tabularFigures()],
                  ),
                ),
                if (seconds > maxSeconds) ...[
                  const SizedBox(height: AppSpacing.xs),
                  Text(
                    l10n.hwSolvingSlow,
                    style: theme.textTheme.bodySmall?.copyWith(
                      color: context.appColors.warning,
                    ),
                  ),
                ],
              ],
            );
          },
        ),
        const SizedBox(height: AppSpacing.lg),
        if (progress?.phase == HintsPhase.queued)
          Padding(
            padding: const EdgeInsets.only(bottom: AppSpacing.md),
            child: Text(l10n.hwPhaseQueued, style: theme.textTheme.bodyMedium),
          ),
        for (final (phase, label) in [
          (HintsPhase.planning, l10n.hwPhasePlanning),
          (HintsPhase.verifying, l10n.hwPhaseVerifying),
          (HintsPhase.writing, l10n.hwPhaseWriting),
        ])
          _PhaseRow(
            label: label,
            state: _phaseState(phase, progress?.phase),
            seconds: progress?.phase == phase
                ? progress!.stageElapsedMs ~/ 1000
                : null,
          ),
      ],
    );
  }

  /// Bước trước bước hiện tại là xong (bài không lập phương trình được thì
  /// máy chủ bỏ qua đối chiếu — vẫn coi là đã qua).
  static _PhaseState _phaseState(HintsPhase row, HintsPhase? current) {
    if (current == null || current == HintsPhase.queued) {
      return _PhaseState.pending;
    }
    if (current == HintsPhase.done) return _PhaseState.done;
    if (row == current) return _PhaseState.active;
    return row.index < current.index ? _PhaseState.done : _PhaseState.pending;
  }
}

enum _PhaseState { pending, active, done }

class _PhaseRow extends StatelessWidget {
  const new({required this.label, required this.state, this.seconds});

  final String label;
  final _PhaseState state;
  final int? seconds;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    final active = state == _PhaseState.active;
    final icon = switch (state) {
      _PhaseState.done => Icon(
        AppIcons.checkCircle,
        size: 22,
        color: colors.success,
      ),
      // Giảm chuyển động ⇒ icon tĩnh; vòng nền giúp vòng quay luôn thấy rõ.
      _PhaseState.active when MediaQuery.disableAnimationsOf(context) => Icon(
        AppIcons.hourglass,
        size: 22,
        color: theme.colorScheme.primary,
      ),
      _PhaseState.active => SizedBox.square(
        dimension: 22,
        child: Padding(
          padding: const EdgeInsets.all(2),
          child: CircularProgressIndicator(
            strokeWidth: 2.5,
            backgroundColor: theme.colorScheme.primary.withValues(alpha: 0.18),
          ),
        ),
      ),
      _PhaseState.pending => Icon(
        AppIcons.circle,
        size: 22,
        color: colors.muted,
      ),
    };
    return Semantics(
      label: label,
      value: switch (state) {
        _PhaseState.done => context.l10n.hwPhaseDone,
        _PhaseState.active => context.l10n.hwPhaseActive,
        _PhaseState.pending => context.l10n.hwPhasePending,
      },
      excludeSemantics: true,
      child: Padding(
        padding: const EdgeInsets.only(bottom: AppSpacing.md),
        child: Row(
          children: [
            icon,
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: Text(
                label,
                style: theme.textTheme.bodyLarge?.copyWith(
                  fontWeight: active ? FontWeight.w600 : null,
                  color: state == _PhaseState.pending ? colors.muted : null,
                ),
              ),
            ),
            if (active && seconds != null)
              Text(
                context.l10n.hwPhaseSeconds(seconds!),
                style: theme.textTheme.bodySmall?.copyWith(
                  color: colors.muted,
                  fontFeatures: const [FontFeature.tabularFigures()],
                ),
              ),
          ],
        ),
      ),
    );
  }
}

class _StepDot extends StatelessWidget {
  const new({required this.number, required this.active});

  final int number;
  final bool active;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    return Container(
      width: 28,
      height: 28,
      alignment: Alignment.center,
      decoration: BoxDecoration(
        shape: BoxShape.circle,
        color: active ? scheme.primary : null,
        border: active ? null : Border.all(color: scheme.outline),
      ),
      child: Text(
        '$number',
        style: Theme.of(context).textTheme.labelLarge?.copyWith(
          color: active ? scheme.onPrimary : context.appColors.muted,
          fontFeatures: const [FontFeature.tabularFigures()],
        ),
      ),
    );
  }
}

class _Hints extends StatelessWidget {
  const new({
    required this.state,
    required this.onNext,
    required this.onAnswer,
    required this.onEdit,
    required this.onAnother,
  });

  final HomeworkState state;
  final VoidCallback onNext;
  final VoidCallback onAnswer;
  final VoidCallback onEdit;
  final VoidCallback onAnother;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final hints = state.hints!;
    final reduce = MediaQuery.disableAnimationsOf(context);
    return Column(
      children: [
        Expanded(
          child: ListView(
            padding: const EdgeInsets.all(AppSpacing.lg),
            children: [
              _Paper(child: MarkdownText(text: hints.problem)),
              if (hints.requirements.length > 1) ...[
                const SizedBox(height: AppSpacing.md),
                Text(l10n.hwRequirements, style: theme.textTheme.labelMedium),
                const SizedBox(height: AppSpacing.xs),
                // Một khối để danh sách đánh số liên tục (1., 2., ...).
                MarkdownText(
                  text: [
                    for (final (i, r) in hints.requirements.indexed)
                      '${i + 1}. $r',
                  ].join('\n'),
                ),
              ],
              const SizedBox(height: AppSpacing.lg),
              for (final (i, step) in hints.steps.indexed)
                _Reveal(
                  animate: !reduce,
                  child: _StepTile(
                    number: i + 1,
                    step: step,
                    open: i < state.revealed,
                    last: i == hints.steps.length - 1,
                  ),
                ),
              if (state.answerShown) ...[
                const SizedBox(height: AppSpacing.sm),
                _Paper(
                  accent: true,
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Icon(
                            AppIcons.checkCircle,
                            color: theme.colorScheme.primary,
                            size: 20,
                          ),
                          const SizedBox(width: AppSpacing.sm),
                          Text(
                            l10n.hwAnswer,
                            style: theme.textTheme.titleSmall,
                          ),
                        ],
                      ),
                      const SizedBox(height: AppSpacing.sm),
                      MarkdownText(text: hints.answer),
                      const SizedBox(height: AppSpacing.sm),
                      _AnswerCheck(checked: hints.answerChecked),
                    ],
                  ),
                ),
              ],
              const SizedBox(height: AppSpacing.lg),
              Text(
                l10n.hwTook(_seconds(hints.durationMs)),
                style: theme.textTheme.bodySmall?.copyWith(color: muted),
              ),
              // Kéo hàng nút sang trái bằng lề trong của nút: chữ "Sửa đề"
              // thẳng lề với nội dung phía trên (ảnh Đợt 5 lệch vào ~12px).
              Transform.translate(
                offset: const Offset(-AppSpacing.sm, 0),
                child: Row(
                  children: [
                    TextButton(
                      style: _flushButton,
                      onPressed: onEdit,
                      child: Text(l10n.hwEdit),
                    ),
                    TextButton(
                      style: _flushButton,
                      onPressed: onAnother,
                      child: Text(l10n.hwAnother),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
        _HintsBar(state: state, onNext: onNext, onAnswer: onAnswer),
      ],
    );
  }
}

class _StepTile extends StatelessWidget {
  const new({
    required this.number,
    required this.step,
    required this.open,
    required this.last,
  });

  final int number;
  final HomeworkStep step;
  final bool open;
  final bool last;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    // Stack thay cho IntrinsicHeight: chiều cao ước lượng của công thức toán
    // có thể lệch 1px so với chiều cao thật (gây tràn). Đường nối dọc định vị
    // theo chiều cao thật của nội dung.
    return Stack(
      children: [
        if (!last)
          Positioned(
            left: 13.5,
            top: 28 + AppSpacing.xs,
            bottom: AppSpacing.xs,
            child: Container(width: 1, color: theme.colorScheme.outline),
          ),
        Positioned(
          left: 0,
          top: 0,
          child: _StepDot(number: number, active: open),
        ),
        Padding(
          padding: const EdgeInsets.only(left: 28 + AppSpacing.md),
          child: ConstrainedBox(
            constraints: const BoxConstraints(minHeight: 28 + AppSpacing.lg),
            child: Padding(
              padding: const EdgeInsets.only(bottom: AppSpacing.lg, top: 3),
              child: open
                  ? Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        MathText(step.title, style: theme.textTheme.titleSmall),
                        const SizedBox(height: AppSpacing.xs),
                        MarkdownText(text: step.hint),
                      ],
                    )
                  : Text(
                      context.l10n.hwLocked(number),
                      style: theme.textTheme.bodyMedium?.copyWith(color: muted),
                    ),
            ),
          ),
        ),
      ],
    );
  }
}

class _HintsBar extends StatelessWidget {
  const new({
    required this.state,
    required this.onNext,
    required this.onAnswer,
  });

  final HomeworkState state;
  final VoidCallback onNext;
  final VoidCallback onAnswer;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final total = state.hints!.steps.length;
    if (state.answerShown) return const SizedBox.shrink();
    return Container(
      width: double.infinity,
      decoration: BoxDecoration(
        color: Theme.of(context).colorScheme.surface,
        border: Border(
          top: BorderSide(color: Theme.of(context).colorScheme.outline),
        ),
      ),
      child: Padding(
        padding: const EdgeInsets.fromLTRB(
          AppSpacing.lg,
          AppSpacing.md,
          AppSpacing.lg,
          AppSpacing.md,
        ),
        child: state.allRevealed
            ? Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text(
                    l10n.hwTryFirst,
                    style: Theme.of(context).textTheme.bodySmall
                        ?.copyWith(color: context.appColors.muted),
                  ),
                  const SizedBox(height: AppSpacing.sm),
                  OutlinedButton.icon(
                    onPressed: onAnswer,
                    icon: const Icon(AppIcons.eye),
                    label: Text(l10n.hwShowAnswer),
                  ),
                ],
              )
            : FilledButton.icon(
                onPressed: onNext,
                icon: const Icon(AppIcons.lightbulb),
                label: Text(l10n.hwNextHint(state.revealed + 1, total)),
              ),
      ),
    );
  }
}

/// Mở bước gợi ý mượt (220 ms); tắt hẳn khi người dùng giảm chuyển động
/// (AnimatedSize thời lượng 0 làm hỏng layout).
class _Reveal extends StatelessWidget {
  const new({required this.animate, required this.child});

  final bool animate;
  final Widget child;

  @override
  Widget build(BuildContext context) => animate
      ? AnimatedSize(
          duration: _motion,
          curve: const Cubic(0.2, 0.8, 0.2, 1),
          alignment: Alignment.topCenter,
          child: child,
        )
      : child;
}

final ButtonStyle _flushButton = TextButton.styleFrom(
  padding: const EdgeInsets.symmetric(horizontal: AppSpacing.sm),
);

/// Dòng nhỏ dưới đáp án (Đợt 6): máy đã thế số kiểm tra, hay chỉ là đáp án AI
/// soạn (đề không ra số / không lập được mô hình) để học sinh tự kiểm.
class _AnswerCheck extends StatelessWidget {
  const new({required this.checked});

  final bool checked;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final color = checked ? theme.colorScheme.primary : context.appColors.muted;
    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Icon(checked ? AppIcons.checks : AppIcons.info, size: 16, color: color),
        const SizedBox(width: AppSpacing.xs),
        Expanded(
          child: Text(
            checked ? l10n.hwAnswerChecked : l10n.hwAnswerUnchecked,
            style: theme.textTheme.bodySmall?.copyWith(color: color),
          ),
        ),
      ],
    );
  }
}
