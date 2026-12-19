import 'dart:async';

import 'package:flutter/material.dart';
import 'package:tutorplatform/core/haptics.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_room_controller.dart';
import 'package:tutorplatform/features/classroom/domain/poll.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Bình chọn nhanh trong lớp (Đợt 17): gia sư soạn câu 2–4 lựa chọn rồi mở;
/// học viên (và khách trên web) chọn, kết quả cập nhật trực tiếp.
Future<void> showPollSheet(
  BuildContext context, {
  required ClassroomRoomController room,
  required bool isTutor,
}) => showModalBottomSheet<void>(
  context: context,
  isScrollControlled: true,
  showDragHandle: true,
  builder: (ctx) => PollSheet(room: room, isTutor: isTutor),
);

class PollSheet extends StatefulWidget {
  const new({required this.room, required this.isTutor, super.key});

  final ClassroomRoomController room;
  final bool isTutor;

  @override
  State<PollSheet> createState() => _PollSheetState();
}

class _PollSheetState extends State<PollSheet> {
  /// Gia sư đang soạn bình chọn mới (thay vì xem kết quả).
  bool _composing = false;

  @override
  void initState() {
    super.initState();
    unawaited(widget.room.refreshPoll());
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final bottom = MediaQuery.viewInsetsOf(context).bottom;
    return Padding(
      padding: EdgeInsets.only(bottom: bottom),
      child: ConstrainedBox(
        constraints: BoxConstraints(
          maxHeight: MediaQuery.sizeOf(context).height * 0.85,
        ),
        child: ListenableBuilder(
          listenable: widget.room,
          builder: (context, _) {
            final poll = widget.room.poll;
            final compose = widget.isTutor && (_composing || poll == null);
            return SingleChildScrollView(
              padding: const EdgeInsets.fromLTRB(
                AppSpacing.lg,
                0,
                AppSpacing.lg,
                AppSpacing.lg,
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text(l10n.pollTitle, style: theme.textTheme.titleLarge),
                  const SizedBox(height: AppSpacing.xs),
                  Text(
                    widget.isTutor ? l10n.pollLeadTutor : l10n.pollLeadStudent,
                    style: theme.textTheme.bodyMedium?.copyWith(
                      color: colors.muted,
                    ),
                  ),
                  const SizedBox(height: AppSpacing.md),
                  if (compose)
                    _PollComposer(
                      room: widget.room,
                      onStarted: () => setState(() => _composing = false),
                    )
                  else if (poll == null)
                    const _Empty()
                  else
                    _PollView(
                      poll: poll,
                      myVote: widget.room.myVote,
                      isTutor: widget.isTutor,
                      room: widget.room,
                      onNew: () => setState(() => _composing = true),
                    ),
                ],
              ),
            );
          },
        ),
      ),
    );
  }
}

class _Empty extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => Column(
    children: [
      const Illustration(IllustrationKind.chat, size: 120),
      const SizedBox(height: AppSpacing.sm),
      HandNote(context.l10n.pollEmpty, size: 20),
    ],
  );
}

class _PollComposer extends StatefulWidget {
  const new({required this.room, required this.onStarted});

  final ClassroomRoomController room;
  final VoidCallback onStarted;

  @override
  State<_PollComposer> createState() => _PollComposerState();
}

class _PollComposerState extends State<_PollComposer> {
  final _question = TextEditingController();
  final List<TextEditingController> _options = [
    TextEditingController(),
    TextEditingController(),
  ];
  String? _error;
  bool _busy = false;

  @override
  void dispose() {
    _question.dispose();
    for (final c in _options) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _start() async {
    final l10n = context.l10n;
    final poll = normalizePoll(_question.text, [
      for (final c in _options) c.text,
    ]);
    if (poll == null) {
      setState(() => _error = l10n.pollInvalid);
      return;
    }
    AppHaptics.important();
    setState(() {
      _busy = true;
      _error = null;
    });
    final error = await widget.room.startPoll(poll.question, poll.options);
    if (!mounted) return;
    setState(() {
      _busy = false;
      _error = error;
    });
    if (error == null) widget.onStarted();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        TextField(
          controller: _question,
          maxLength: PollLimits.questionMax,
          minLines: 1,
          maxLines: 3,
          decoration: InputDecoration(
            labelText: l10n.pollQuestion,
            hintText: l10n.pollQuestionHint,
            counterText: '',
          ),
        ),
        for (var i = 0; i < _options.length; i++) ...[
          const SizedBox(height: AppSpacing.sm),
          Row(
            children: [
              Expanded(
                child: TextField(
                  controller: _options[i],
                  maxLength: PollLimits.optionMax,
                  decoration: InputDecoration(
                    labelText: l10n.pollOption(i + 1),
                    counterText: '',
                  ),
                ),
              ),
              if (_options.length > PollLimits.minOptions)
                IconButton(
                  tooltip: l10n.pollRemoveOption(i + 1),
                  onPressed: () => setState(() {
                    _options.removeAt(i).dispose();
                  }),
                  icon: const Icon(AppIcons.close),
                ),
            ],
          ),
        ],
        if (_options.length < PollLimits.maxOptions) ...[
          const SizedBox(height: AppSpacing.xs),
          Align(
            alignment: Alignment.centerLeft,
            child: TextButton.icon(
              onPressed: () =>
                  setState(() => _options.add(TextEditingController())),
              icon: const Icon(AppIcons.plus),
              label: Text(l10n.pollAddOption),
            ),
          ),
        ],
        if (_error != null) ...[
          const SizedBox(height: AppSpacing.xs),
          Text(
            _error!,
            style: TextStyle(color: Theme.of(context).colorScheme.error),
          ),
        ],
        const SizedBox(height: AppSpacing.md),
        FilledButton.icon(
          onPressed: _busy ? null : () => unawaited(_start()),
          icon: const Icon(AppIcons.chartBarHorizontal),
          label: Text(l10n.pollStart),
        ),
      ],
    );
  }
}

class _PollView extends StatelessWidget {
  const new({
    required this.poll,
    required this.myVote,
    required this.isTutor,
    required this.room,
    required this.onNew,
  });

  final ClassPoll poll;
  final int? myVote;
  final bool isTutor;
  final ClassroomRoomController room;
  final VoidCallback onNew;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Expanded(
              child: Text(poll.question, style: theme.textTheme.titleMedium),
            ),
            const SizedBox(width: AppSpacing.sm),
            Text(
              poll.closed ? l10n.pollClosed : l10n.pollVotes(poll.totalVotes),
              style: theme.textTheme.bodySmall?.copyWith(
                color: colors.muted,
                fontFeatures: AppTypography.tabular,
              ),
            ),
          ],
        ),
        const SizedBox(height: AppSpacing.md),
        for (final o in poll.options) ...[
          _OptionRow(
            option: o,
            total: poll.totalVotes,
            mine: myVote == o.index,
            onTap: isTutor || poll.closed
                ? null
                : () {
                    AppHaptics.light();
                    unawaited(room.votePoll(o.index));
                  },
          ),
          const SizedBox(height: AppSpacing.sm),
        ],
        if (isTutor) ...[
          const SizedBox(height: AppSpacing.xs),
          Row(
            children: [
              if (!poll.closed)
                Expanded(
                  child: OutlinedButton(
                    onPressed: () {
                      AppHaptics.important();
                      unawaited(room.closePoll());
                    },
                    child: Text(l10n.pollClose),
                  ),
                ),
              if (!poll.closed) const SizedBox(width: AppSpacing.sm),
              Expanded(
                child: FilledButton(
                  onPressed: onNew,
                  child: Text(l10n.pollStartNew),
                ),
              ),
            ],
          ),
        ],
      ],
    );
  }
}

/// Một lựa chọn: cả hàng bấm được (học viên); thanh kết quả phía dưới chữ, ghi
/// rõ phần trăm nên không phụ thuộc màu.
class _OptionRow extends StatelessWidget {
  const new({
    required this.option,
    required this.total,
    required this.mine,
    required this.onTap,
  });

  final PollOption option;
  final int total;
  final bool mine;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final percent = option.percentOf(total);
    final reduce = MediaQuery.disableAnimationsOf(context);
    return Semantics(
      container: true,
      button: onTap != null,
      selected: mine,
      label:
          '${onTap != null ? '${l10n.pollChoose(option.text)}. ' : ''}'
          '${l10n.pollResult(option.text, percent, option.votes)}',
      excludeSemantics: true,
      child: InkWell(
        borderRadius: BorderRadius.circular(14),
        onTap: onTap,
        child: Ink(
          padding: const EdgeInsets.all(AppSpacing.sm),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(14),
            border: Border.all(
              color: mine ? scheme.primary : scheme.outlineVariant,
              width: mine ? 2 : 1,
            ),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  if (mine) ...[
                    Icon(AppIcons.checkCircle, size: 18, color: scheme.primary),
                    const SizedBox(width: 6),
                  ],
                  Expanded(
                    child: Text(option.text, style: theme.textTheme.bodyLarge),
                  ),
                  Text(
                    '$percent%',
                    style: theme.textTheme.titleSmall?.copyWith(
                      fontFeatures: AppTypography.tabular,
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 6),
              ClipRRect(
                borderRadius: BorderRadius.circular(6),
                child: TweenAnimationBuilder<double>(
                  tween: Tween(end: percent / 100),
                  duration: reduce
                      ? Duration.zero
                      : const Duration(milliseconds: 450),
                  curve: Curves.easeOutCubic,
                  builder: (context, value, _) => LinearProgressIndicator(
                    value: value,
                    minHeight: 10,
                    backgroundColor: scheme.surfaceContainerHighest,
                    color: scheme.primary,
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
