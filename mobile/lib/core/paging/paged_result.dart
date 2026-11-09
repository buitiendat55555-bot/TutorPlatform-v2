/// `PagedResult<T>` của backend (`?page=&pageSize=`).
class PagedResult<T> {
  const new({
    required this.items,
    required this.page,
    required this.pageSize,
    required this.totalCount,
    required this.totalPages,
  });

  factory fromJson(
    Object? json,
    T Function(Map<String, Object?> json) parseItem,
  ) {
    final map = (json! as Map).cast<String, Object?>();
    final pageSize = (map['pageSize']! as num).toInt();
    final totalCount = (map['totalCount']! as num).toInt();
    final totalPages = map['totalPages'];
    return PagedResult(
      items: [
        for (final item in map['items']! as List<Object?>)
          parseItem((item! as Map).cast<String, Object?>()),
      ],
      page: (map['page']! as num).toInt(),
      pageSize: pageSize,
      totalCount: totalCount,
      totalPages: totalPages is num
          ? totalPages.toInt()
          : (pageSize == 0 ? 0 : (totalCount / pageSize).ceil()),
    );
  }

  final List<T> items;
  final int page;
  final int pageSize;
  final int totalCount;
  final int totalPages;

  bool get hasMore => page < totalPages;
}
