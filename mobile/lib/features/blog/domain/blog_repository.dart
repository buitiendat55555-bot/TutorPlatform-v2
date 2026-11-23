import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/blog/data/dto/blog_post.dart';

abstract class BlogRepository {
  /// Bài đã xuất bản (mới nhất trước), lọc theo [tag] và từ khoá [q].
  Future<PagedResult<BlogPostSummary>> list({
    required int page,
    required int pageSize,
    String? tag,
    String? q,
  });

  /// Một bài theo [slug]; 404 `blog.not_found` ⇒ `AppException` status 404.
  Future<BlogPost> get(String slug);
}
