import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/sheet_frame.dart';
import 'package:tutorplatform/features/catalog/data/catalog_api.dart';
import 'package:tutorplatform/features/group_classes/data/group_classes_api.dart';
import 'package:tutorplatform/features/group_classes/presentation/group_classes_providers.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Giới hạn khớp backend (`GroupClass`).
const int groupClassTitleMax = 120;
const int groupClassDescriptionMax = 1000;
const int groupClassMaxPrice = 5000000;
const List<int> groupClassDurations = [45, 60, 90, 120];
const List<int> groupClassCapacities = [2, 3, 4];

/// Mở sheet "Mở lớp học nhóm"; trả lớp vừa tạo, hoặc null nếu đóng.
Future<GroupClass?> showCreateGroupClassSheet(BuildContext context) =>
    showModalBottomSheet<GroupClass>(
      context: context,
      isScrollControlled: true,
      builder: (_) => const CreateGroupClassSheet(),
    );

class CreateGroupClassSheet extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<CreateGroupClassSheet> createState() =>
      _CreateGroupClassSheetState();
}

class _CreateGroupClassSheetState extends ConsumerState<CreateGroupClassSheet> {
  final _title = TextEditingController();
  final _description = TextEditingController();
  final _price = TextEditingController(text: '0');

  String? _subjectId;

  /// Ngày (giờ treo tường VN, 00:00) và giờ đã chọn.
  DateTime? _date;
  TimeOfDay _time = const TimeOfDay(hour: 19, minute: 0);
  int _duration = 60;
  int _capacity = 4;

  bool _busy = false;
  Object? _error;
  String? _titleError;
  String? _priceError;
  String? _startError;

  @override
  void dispose() {
    _title.dispose();
    _description.dispose();
    _price.dispose();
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
      lastDate: first.add(const Duration(days: 180)),
      helpText: context.l10n.groupClassFieldDate,
    );
    if (picked != null) {
      setState(() {
        _date = DateTime.utc(picked.year, picked.month, picked.day);
        _startError = null;
      });
    }
  }

  Future<void> _pickTime() async {
    final picked = await showTimePicker(
      context: context,
      initialTime: _time,
      helpText: context.l10n.groupClassFieldTime,
    );
    if (picked != null) {
      setState(() {
        _time = picked;
        _startError = null;
      });
    }
  }

  DateTime? get _startUtc {
    final d = _date;
    if (d == null) return null;
    return fromVn(
      DateTime.utc(d.year, d.month, d.day, _time.hour, _time.minute),
    );
  }

  Future<void> _submit() async {
    final l10n = context.l10n;
    final title = _title.text.trim();
    final description = _description.text.trim();
    final price = int.tryParse(_price.text.trim().replaceAll('.', ''));
    final start = _startUtc;
    setState(() {
      _titleError = title.isEmpty || title.length > groupClassTitleMax
          ? l10n.groupClassTitleRequired
          : null;
      _priceError = price == null || price < 0 || price > groupClassMaxPrice
          ? l10n.groupClassPriceInvalid
          : null;
      _startError = start == null
          ? l10n.assignmentsCreateDueRequired
          : !start.isAfter(ref.read(nowProvider)().toUtc())
          ? l10n.assignmentsCreateDuePast
          : null;
      _error = null;
    });
    final subject = _subjectId;
    if (_titleError != null ||
        _priceError != null ||
        _startError != null ||
        subject == null) {
      return;
    }
    setState(() => _busy = true);
    try {
      final created = await ref
          .read(groupClassActionsProvider)
          .create(
            NewGroupClass(
              title: title,
              description: description.isEmpty ? null : description,
              subjectId: subject,
              startsAt: start!,
              durationMinutes: _duration,
              capacity: _capacity,
              pricePerStudent: price!,
            ),
          );
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(l10n.groupClassCreated)));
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
    final subjects = ref.watch(catalogProvider).value?.subjects ?? const [];
    final date = _date;
    final dateText = date == null
        ? l10n.assignmentsCreatePickDate
        : DateFormat('dd/MM/yyyy', 'vi').format(date);
    final timeText =
        '${_time.hour.toString().padLeft(2, '0')}:'
        '${_time.minute.toString().padLeft(2, '0')}';

    return SheetFrame(
      title: l10n.groupClassCreateTitle,
      description: l10n.groupClassesIntroTutor,
      children: [
        if (_error != null) SheetError(errorMessage(_error!)),
        TextField(
          controller: _title,
          enabled: !_busy,
          maxLength: groupClassTitleMax,
          textCapitalization: TextCapitalization.sentences,
          decoration: InputDecoration(
            labelText: l10n.groupClassFieldTitle,
            errorText: _titleError,
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        DropdownButtonFormField<String>(
          initialValue: _subjectId,
          isExpanded: true,
          icon: const Icon(AppIcons.caretDown, size: 20),
          decoration: InputDecoration(labelText: l10n.groupClassFieldSubject),
          items: [
            for (final s in subjects)
              DropdownMenuItem(value: s.id, child: Text(s.name)),
          ],
          onChanged: _busy ? null : (v) => setState(() => _subjectId = v),
        ),
        const SizedBox(height: AppSpacing.md),
        Text(l10n.groupClassFieldDate, style: theme.textTheme.labelLarge),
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
        if (_startError case final error?)
          Padding(
            padding: const EdgeInsets.only(top: AppSpacing.xs),
            child: Text(
              error,
              style: theme.textTheme.bodySmall?.copyWith(
                color: theme.colorScheme.error,
              ),
            ),
          ),
        const SizedBox(height: AppSpacing.md),
        Text(l10n.groupClassFieldDuration, style: theme.textTheme.labelLarge),
        const SizedBox(height: AppSpacing.xs),
        Wrap(
          spacing: AppSpacing.sm,
          children: [
            for (final m in groupClassDurations)
              ChoiceChip(
                label: Text(l10n.groupClassMinutes(m)),
                selected: _duration == m,
                onSelected: _busy ? null : (_) => setState(() => _duration = m),
              ),
          ],
        ),
        const SizedBox(height: AppSpacing.md),
        Text(l10n.groupClassFieldCapacity, style: theme.textTheme.labelLarge),
        const SizedBox(height: AppSpacing.xs),
        Wrap(
          spacing: AppSpacing.sm,
          children: [
            for (final c in groupClassCapacities)
              ChoiceChip(
                label: Text('$c'),
                selected: _capacity == c,
                onSelected: _busy ? null : (_) => setState(() => _capacity = c),
              ),
          ],
        ),
        const SizedBox(height: AppSpacing.md),
        TextField(
          controller: _price,
          enabled: !_busy,
          keyboardType: TextInputType.number,
          decoration: InputDecoration(
            labelText: l10n.groupClassFieldPrice,
            helperText: l10n.groupClassPriceNote,
            helperMaxLines: 2,
            errorText: _priceError,
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        TextField(
          controller: _description,
          enabled: !_busy,
          minLines: 2,
          maxLines: 5,
          maxLength: groupClassDescriptionMax,
          textCapitalization: TextCapitalization.sentences,
          decoration: InputDecoration(
            labelText: l10n.groupClassFieldDescription,
            alignLabelWithHint: true,
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        FilledButton(
          onPressed: _busy || _subjectId == null ? null : _submit,
          child: Text(l10n.groupClassCreate),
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
