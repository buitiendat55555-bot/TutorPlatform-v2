import 'dart:async';

import 'package:flutter/material.dart';
import 'package:tutorplatform/core/haptics.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_room_controller.dart';
import 'package:tutorplatform/features/classroom/domain/qna.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hỏi đáp ẩn danh trong lớp (Đợt 17): học viên gửi câu hỏi + thả tim, gia sư
/// đánh dấu "đã trả lời" hoặc ẩn. Khách quét QR cũng hỏi được (trang web).
Future<void> showQnaSheet(
  BuildContext context, {
  required ClassroomRoomController room,
  required bool isTutor,
}) => showModalBottomSheet<void>(
  context: context,
  isScrollControlled: true,
  showDragHandle: true,
  builder: (ctx) => QnaSheet(room: room, isTutor: isTutor),
);

class QnaSheet extends StatefulWidget {
  const new({required this.room, required this.isTutor, super.key});

  final ClassroomRoomController room;
  final bool isTutor;

  @override
  State<QnaSheet> createState() => _QnaSheetState();
}

class _QnaSheetState extends State<QnaSheet> {
  final _text = TextEditingController();
  String? _error;
  bool _busy = false;

  @override
  void initState() {
    super.initState();
    unawaited(widget.room.refreshQna());
  }

  @override
  void dispose() {
    _text.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    final l10n = context.l10n;
    final clean = normalizeQnaText(_text.text);
    if (clean == null) {
      setState(() => _error = l10n.qnaInvalid);
      return;
    }
    AppHaptics.important();
    setState(() {
      _error = null;
      _busy = true;
    });
    final error = await widget.room.askQuestion(clean);
    if (!mounted) return;
    setState(() {
      _busy = false;
      _error = error;
    });
    if (error == null) {
      _text.clear();
      ScaffoldMessenger.maybeOf(context)
        ?..hideCurrentSnackBar()
        ..showSnackBar(SnackBar(content: Text(l10n.qnaSent)));
    }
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
            final questions = widget.room.qna;
            return Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Padding(
                  padding: const EdgeInsets.fromLTRB(
                    AppSpacing.lg,
                    0,
                    AppSpacing.lg,
                    AppSpacing.sm,
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Expanded(
                            child: Text(
                              l10n.qnaTitle,
                              style: theme.textTheme.titleLarge,
                            ),
                          ),
                          Text(
                            l10n.qnaCount(questions.length),
                            style: theme.textTheme.bodySmall?.copyWith(
                              color: colors.muted,
                              fontFeatures: AppTypography.tabular,
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: AppSpacing.xs),
                      Text(
                        widget.isTutor ? l10n.qnaLeadTutor : l10n.qnaLead,
                        style: theme.textTheme.bodyMedium?.copyWith(
                          color: colors.muted,
                        ),
                      ),
                      if (!widget.isTutor) ...[
                        const SizedBox(height: AppSpacing.sm),
                        _AskField(
                          controller: _text,
                          error: _error,
                          busy: _busy,
                          onSend: () => unawaited(_send()),
                        ),
                      ],
                    ],
                  ),
                ),
                Flexible(
                  child: questions.isEmpty
                      ? _Empty(isTutor: widget.isTutor)
                      : ListView.separated(
                          shrinkWrap: true,
                          padding: const EdgeInsets.fromLTRB(
                            AppSpacing.lg,
                            0,
                            AppSpacing.lg,
                            AppSpacing.lg,
                          ),
                          itemCount: questions.length,
                          separatorBuilder: (_, _) =>
                              const SizedBox(height: AppSpacing.xs),
                          itemBuilder: (context, i) => _QuestionCard(
                            question: questions[i],
                            liked: widget.room.qnaLiked.contains(
                              questions[i].id,
                            ),
                            isTutor: widget.isTutor,
                            room: widget.room,
                          ),
                        ),
                ),
              ],
            );
          },
        ),
      ),
    );
  }
}

class _AskField extends StatelessWidget {
  const new({
    required this.controller,
    required this.error,
    required this.busy,
    required this.onSend,
  });

  final TextEditingController controller;
  final String? error;
  final bool busy;
  final VoidCallback onSend;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Expanded(
          child: TextField(
            controller: controller,
            maxLength: 200,
            minLines: 1,
            maxLines: 3,
            textInputAction: TextInputAction.send,
            onSubmitted: (_) => onSend(),
            decoration: InputDecoration(
              labelText: l10n.qnaLabel,
              hintText: l10n.qnaHint,
              errorText: error,
              errorMaxLines: 3,
              counterText: '',
            ),
          ),
        ),
        const SizedBox(width: AppSpacing.xs),
        Padding(
          padding: const EdgeInsets.only(top: AppSpacing.xs),
          child: IconButton.filled(
            tooltip: l10n.qnaSend,
            constraints: const BoxConstraints(minWidth: 52, minHeight: 52),
            onPressed: busy ? null : onSend,
            icon: const Icon(AppIcons.paperPlaneRight),
          ),
        ),
      ],
    );
  }
}

class _Empty extends StatelessWidget {
  const new({required this.isTutor});

  final bool isTutor;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return SingleChildScrollView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      child: Column(
        children: [
          const Illustration(IllustrationKind.chat, size: 120),
          const SizedBox(height: AppSpacing.sm),
          HandNote(isTutor ? l10n.qnaEmptyTutor : l10n.qnaEmpty, size: 20),
        ],
      ),
    );
  }
}

class _QuestionCard extends StatelessWidget {
  const new({
    required this.question,
    required this.liked,
    required this.isTutor,
    required this.room,
  });

  final QnaQuestion question;
  final bool liked;
  final bool isTutor;
  final ClassroomRoomController room;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final scheme = theme.colorScheme;
    return AnimatedOpacity(
      opacity: question.answered ? 0.6 : 1,
      duration: MediaQuery.disableAnimationsOf(context)
          ? Duration.zero
          : const Duration(milliseconds: 200),
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: scheme.surface,
          borderRadius: BorderRadius.circular(14),
          border: Border.all(color: scheme.outlineVariant),
        ),
        child: Padding(
          padding: const EdgeInsets.fromLTRB(
            AppSpacing.md,
            AppSpacing.sm,
            AppSpacing.xs,
            AppSpacing.sm,
          ),
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(question.text, style: theme.textTheme.bodyLarge),
                    const SizedBox(height: AppSpacing.xs),
                    Wrap(
                      spacing: AppSpacing.xs,
                      crossAxisAlignment: WrapCrossAlignment.center,
                      children: [
                        if (question.answered)
                          Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              Icon(
                                AppIcons.checkCircle,
                                size: 16,
                                color: colors.success,
                              ),
                              const SizedBox(width: 4),
                              Text(
                                l10n.qnaAnswered,
                                style: theme.textTheme.labelMedium?.copyWith(
                                  color: colors.success,
                                ),
                              ),
                            ],
                          ),
                        if (question.fromGuest)
                          Text(
                            l10n.qnaFromGuest,
                            style: theme.textTheme.labelMedium?.copyWith(
                              color: colors.muted,
                            ),
                          ),
                      ],
                    ),
                  ],
                ),
              ),
              if (isTutor)
                _TutorActions(question: question, room: room)
              else
                _LikeButton(question: question, liked: liked, room: room),
            ],
          ),
        ),
      ),
    );
  }
}

class _LikeButton extends StatelessWidget {
  const new({required this.question, required this.liked, required this.room});

  final QnaQuestion question;
  final bool liked;
  final ClassroomRoomController room;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final scheme = Theme.of(context).colorScheme;
    return Semantics(
      container: true,
      button: true,
      toggled: liked,
      label: liked
          ? l10n.qnaUnlike(question.likes)
          : l10n.qnaLike(question.likes),
      excludeSemantics: true,
      child: InkWell(
        borderRadius: BorderRadius.circular(24),
        onTap: () {
          AppHaptics.light();
          unawaited(room.likeQuestion(question.id, like: !liked));
        },
        child: ConstrainedBox(
          constraints: const BoxConstraints(minWidth: 56, minHeight: 48),
          child: Padding(
            padding: const EdgeInsets.symmetric(horizontal: AppSpacing.xs),
            child: Row(
              mainAxisSize: MainAxisSize.min,
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                Icon(
                  liked ? AppIcons.heartFill : AppIcons.heart,
                  color: liked ? scheme.primary : scheme.onSurfaceVariant,
                ),
                const SizedBox(width: 4),
                Text(
                  '${question.likes}',
                  style: Theme.of(context).textTheme.titleSmall
                      ?.copyWith(fontFeatures: AppTypography.tabular),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _TutorActions extends StatelessWidget {
  const new({required this.question, required this.room});

  final QnaQuestion question;
  final ClassroomRoomController room;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final scheme = Theme.of(context).colorScheme;
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Padding(
          padding: const EdgeInsets.only(top: 12, right: 2),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              Icon(AppIcons.heartFill, size: 16, color: scheme.primary),
              const SizedBox(width: 2),
              Text(
                '${question.likes}',
                semanticsLabel: l10n.qnaLikes(question.likes),
                style: Theme.of(context).textTheme.labelLarge
                    ?.copyWith(fontFeatures: AppTypography.tabular),
              ),
            ],
          ),
        ),
        IconButton(
          tooltip: question.answered ? l10n.qnaMarkOpen : l10n.qnaMarkAnswered,
          isSelected: question.answered,
          constraints: const BoxConstraints(minWidth: 48, minHeight: 48),
          icon: const Icon(AppIcons.check),
          selectedIcon: Icon(AppIcons.checkCircle, color: scheme.primary),
          onPressed: () {
            AppHaptics.light();
            unawaited(
              room.moderateQuestion(
                question.id,
                question.answered ? QnaAction.unanswered : QnaAction.answered,
              ),
            );
          },
        ),
        IconButton(
          tooltip: l10n.qnaHide,
          constraints: const BoxConstraints(minWidth: 48, minHeight: 48),
          icon: const Icon(AppIcons.eyeSlash),
          onPressed: () =>
              unawaited(room.moderateQuestion(question.id, QnaAction.hidden)),
        ),
      ],
    );
  }
}
