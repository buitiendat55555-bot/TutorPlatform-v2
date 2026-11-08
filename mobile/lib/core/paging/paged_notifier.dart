import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';

/// Trạng thái danh sách phân trang đã tải.
class PagedState<T> {
  const new({
    required this.items,
    required this.page,
    required this.hasMore,
    required this.totalCount,
    this.loadingMore = false,
    this.loadMoreError,
  });

  final List<T> items;
  final int page;
  final bool hasMore;
  final int totalCount;
  final bool loadingMore;
  final Object? loadMoreError;

  PagedState<T> copyWith({
    List<T>? items,
    int? page,
    bool? hasMore,
    int? totalCount,
    bool? loadingMore,
    Object? loadMoreError,
    bool clearError = false,
  }) => PagedState(
    items: items ?? this.items,
    page: page ?? this.page,
    hasMore: hasMore ?? this.hasMore,
    totalCount: totalCount ?? this.totalCount,
    loadingMore: loadingMore ?? this.loadingMore,
    loadMoreError: clearError ? null : (loadMoreError ?? this.loadMoreError),
  );
}

/// Nền chung cho danh sách phân trang: trang 1 trong `build`, `loadMore` nối
/// trang sau, `refresh` tải lại từ đầu. Lớp con cài [fetch] (và có thể gọi
/// `ref.watch` trong [prepare] để tự tải lại khi phụ thuộc đổi).
abstract class PagedNotifier<T> extends AsyncNotifier<PagedState<T>> {
  Future<PagedResult<T>> fetch(int page);

  /// Chạy đồng bộ đầu `build`; nơi đặt `ref.watch`.
  void prepare() {}

  @override
  Future<PagedState<T>> build() async {
    prepare();
    final first = await fetch(1);
    return PagedState(
      items: first.items,
      page: first.page,
      hasMore: first.hasMore,
      totalCount: first.totalCount,
    );
  }

  Future<void> loadMore() async {
    final current = state.value;
    if (current == null || current.loadingMore || !current.hasMore) return;
    state = AsyncData(current.copyWith(loadingMore: true, clearError: true));
    try {
      final next = await fetch(current.page + 1);
      state = AsyncData(
        current.copyWith(
          items: [...current.items, ...next.items],
          page: next.page,
          hasMore: next.hasMore,
          totalCount: next.totalCount,
          loadingMore: false,
        ),
      );
    } on Object catch (e) {
      state = AsyncData(current.copyWith(loadingMore: false, loadMoreError: e));
    }
  }

  Future<void> refresh() async {
    ref.invalidateSelf();
    await future;
  }
}
