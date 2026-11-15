import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_rules.dart';
import 'package:tutorplatform/features/assignments/presentation/assignments_controllers.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/assignment_section.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/sheet_frame.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Form chấm điểm cuối của gia sư: điểm bước 0,5 + nhận xét; có nút dùng
/// điểm AI gợi ý (chỉ điền ô, gia sư vẫn phải chốt).
class GradeCard extends ConsumerStatefulWidget {
  const new({required this.assignment, super.key});

  final Assignment assignment;

  @override
  ConsumerState<GradeCard> createState() => _GradeCardState();
}

class _GradeCardState extends ConsumerState<GradeCard> {
  final _score = TextEditingController();
  final _feedback = TextEditingController();
  bool _busy = false;
  Object? _error;
  String? _scoreError;
  String? _feedbackError;

  @override
  void dispose() {
    _score.dispose();
    _feedback.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final l10n = context.l10n;
    final max = widget.assignment.max;
    final raw = _score.text.trim();
    final score = parseScoreInput(raw);
    final feedback = _feedback.text.trim();
    setState(() {
      _scoreError = raw.isEmpty
          ? l10n.assignmentsGradeScoreRequired
          : isValidScore(score, max)
          ? null
          : l10n.assignmentsGradeScoreInvalid(formatScore(max));
      _feedbackError = feedback.length > assignmentFeedbackMax
          ? l10n.assignmentsGradeFeedbackTooLong('$assignmentFeedbackMax')
          : null;
      _error = null;
    });
    if (_scoreError != null || _feedbackError != null) return;
    setState(() => _busy = true);
    try {
      await ref
          .read(assignmentActionsProvider)
          .grade(
            widget.assignment.id,
            score: score,
            feedback: feedback.isEmpty ? null : feedback,
          );
      if (!mounted) return;
      setState(() => _busy = false);
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(l10n.assignmentsGradeSuccess)));
    } on Object catch (e) {
      if (mounted) {
        setState(() {
          _busy = false;
          _error = e;
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final a = widget.assignment;
    final ai = a.aiScore;
    return AssignmentSection(
      title: l10n.assignmentsGradeTitle,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(
            l10n.assignmentsGradeDescription(formatScore(a.max)),
            style: theme.textTheme.bodyMedium?.copyWith(
              color: context.appColors.muted,
            ),
          ),
          const SizedBox(height: AppSpacing.md),
          if (_error != null) SheetError(errorMessage(_error!)),
          TextField(
            controller: _score,
            enabled: !_busy,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            decoration: InputDecoration(
              labelText: l10n.assignmentsGradeScore,
              hintText: l10n.assignmentsGradeScoreHint,
              errorText: _scoreError,
            ),
          ),
          if (ai != null)
            Align(
              alignment: Alignment.centerLeft,
              child: TextButton(
                onPressed: _busy
                    ? null
                    : () => setState(() => _score.text = formatScore(ai)),
                child: Text(l10n.assignmentsGradeUseAi(formatScore(ai))),
              ),
            ),
          const SizedBox(height: AppSpacing.md),
          TextField(
            controller: _feedback,
            enabled: !_busy,
            minLines: 3,
            maxLines: 6,
            keyboardType: TextInputType.multiline,
            textCapitalization: TextCapitalization.sentences,
            decoration: InputDecoration(
              labelText: l10n.assignmentsGradeFeedback,
              hintText: l10n.assignmentsGradeFeedbackHint,
              alignLabelWithHint: true,
              errorText: _feedbackError,
            ),
          ),
          const SizedBox(height: AppSpacing.lg),
          FilledButton(
            onPressed: _busy ? null : _submit,
            child: Text(
              _busy
                  ? l10n.assignmentsGradeSubmitting
                  : l10n.assignmentsGradeSubmit,
            ),
          ),
        ],
      ),
    );
  }
}
