import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Danh sách cuộn vô hạn có kéo-để-làm-mới. Gọi [onLoadMore] khi cuộn gần
/// cuối và [hasMore]. Trạng thái rỗng/lỗi do màn hình quyết định.
class PagedListView<T> extends StatefulWidget {
  const new({
    required this.items,
    required this.itemBuilder,
    required this.hasMore,
    required this.onLoadMore,
    required this.onRefresh,
    this.padding = const EdgeInsets.all(AppSpacing.lg),
    this.separator = const SizedBox(height: AppSpacing.md),
    this.footer,
    super.key,
  });

  final List<T> items;
  final Widget Function(BuildContext context, T item) itemBuilder;
  final bool hasMore;
  final VoidCallback onLoadMore;
  final Future<void> Function() onRefresh;
  final EdgeInsetsGeometry padding;
  final Widget separator;

  /// Hiện ở cuối danh sách khi không còn trang để tải (vd. nút thử lại).
  final Widget? footer;

  @override
  State<PagedListView<T>> createState() => _PagedListViewState<T>();
}

class _PagedListViewState<T> extends State<PagedListView<T>> {
  final _controller = ScrollController();

  @override
  void initState() {
    super.initState();
    _controller.addListener(_maybeLoadMore);
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  void _maybeLoadMore() {
    if (!widget.hasMore || !_controller.hasClients) return;
    final position = _controller.position;
    if (position.pixels >= position.maxScrollExtent - 240) {
      widget.onLoadMore();
    }
  }

  @override
  Widget build(BuildContext context) {
    return RefreshIndicator(
      onRefresh: widget.onRefresh,
      child: ListView.separated(
        controller: _controller,
        physics: const AlwaysScrollableScrollPhysics(),
        padding: widget.padding,
        itemCount:
            widget.items.length +
            (widget.hasMore || widget.footer != null ? 1 : 0),
        separatorBuilder: (_, _) => widget.separator,
        itemBuilder: (context, index) {
          if (index >= widget.items.length) {
            if (!widget.hasMore) return widget.footer!;
            return const Padding(
              padding: EdgeInsets.all(AppSpacing.lg),
              child: Center(
                child: SizedBox(
                  width: 24,
                  height: 24,
                  child: CircularProgressIndicator(strokeWidth: 2),
                ),
              ),
            );
          }
          return widget.itemBuilder(context, widget.items[index]);
        },
      ),
    );
  }
}
