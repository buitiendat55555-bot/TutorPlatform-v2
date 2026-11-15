import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_rules.dart';
import 'package:tutorplatform/features/assignments/presentation/assignments_controllers.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/sheet_frame.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Mở sheet "Giao bài tập"; trả bài vừa tạo, hoặc null nếu đóng.
Future<Assignment?> showCreateAssignmentSheet(
  BuildContext context, {
  required String bookingId,
  required String studentName,
  required String subjectName,
}) => showModalBottomSheet<Assignment>(
  context: context,
  isScrollControlled: true,
  builder: (_) => CreateAssignmentSheet(
    bookingId: bookingId,
    studentName: studentName,
    subjectName: subjectName,
  ),
);

class CreateAssignmentSheet extends ConsumerStatefulWidget {
  const new({
    required this.bookingId,
    required this.studentName,
    required this.subjectName,
    super.key,
  });

  final String bookingId;
  final String studentName;
  final String subjectName;

  @override
  ConsumerState<CreateAssignmentSheet> createState() =>
      _CreateAssignmentSheetState();
}

class _CreateAssignmentSheetState extends ConsumerState<CreateAssignmentSheet> {
  final _title = TextEditingController();
  final _instructions = TextEditingController();

  /// Ngày (giờ treo tường VN, 00:00) và giờ đã chọn.
  DateTime? _date;
  TimeOfDay? _time;

  bool _busy = false;
  Object? _error;
  String? _titleError;
  String? _instructionsError;
  String? _dueError;

  @override
  void dispose() {
    _title.dispose();
    _instructions.dispose();
    super.dispose();
  }

  DateTime get _nowVn => toVn(ref.read(nowProvider)());

  Future<void> _pickDate() async {
    final today = _nowVn;
    final first = DateTime(today.year, today.month, today.day);
    final picked = await showDatePicker(
      context: context,
      initialDate: _date ?? first.add(const Duration(days: 1)),
      firstDate: first,
      lastDate: first.add(const Duration(days: 365)),
      helpText: context.l10n.assignmentsCreateDueDate,
    );
    if (picked != null) {
      setState(() {
        _date = DateTime.utc(picked.year, picked.month, picked.day);
        _dueError = null;
      });
    }
  }

  Future<void> _pickTime() async {
    final picked = await showTimePicker(
      context: context,
      initialTime: _time ?? const TimeOfDay(hour: 20, minute: 0),
      helpText: context.l10n.assignmentsCreateDueTime,
    );
    if (picked != null) {
      setState(() {
        _time = picked;
        _dueError = null;
      });
    }
  }

  /// Giờ VN đã chọn ⇒ mốc UTC.
  DateTime? get _dueUtc {
    final d = _date;
    final t = _time;
    if (d == null || t == null) return null;
    return fromVn(DateTime.utc(d.year, d.month, d.day, t.hour, t.minute));
  }

  Future<void> _submit() async {
    final l10n = context.l10n;
    final title = _title.text.trim();
    final instructions = _instructions.text.trim();
    final due = _dueUtc;
    setState(() {
      _titleError = title.isEmpty
          ? l10n.assignmentsCreateTitleRequired
          : title.length > assignmentTitleMax
          ? l10n.assignmentsCreateTitleTooLong('$assignmentTitleMax')
          : null;
      _instructionsError = instructions.isEmpty
          ? l10n.assignmentsCreateInstructionsRequired
          : instructions.length > assignmentInstructionsMax
          ? l10n.assignmentsCreateInstructionsTooLong(
              '$assignmentInstructionsMax',
            )
          : null;
      _dueError = due == null
          ? l10n.assignmentsCreateDueRequired
          : !due.isAfter(ref.read(nowProvider)().toUtc())
          ? l10n.assignmentsCreateDuePast
          : null;
      _error = null;
    });
    if (_titleError != null ||
        _instructionsError != null ||
        _dueError != null) {
      return;
    }
    setState(() => _busy = true);
    try {
      final created = await ref
          .read(assignmentActionsProvider)
          .create(
            widget.bookingId,
            title: title,
            instructions: instructions,
            dueAt: due!,
          );
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(l10n.assignmentsCreateSuccess)));
      Navigator.of(context).pop(created);
    } on Object catch (e) {
      if (!mounted) return;
      setState(() {
        _busy = false;
        _error = e;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final date = _date;
    final time = _time;
    final dateText = date == null
        ? l10n.assignmentsCreatePickDate
        : DateFormat('dd/MM/yyyy', 'vi').format(date);
    final timeText = time == null
        ? l10n.assignmentsCreatePickTime
        : '${time.hour.toString().padLeft(2, '0')}:'
              '${time.minute.toString().padLeft(2, '0')}';

    return SheetFrame(
      title: l10n.assignmentsCreateTitle,
      description: l10n.assignmentsCreateDescription(
        widget.studentName,
        widget.subjectName,
      ),
      children: [
        if (_error != null) SheetError(errorMessage(_error!)),
        TextField(
          controller: _title,
          enabled: !_busy,
          maxLength: assignmentTitleMax,
          textCapitalization: TextCapitalization.sentences,
          decoration: InputDecoration(
            labelText: l10n.assignmentsCreateFieldTitle,
            hintText: l10n.assignmentsCreateFieldTitleHint,
            errorText: _titleError,
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        TextField(
          controller: _instructions,
          enabled: !_busy,
          minLines: 4,
          maxLines: 8,
          maxLength: assignmentInstructionsMax,
          keyboardType: TextInputType.multiline,
          textCapitalization: TextCapitalization.sentences,
          decoration: InputDecoration(
            labelText: l10n.assignmentsCreateInstructions,
            hintText: l10n.assignmentsCreateInstructionsHint,
            alignLabelWithHint: true,
            errorText: _instructionsError,
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        Text(l10n.assignmentsDueTitle, style: theme.textTheme.labelLarge),
        const SizedBox(height: AppSpacing.xs),
        Row(
          children: [
            Expanded(
              child: OutlinedButton(
                onPressed: _busy ? null : _pickDate,
                style: OutlinedButton.styleFrom(
                  minimumSize: const Size.fromHeight(48),
                ),
                child: Text(dateText),
              ),
            ),
            const SizedBox(width: AppSpacing.sm),
            Expanded(
              child: OutlinedButton(
                onPressed: _busy ? null : _pickTime,
                style: OutlinedButton.styleFrom(
                  minimumSize: const Size.fromHeight(48),
                ),
                child: Text(timeText),
              ),
            ),
          ],
        ),
        Padding(
          padding: const EdgeInsets.only(top: AppSpacing.xs),
          child: Text(
            _dueError ?? l10n.assignmentsCreateDueHint,
            style: theme.textTheme.bodySmall?.copyWith(
              color: _dueError == null
                  ? context.appColors.muted
                  : theme.colorScheme.error,
            ),
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        FilledButton(
          onPressed: _busy ? null : _submit,
          child: Text(
            _busy
                ? l10n.assignmentsCreateSubmitting
                : l10n.assignmentsCreateSubmit,
          ),
        ),
        const SizedBox(height: AppSpacing.sm),
        OutlinedButton(
          onPressed: _busy ? null : () => Navigator.of(context).pop(),
          child: Text(l10n.commonCancel),
        ),
      ],
    );
  }
}
