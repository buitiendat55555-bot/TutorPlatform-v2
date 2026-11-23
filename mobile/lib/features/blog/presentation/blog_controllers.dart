// Provider thủ công (notifier có tham số); kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'package:flutter/foundation.dart' show immutable;
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/blog/data/blog_api.dart';
import 'package:tutorplatform/features/blog/data/dto/blog_post.dart';

const int blogPageSize = 10;

@immutable
/// Bộ lọc danh sách blog: chủ đề [tag] và từ khoá [q] (rỗng = không lọc).
class BlogQuery {
  const new({this.tag = '', this.q = ''});

  final String tag;
  final String q;

  @override
  bool operator ==(Object other) =>
      other is BlogQuery && other.tag == tag && other.q == q;

  @override
  int get hashCode => Object.hash(tag, q);
}

/// Danh sách bài công khai: không phụ thuộc người dùng nên không tải lại khi
/// đổi tài khoản.
class BlogListController extends PagedNotifier<BlogPostSummary> {
  new(this.query);

  final BlogQuery query;

  @override
  bool get userScoped => false;

  @override
  Object? keyOf(BlogPostSummary item) => item.slug;

  @override
  Future<PagedResult<BlogPostSummary>> fetch(int page) => ref
      .read(blogRepositoryProvider)
      .list(page: page, pageSize: blogPageSize, tag: query.tag, q: query.q);
}

final blogListProvider = AsyncNotifierProvider.autoDispose
    .family<BlogListController, PagedState<BlogPostSummary>, BlogQuery>(
      BlogListController.new,
    );

/// Một bài theo slug.
final blogPostProvider = FutureProvider.autoDispose.family<BlogPost, String>(
  (ref, slug) => ref.watch(blogRepositoryProvider).get(slug),
);
