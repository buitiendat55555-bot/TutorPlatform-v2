import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/booking/domain/slot_grid.dart';
import 'package:tutorplatform/features/booking/presentation/widgets/dashed_border.dart';
import 'package:tutorplatform/features/config/data/config_providers.dart';
import 'package:tutorplatform/features/tutors/data/dto/availability_slot.dart';
import 'package:tutorplatform/features/tutors/data/tutors_api.dart';
import 'package:tutorplatform/l10n/l10n.dart';

String _dayMonth(DateTime d) => formatDate(d).substring(0, 5);

/// Chọn giờ bắt đầu trên mobile: dải ngày cuộn ngang (một tuần, giờ VN) +
/// các ô 30 phút của ngày đang chọn. Ô trống viền đứt nét, khối đã chọn nền
/// `primary`, ô bận/quá khứ bị khoá.
class WeekSlotPicker extends ConsumerStatefulWidget {
  const new({
    required this.tutorId,
    required this.availability,
    required this.durationMinutes,
    required this.selected,
    required this.onPick,
    super.key,
  });

  final String tutorId;
  final List<AvailabilitySlot> availability;
  final int durationMinutes;
  final DateTime? selected;
  final ValueChanged<DateTime> onPick;

  @override
  ConsumerState<WeekSlotPicker> createState() => _WeekSlotPickerState();
}

class _WeekSlotPickerState extends ConsumerState<WeekSlotPicker> {
  late final DateTime _now = ref.read(nowProvider)();
  late DateTime _weekStart = _initialWeek();
  int? _day;

  DateTime _initialWeek() {
    final min = firstBookableWeek(_now, ref.read(policyProvider).minLead);
    final sel = widget.selected;
    if (sel != null && !vnWeekStart(sel).isBefore(min)) {
      return vnWeekStart(sel);
    }
    return min;
  }

  void _moveWeek(int delta) => setState(() {
    _weekStart = addDays(_weekStart, 7 * delta);
    _day = null;
  });

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final policy = ref.watch(policyProvider);
    final min = firstBookableWeek(_now, policy.minLead);
    final max = lastBookableWeek(_now, policy.maxAdvance);
    final canPrev = _weekStart.isAfter(min);
    final canNext = _weekStart.isBefore(max);
    final busy = ref.watch(tutorBusyProvider(widget.tutorId, _weekStart));

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            IconButton(
              tooltip: l10n.bookPrevWeek,
              onPressed: canPrev ? () => _moveWeek(-1) : null,
              icon: const Icon(AppIcons.caretLeft),
            ),
            Expanded(
              child: Text(
                l10n.bookWeekRange(
                  _dayMonth(_weekStart),
                  _dayMonth(addDays(_weekStart, 6)),
                ),
                textAlign: TextAlign.center,
                style: theme.textTheme.titleSmall?.copyWith(
                  fontFeatures: const [FontFeature.tabularFigures()],
                ),
              ),
            ),
            IconButton(
              tooltip: l10n.bookNextWeek,
              onPressed: canNext ? () => _moveWeek(1) : null,
              icon: const Icon(AppIcons.caretRight),
            ),
          ],
        ),
        Text(
          l10n.bookTimezone,
          style: theme.textTheme.bodySmall?.copyWith(
            color: context.appColors.muted,
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        busy.when(
          loading: () => const _PickerSkeleton(),
          error: (e, _) => SizedBox(
            height: 320,
            child: ErrorState(
              error: e,
              onRetry: () =>
                  ref.invalidate(tutorBusyProvider(widget.tutorId, _weekStart)),
            ),
          ),
          data: (slots) {
            final grid = buildWeekGrid(
              weekStart: _weekStart,
              availability: widget.availability,
              busy: slots,
              durationMinutes: widget.durationMinutes,
              now: _now,
              minLead: policy.minLead,
              maxAdvance: policy.maxAdvance,
            );
            final firstFree = grid.days.indexWhere((d) => d.hasFree);
            final index = _day ?? (firstFree < 0 ? 0 : firstFree);
            return Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                _DayStrip(
                  days: grid.days,
                  selectedIndex: index,
                  onSelect: (i) => setState(() => _day = i),
                ),
                const SizedBox(height: AppSpacing.lg),
                if (firstFree < 0)
                  Text(
                    l10n.bookNoSlotsWeek,
                    style: theme.textTheme.bodyMedium?.copyWith(
                      color: context.appColors.muted,
                    ),
                  )
                else
                  _SlotWrap(
                    day: grid.days[index],
                    selected: widget.selected,
                    durationMinutes: widget.durationMinutes,
                    onPick: widget.onPick,
                  ),
              ],
            );
          },
        ),
      ],
    );
  }
}

class _DayStrip extends StatelessWidget {
  const new({
    required this.days,
    required this.selectedIndex,
    required this.onSelect,
  });

  final List<DayColumn> days;
  final int selectedIndex;
  final ValueChanged<int> onSelect;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final l10n = context.l10n;
    return SizedBox(
      height: 72,
      child: ListView.separated(
        scrollDirection: Axis.horizontal,
        itemCount: days.length,
        separatorBuilder: (_, _) => const SizedBox(width: AppSpacing.sm),
        itemBuilder: (context, i) {
          final day = days[i];
          final selected = i == selectedIndex;
          final fg = selected
              ? scheme.onPrimary
              : day.hasFree
              ? scheme.onSurface
              : context.appColors.muted;
          return Semantics(
            button: true,
            selected: selected,
            label:
                '${l10n.dayLong(day.weekday)} ${_dayMonth(day.date)}'
                '${day.hasFree ? '' : ', ${l10n.bookDayFull}'}',
            excludeSemantics: true,
            child: InkWell(
              onTap: () => onSelect(i),
              borderRadius: BorderRadius.circular(AppRadius.control),
              child: Container(
                width: 56,
                decoration: BoxDecoration(
                  color: selected ? scheme.primary : null,
                  borderRadius: BorderRadius.circular(AppRadius.control),
                  border: Border.all(
                    color: selected ? scheme.primary : scheme.outline,
                  ),
                ),
                child: Column(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: [
                    Text(
                      l10n.dayShort(day.weekday),
                      style: theme.textTheme.labelMedium?.copyWith(color: fg),
                    ),
                    const SizedBox(height: 2),
                    Text(
                      _dayMonth(day.date),
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: fg,
                        fontFeatures: const [FontFeature.tabularFigures()],
                      ),
                    ),
                  ],
                ),
              ),
            ),
          );
        },
      ),
    );
  }
}

class _SlotWrap extends StatelessWidget {
  const new({
    required this.day,
    required this.selected,
    required this.durationMinutes,
    required this.onPick,
  });

  final DayColumn day;
  final DateTime? selected;
  final int durationMinutes;
  final ValueChanged<DateTime> onPick;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final minutes = day.cells.keys.toList()..sort();
    if (minutes.isEmpty || !day.hasFree) {
      return Text(
        l10n.bookNoSlotsDay,
        style: Theme.of(context).textTheme.bodyMedium
            ?.copyWith(color: context.appColors.muted),
      );
    }
    return Wrap(
      spacing: AppSpacing.sm,
      runSpacing: AppSpacing.sm,
      children: [
        for (final m in minutes)
          _SlotTile(
            cell: day.cells[m]!,
            inSelection: isInSelection(
              day.cells[m]!,
              selected,
              durationMinutes,
            ),
            onTap: () => onPick(day.cells[m]!.startsAt),
          ),
      ],
    );
  }
}

class _SlotTile extends StatelessWidget {
  const new({
    required this.cell,
    required this.inSelection,
    required this.onTap,
  });

  final SlotCell cell;
  final bool inSelection;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final l10n = context.l10n;
    final time = formatMinutes(cell.minute);
    final free = cell.state == CellState.free;
    final radius = BorderRadius.circular(AppRadius.control);
    final fg = inSelection
        ? scheme.onPrimary
        : free
        ? scheme.onSurface
        : context.appColors.muted;
    final label = Text(
      time,
      style: theme.textTheme.labelMedium?.copyWith(
        color: fg,
        fontFeatures: const [FontFeature.tabularFigures()],
        decoration: cell.state == CellState.busy
            ? TextDecoration.lineThrough
            : null,
      ),
    );
    final body = inSelection
        ? DecoratedBox(
            decoration: BoxDecoration(
              color: scheme.primary,
              borderRadius: radius,
            ),
            child: Center(child: label),
          )
        : free
        ? DashedBorder(
            color: scheme.primary,
            radius: AppRadius.control,
            child: Center(child: label),
          )
        : DecoratedBox(
            decoration: BoxDecoration(
              color: context.appColors.primarySoft.withValues(alpha: 0.5),
              borderRadius: radius,
            ),
            child: Center(child: label),
          );
    return Semantics(
      button: free,
      selected: inSelection,
      enabled: free,
      label: free ? l10n.bookSlotFree(time) : l10n.bookSlotUnavailable(time),
      excludeSemantics: true,
      child: InkWell(
        onTap: free ? onTap : null,
        borderRadius: radius,
        child: SizedBox(width: 72, height: 48, child: body),
      ),
    );
  }
}

class _PickerSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) {
    return const Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Skeleton(width: 56, height: 72),
            SizedBox(width: AppSpacing.sm),
            Skeleton(width: 56, height: 72),
            SizedBox(width: AppSpacing.sm),
            Skeleton(width: 56, height: 72),
            SizedBox(width: AppSpacing.sm),
            Skeleton(width: 56, height: 72),
          ],
        ),
        SizedBox(height: AppSpacing.lg),
        Wrap(
          spacing: AppSpacing.sm,
          runSpacing: AppSpacing.sm,
          children: [
            Skeleton(width: 72, height: 48),
            Skeleton(width: 72, height: 48),
            Skeleton(width: 72, height: 48),
            Skeleton(width: 72, height: 48),
          ],
        ),
      ],
    );
  }
}
