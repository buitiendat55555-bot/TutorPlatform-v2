import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/catalog/data/catalog_api.dart';
import 'package:tutorplatform/features/tutors/data/dto/teaching_mode.dart';
import 'package:tutorplatform/features/tutors/domain/tutor_filters.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/filter_chips.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Mở bảng bộ lọc; trả bộ lọc mới khi bấm Áp dụng (hoặc đã xoá lọc), `null`
/// nếu đóng mà không áp dụng.
Future<TutorFilters?> showTutorFilterSheet(
  BuildContext context,
  TutorFilters initial,
) {
  return showModalBottomSheet<TutorFilters>(
    context: context,
    isScrollControlled: true,
    showDragHandle: true,
    useSafeArea: true,
    backgroundColor: Theme.of(context).colorScheme.surface,
    builder: (_) => _FilterSheet(initial: initial),
  );
}

class _FilterSheet extends ConsumerStatefulWidget {
  const new({required this.initial});

  final TutorFilters initial;

  @override
  ConsumerState<_FilterSheet> createState() => _FilterSheetState();
}

class _FilterSheetState extends ConsumerState<_FilterSheet> {
  late TutorFilters _draft = widget.initial;
  late final TextEditingController _area = TextEditingController(
    text: widget.initial.area ?? '',
  );

  @override
  void dispose() {
    _area.dispose();
    super.dispose();
  }

  void _update(TutorFilters Function(TutorFilters) change) =>
      setState(() => _draft = change(_draft));

  RangeValues get _range => RangeValues(
    (_draft.minRate ?? 0).clamp(0, rateSliderMax).toDouble(),
    (_draft.maxRate ?? rateSliderMax).clamp(0, rateSliderMax).toDouble(),
  );

  String _rateLabel(AppStrings l10n) {
    final min = _draft.minRate;
    final max = _draft.maxRate;
    if (min == null && max == null) return l10n.filterPriceAny;
    if (min != null && max != null) {
      return l10n.filterPriceRange(formatVnd(min), formatVnd(max));
    }
    return min != null
        ? l10n.filterPriceFrom(formatVnd(min))
        : l10n.filterPriceUpTo(formatVnd(max!));
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final l10n = context.l10n;
    final catalog = ref.watch(catalogProvider).value;
    final grades = catalog?.grades ?? const [];
    final subjects = catalog?.subjects ?? const [];

    Widget section(String title, Widget child) => Padding(
      padding: const EdgeInsets.only(bottom: AppSpacing.xl),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(title, style: theme.textTheme.titleSmall),
          const SizedBox(height: AppSpacing.sm),
          child,
        ],
      ),
    );

    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Flexible(
            child: ListView(
              padding: const EdgeInsets.fromLTRB(
                AppSpacing.xl,
                0,
                AppSpacing.xl,
                AppSpacing.lg,
              ),
              shrinkWrap: true,
              children: [
                Text(l10n.filterTitle, style: theme.textTheme.titleLarge),
                const SizedBox(height: AppSpacing.lg),
                if (subjects.isNotEmpty)
                  section(
                    l10n.filterSubject,
                    Wrap(
                      spacing: AppSpacing.sm,
                      children: [
                        SelectChip(
                          label: l10n.filterAll,
                          selected: _draft.subjectId == null,
                          onTap: () =>
                              _update((f) => f.copyWith(subjectId: null)),
                        ),
                        for (final s in subjects)
                          SelectChip(
                            label: s.name,
                            selected: _draft.subjectId == s.id,
                            onTap: () =>
                                _update((f) => f.copyWith(subjectId: s.id)),
                          ),
                      ],
                    ),
                  ),
                if (grades.isNotEmpty)
                  section(
                    l10n.filterGrade,
                    Wrap(
                      spacing: AppSpacing.sm,
                      children: [
                        SelectChip(
                          label: l10n.filterAll,
                          selected: _draft.gradeLevelId == null,
                          onTap: () =>
                              _update((f) => f.copyWith(gradeLevelId: null)),
                        ),
                        for (final g in grades)
                          SelectChip(
                            label: g.name,
                            selected: _draft.gradeLevelId == g.id,
                            onTap: () =>
                                _update((f) => f.copyWith(gradeLevelId: g.id)),
                          ),
                      ],
                    ),
                  ),
                section(
                  l10n.filterPrice,
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        _rateLabel(l10n),
                        style: theme.textTheme.bodyMedium?.copyWith(
                          fontFeatures: const [FontFeature.tabularFigures()],
                        ),
                      ),
                      RangeSlider(
                        values: _range,
                        max: rateSliderMax.toDouble(),
                        divisions: rateSliderMax ~/ rateSliderStep,
                        onChanged: (v) => _update(
                          (f) => f.copyWith(
                            minRate: v.start <= 0 ? null : v.start.round(),
                            maxRate: v.end >= rateSliderMax
                                ? null
                                : v.end.round(),
                          ),
                        ),
                      ),
                    ],
                  ),
                ),
                section(
                  l10n.filterRating,
                  Wrap(
                    spacing: AppSpacing.sm,
                    children: [
                      SelectChip(
                        label: l10n.filterAll,
                        selected: _draft.minRating == null,
                        onTap: () =>
                            _update((f) => f.copyWith(minRating: null)),
                      ),
                      for (final r in const [3.0, 4.0, 4.5])
                        SelectChip(
                          label: l10n.filterRatingAtLeast(
                            r == r.truncateToDouble()
                                ? '${r.toInt()}'
                                : r.toString().replaceAll('.', ','),
                          ),
                          selected: _draft.minRating == r,
                          onTap: () => _update((f) => f.copyWith(minRating: r)),
                        ),
                    ],
                  ),
                ),
                section(
                  l10n.filterMode,
                  Wrap(
                    spacing: AppSpacing.sm,
                    children: [
                      SelectChip(
                        label: l10n.filterAll,
                        selected: _draft.mode == null,
                        onTap: () => _update((f) => f.copyWith(mode: null)),
                      ),
                      SelectChip(
                        label: l10n.modeOnline,
                        selected: _draft.mode == TeachingMode.online,
                        onTap: () => _update(
                          (f) => f.copyWith(mode: TeachingMode.online),
                        ),
                      ),
                      SelectChip(
                        label: l10n.modeOffline,
                        selected: _draft.mode == TeachingMode.offline,
                        onTap: () => _update(
                          (f) => f.copyWith(mode: TeachingMode.offline),
                        ),
                      ),
                    ],
                  ),
                ),
                section(
                  l10n.filterArea,
                  TextField(
                    controller: _area,
                    textInputAction: TextInputAction.done,
                    decoration: InputDecoration(hintText: l10n.filterAreaHint),
                    onChanged: (v) => _update(
                      (f) => f.copyWith(area: v.trim().isEmpty ? null : v),
                    ),
                  ),
                ),
                section(
                  l10n.filterSort,
                  Wrap(
                    spacing: AppSpacing.sm,
                    children: [
                      for (final s in TutorSort.values)
                        SelectChip(
                          label: switch (s) {
                            TutorSort.rating => l10n.sortRating,
                            TutorSort.priceAsc => l10n.sortPriceAsc,
                            TutorSort.priceDesc => l10n.sortPriceDesc,
                            TutorSort.experience => l10n.sortExperience,
                            TutorSort.newest => l10n.sortNewest,
                          },
                          selected: _draft.sort == s,
                          onTap: () => _update((f) => f.copyWith(sort: s)),
                        ),
                    ],
                  ),
                ),
              ],
            ),
          ),
          DecoratedBox(
            decoration: BoxDecoration(
              border: Border(top: BorderSide(color: theme.colorScheme.outline)),
            ),
            child: Padding(
              padding: const EdgeInsets.all(AppSpacing.lg),
              child: Row(
                children: [
                  Expanded(
                    child: OutlinedButton(
                      onPressed: () {
                        _area.clear();
                        _update((f) => f.cleared());
                      },
                      child: Text(l10n.searchClearFilters),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.md),
                  Expanded(
                    child: FilledButton(
                      onPressed: () => Navigator.of(context).pop(_draft),
                      child: Text(l10n.filterApply),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}
