// Provider thủ công trong test; kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types
import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';

class _Notifier extends PagedNotifier<String> {
  @override
  bool get userScoped => false;

  Completer<PagedResult<String>>? gate;

  @override
  Future<PagedResult<String>> fetch(int page) {
    if (page == 1) return Future.value(_page(1, ['a', 'b'], more: true));
    return gate!.future;
  }

  void upsertFront(String x) {
    final s = state.value!;
    state = AsyncData(s.copyWith(items: [x, ...s.items]));
  }
}

PagedResult<String> _page(int page, List<String> items, {bool more = false}) =>
    PagedResult(
      items: items,
      page: page,
      pageSize: 2,
      totalCount: 10,
      totalPages: more ? 5 : page,
    );

final _provider =
    AsyncNotifierProvider.autoDispose<_Notifier, PagedState<String>>(
      _Notifier.new,
    );

void main() {
  test('upsert trong lúc loadMore không bị ghi đè; trùng bị loại', () async {
    final c = ProviderContainer();
    addTearDown(c.dispose);
    c.listen(_provider, (_, _) {});
    await c.read(_provider.future);
    final n = c.read(_provider.notifier)..gate = Completer();

    final loading = n.loadMore();
    n.upsertFront('x'); // sự kiện realtime đến giữa chừng
    n.gate!.complete(_page(2, ['b', 'c'])); // 'b' trùng
    await loading;

    final s = c.read(_provider).requireValue;
    expect(s.items, ['x', 'a', 'b', 'c']);
    expect(s.page, 2);
    expect(s.loadingMore, isFalse);
  });
}
