import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/paged_list_view.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_summary.dart';
import 'package:tutorplatform/features/tutors/domain/tutor_filters.dart';
import 'package:tutorplatform/features/tutors/presentation/tutor_controllers.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/filter_sheet.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_card.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/tim-gia-su`: ô tìm + nút Bộ lọc + danh sách gia sư cuộn vô hạn.
/// Bộ lọc nằm trong state của màn; mỗi bộ lọc là một khoá của provider nên
/// đổi lọc luôn tải lại từ trang 1.
class SearchScreen extends ConsumerStatefulWidget {
  const new({this.initialQuery, this.initialSubjectId, super.key});

  final String? initialQuery;
  final String? initialSubjectId;

  @override
  ConsumerState<SearchScreen> createState() => _SearchScreenState();
}

class _SearchScreenState extends ConsumerState<SearchScreen> {
  late TutorFilters _filters = TutorFilters(
    q: widget.initialQuery,
    subjectId: widget.initialSubjectId,
  );
  late final TextEditingController _query = TextEditingController(
    text: widget.initialQuery ?? '',
  );

  @override
  void dispose() {
    _query.dispose();
    super.dispose();
  }

  void _submit(String value) {
    final text = value.trim();
    setState(() => _filters = _filters.copyWith(q: text.isEmpty ? null : text));
  }

  Future<void> _openFilters() async {
    final result = await showTutorFilterSheet(context, _filters);
    if (result != null && mounted) setState(() => _filters = result);
  }

  void _clearAll() {
    _query.clear();
    setState(() => _filters = const TutorFilters());
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final provider = tutorSearchProvider(_filters);
    final result = ref.watch(provider);
    final active = _filters.activeCount;

    return Scaffold(
      appBar: AppBar(title: Text(l10n.searchTitle)),
      body: SafeArea(
        child: Column(
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(
                AppSpacing.lg,
                AppSpacing.sm,
                AppSpacing.lg,
                AppSpacing.md,
              ),
              child: Row(
                children: [
                  Expanded(
                    child: TextField(
                      controller: _query,
                      textInputAction: TextInputAction.search,
                      onSubmitted: _submit,
                      decoration: InputDecoration(
                        hintText: l10n.discoverSearchHint,
                        prefixIcon: const Icon(AppIcons.magnifyingGlass),
                      ),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.sm),
                  OutlinedButton.icon(
                    onPressed: _openFilters,
                    icon: const Icon(AppIcons.slidersHorizontal, size: 20),
                    label: Text(
                      active == 0
                          ? l10n.searchFilters
                          : l10n.searchFiltersCount('$active'),
                    ),
                  ),
                ],
              ),
            ),
            Expanded(
              child: result.when(
                loading: () => const _SkeletonList(),
                error: (e, _) => ErrorState(
                  error: e,
                  onRetry: () => ref.invalidate(provider),
                ),
                data: (state) {
                  if (state.items.isEmpty) {
                    return EmptyState(
                      icon: AppIcons.magnifyingGlass,
                      title: l10n.searchEmptyTitle,
                      message: l10n.searchEmptyBody,
                      actionLabel: l10n.searchClearFilters,
                      onAction: _clearAll,
                    );
                  }
                  final filtering = active > 0 || _filters.q != null;
                  return _Results(
                    state: state,
                    provider: provider,
                    onClear: filtering ? _clearAll : null,
                  );
                },
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _Results extends ConsumerWidget {
  const new({required this.state, required this.provider, this.onClear});

  final PagedState<TutorSummary> state;

  /// Có bộ lọc/từ khoá đang bật: hiện "Xoá bộ lọc" cạnh số kết quả.
  final VoidCallback? onClear;
  final AsyncNotifierProvider<TutorSearchController, PagedState<TutorSummary>>
  provider;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final notifier = ref.read(provider.notifier);
    final theme = Theme.of(context);
    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(
            AppSpacing.lg,
            AppSpacing.xs,
            AppSpacing.lg,
            AppSpacing.xs,
          ),
          child: Row(
            children: [
              Expanded(
                child: Text(
                  l10n.searchResultCount('${state.totalCount}'),
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: context.appColors.muted,
                  ),
                ),
              ),
              if (onClear != null)
                TextButton(
                  onPressed: onClear,
                  style: TextButton.styleFrom(
                    visualDensity: VisualDensity.compact,
                    textStyle: theme.textTheme.labelMedium,
                  ),
                  child: Text(l10n.searchClearFilters),
                ),
            ],
          ),
        ),
        Expanded(
          child: PagedListView<TutorSummary>(
            items: state.items,
            hasMore: state.hasMore && state.loadMoreError == null,
            onLoadMore: notifier.loadMore,
            onRefresh: notifier.refresh,
            footer: state.loadMoreError == null
                ? null
                : TextButton(
                    onPressed: notifier.loadMore,
                    child: Text(l10n.searchLoadMoreError),
                  ),
            itemBuilder: (context, tutor) => TutorCard(tutor: tutor),
          ),
        ),
      ],
    );
  }
}

class _SkeletonList extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) {
    // Trình đọc màn hình nghe "Đang tải…" thay vì im lặng (khung xương đã
    // ExcludeSemantics).
    return Semantics(
      liveRegion: true,
      label: context.l10n.commonLoading,
      child: ListView.separated(
        physics: const NeverScrollableScrollPhysics(),
        padding: const EdgeInsets.all(AppSpacing.lg),
        itemCount: 4,
        separatorBuilder: (_, _) => const SizedBox(height: AppSpacing.md),
        itemBuilder: (_, _) => const TutorCardSkeleton(),
      ),
    );
  }
}
