import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/paged_list_view.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/blog/data/dto/blog_post.dart';
import 'package:tutorplatform/features/blog/presentation/blog_controllers.dart';
import 'package:tutorplatform/features/blog/presentation/widgets/blog_post_card.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/filter_chips.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/blog` (công khai): bài đã xuất bản, tìm theo từ khoá, lọc chủ đề, cuộn
/// vô hạn và kéo để làm mới.
class BlogListScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<BlogListScreen> createState() => _BlogListScreenState();
}

class _BlogListScreenState extends ConsumerState<BlogListScreen> {
  final _search = TextEditingController();
  BlogQuery _query = const BlogQuery();

  /// Chủ đề đã gặp (gom từ các bài đã tải, giữ lại khi lọc) để không cần API
  /// riêng; như web.
  final _knownTags = <String>{};

  @override
  void dispose() {
    _search.dispose();
    super.dispose();
  }

  void _setQuery({String? tag, String? q}) => setState(
    () => _query = BlogQuery(tag: tag ?? _query.tag, q: q ?? _query.q),
  );

  void _submit(String value) => _setQuery(q: value.trim());

  void _clearSearch() {
    _search.clear();
    _setQuery(q: '');
  }

  void _clearAll() {
    _search.clear();
    setState(() => _query = const BlogQuery());
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final list = ref.watch(blogListProvider(_query));
    final loaded = list.value;
    if (loaded != null) {
      for (final p in loaded.items) {
        _knownTags.addAll(p.tags);
      }
    }
    if (_query.tag.isNotEmpty) _knownTags.add(_query.tag);
    final filtering = _query.tag.isNotEmpty || _query.q.isNotEmpty;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.blogTitle),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go(AppRoutes.home),
        ),
      ),
      body: SafeArea(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(
                AppSpacing.lg,
                AppSpacing.sm,
                AppSpacing.lg,
                0,
              ),
              child: Text(
                l10n.blogDescription,
                style: theme.textTheme.bodyMedium?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
            ),
            Padding(
              padding: const EdgeInsets.all(AppSpacing.lg),
              child: TextField(
                controller: _search,
                textInputAction: TextInputAction.search,
                onSubmitted: _submit,
                onChanged: (_) => setState(() {}),
                maxLength: 100,
                buildCounter: (
                  _, {
                  required currentLength,
                  required isFocused,
                  maxLength,
                }) => null,
                decoration: InputDecoration(
                  hintText: l10n.blogSearchHint,
                  prefixIcon: const Icon(AppIcons.magnifyingGlass),
                  suffixIcon: _search.text.isEmpty
                      ? null
                      : IconButton(
                          tooltip: l10n.blogSearchClear,
                          icon: const Icon(AppIcons.close),
                          onPressed: _clearSearch,
                        ),
                ),
              ),
            ),
            if (_knownTags.isNotEmpty)
              Semantics(
                container: true,
                label: l10n.blogTagsLabel,
                child: SizedBox(
                  height: 48,
                  child: ListView.separated(
                    scrollDirection: Axis.horizontal,
                    padding: const EdgeInsets.symmetric(
                      horizontal: AppSpacing.lg,
                    ),
                    itemCount: _knownTags.length + 1,
                    separatorBuilder: (_, _) =>
                        const SizedBox(width: AppSpacing.sm),
                    itemBuilder: (context, i) {
                      if (i == 0) {
                        return SelectChip(
                          label: l10n.blogTagAll,
                          selected: _query.tag.isEmpty,
                          onTap: () => _setQuery(tag: ''),
                        );
                      }
                      final tag = _knownTags.elementAt(i - 1);
                      return SelectChip(
                        label: tag,
                        selected: _query.tag == tag,
                        onTap: () => _setQuery(tag: tag),
                      );
                    },
                  ),
                ),
              ),
            Expanded(
              child: list.when(
                loading: () => Semantics(
                  label: l10n.blogLoading,
                  child: const _ListSkeleton(),
                ),
                error: (e, _) => ErrorState(
                  error: e,
                  onRetry: () => ref.invalidate(blogListProvider(_query)),
                ),
                data: (state) {
                  final notifier = ref.read(blogListProvider(_query).notifier);
                  if (state.items.isEmpty) {
                    return RefreshIndicator(
                      onRefresh: notifier.refresh,
                      child: LayoutBuilder(
                        builder: (context, box) => SingleChildScrollView(
                          physics: const AlwaysScrollableScrollPhysics(),
                          child: SizedBox(
                            height: box.maxHeight,
                            child: EmptyState(
                              icon: AppIcons.bookOpenText,
                              title: filtering
                                  ? l10n.blogNoMatchTitle
                                  : l10n.blogEmptyTitle,
                              message: filtering
                                  ? l10n.blogNoMatchBody
                                  : l10n.blogEmptyBody,
                              actionLabel: filtering
                                  ? l10n.blogClearFilters
                                  : null,
                              onAction: _clearAll,
                            ),
                          ),
                        ),
                      ),
                    );
                  }
                  return PagedListView<BlogPostSummary>(
                    items: state.items,
                    hasMore: state.hasMore,
                    onLoadMore: notifier.loadMore,
                    onRefresh: notifier.refresh,
                    footer: state.loadMoreError == null
                        ? null
                        : Center(
                            child: TextButton(
                              onPressed: notifier.loadMore,
                              child: Text(l10n.blogLoadMoreRetry),
                            ),
                          ),
                    itemBuilder: (context, item) => BlogPostCard(post: item),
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

class _ListSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => ListView(
    padding: const EdgeInsets.all(AppSpacing.lg),
    physics: const NeverScrollableScrollPhysics(),
    children: const [
      Skeleton(height: 220),
      SizedBox(height: AppSpacing.md),
      Skeleton(height: 220),
    ],
  );
}
