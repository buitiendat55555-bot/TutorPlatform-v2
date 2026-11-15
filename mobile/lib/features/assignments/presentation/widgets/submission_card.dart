import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_rules.dart';
import 'package:tutorplatform/features/assignments/presentation/assignments_controllers.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/assignment_section.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/sheet_frame.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Khối "Bài làm". Học viên còn hạn: ô nhập + nộp/nộp lại (giữ bản nháp khi
/// lỗi). Còn lại: chỉ xem bài đã nộp (hoặc ghi chú chưa nộp).
class SubmissionCard extends ConsumerStatefulWidget {
  const new({
    required this.assignment,
    required this.now,
    required this.isStudent,
    super.key,
  });

  final Assignment assignment;
  final DateTime now;
  final bool isStudent;

  @override
  ConsumerState<SubmissionCard> createState() => _SubmissionCardState();
}

class _SubmissionCardState extends ConsumerState<SubmissionCard> {
  late final TextEditingController _text = TextEditingController(
    text: widget.assignment.submissionText ?? '',
  );
  bool _busy = false;
  Object? _error;
  String? _fieldError;

  @override
  void dispose() {
    _text.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final l10n = context.l10n;
    final value = _text.text.trim();
    setState(() {
      _fieldError = value.isEmpty
          ? l10n.assignmentsSubmitRequired
          : value.length > assignmentSubmissionMax
          ? l10n.assignmentsSubmitTooLong('$assignmentSubmissionMax')
          : null;
      _error = null;
    });
    if (_fieldError != null) return;
    setState(() => _busy = true);
    try {
      await ref
          .read(assignmentActionsProvider)
          .submit(widget.assignment.id, text: value);
      if (!mounted) return;
      setState(() => _busy = false);
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(l10n.assignmentsSubmitSuccess)));
    } on Object catch (e) {
      // Bản nháp giữ nguyên trong ô nhập.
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
    final muted = theme.textTheme.bodyMedium?.copyWith(
      color: context.appColors.muted,
    );
    final a = widget.assignment;
    final editable = widget.isStudent && canSubmit(a, widget.now);
    final submittedAt = a.submittedAt;

    if (!editable) {
      final text = a.submissionText;
      return AssignmentSection(
        title: l10n.assignmentsSubmissionTitle,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (text == null || text.isEmpty)
              Text(
                widget.isStudent
                    ? l10n.assignmentsNoSubmissionStudentLate
                    : l10n.assignmentsNoSubmissionTutor,
                style: muted,
              )
            else ...[
              if (submittedAt != null)
                Padding(
                  padding: const EdgeInsets.only(bottom: AppSpacing.sm),
                  child: Text(
                    l10n.assignmentsSubmittedAt(formatDateTime(submittedAt)),
                    style: theme.textTheme.bodySmall?.copyWith(
                      color: context.appColors.muted,
                    ),
                  ),
                ),
              // Nội dung người dùng: chữ thuần.
              SelectableText(text, style: theme.textTheme.bodyLarge),
            ],
          ],
        ),
      );
    }

    final resubmit = a.status == AssignmentStatus.submitted;
    return AssignmentSection(
      title: l10n.assignmentsSubmissionTitle,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          if (_error != null) SheetError(errorMessage(_error!)),
          if (resubmit && submittedAt != null)
            Padding(
              padding: const EdgeInsets.only(bottom: AppSpacing.sm),
              child: Text(
                l10n.assignmentsSubmittedAt(formatDateTime(submittedAt)),
                style: theme.textTheme.bodySmall?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
            ),
          ValueListenableBuilder<TextEditingValue>(
            valueListenable: _text,
            builder: (context, value, _) => TextField(
              controller: _text,
              enabled: !_busy,
              minLines: 5,
              maxLines: 12,
              keyboardType: TextInputType.multiline,
              textCapitalization: TextCapitalization.sentences,
              decoration: InputDecoration(
                labelText: l10n.assignmentsSubmitLabel,
                hintText: l10n.assignmentsSubmitPlaceholder,
                alignLabelWithHint: true,
                errorText: _fieldError,
                helperText: l10n.assignmentsSubmitCounter(
                  '${value.text.characters.length}',
                  '$assignmentSubmissionMax',
                ),
              ),
            ),
          ),
          const SizedBox(height: AppSpacing.sm),
          Text(
            resubmit
                ? l10n.assignmentsResubmitHint
                : l10n.assignmentsSubmitXpHint,
            style: muted,
          ),
          const SizedBox(height: AppSpacing.lg),
          FilledButton(
            onPressed: _busy ? null : _submit,
            child: Text(
              _busy
                  ? l10n.assignmentsSubmitting
                  : resubmit
                  ? l10n.assignmentsResubmitButton
                  : l10n.assignmentsSubmitButton,
            ),
          ),
        ],
      ),
    );
  }
}
