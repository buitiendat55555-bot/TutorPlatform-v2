// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'blog_post.freezed.dart';
part 'blog_post.g.dart';

/// `BlogPostSummaryDto`: một dòng trong danh sách blog công khai.
@freezed
abstract class BlogPostSummary with _$BlogPostSummary {
  const factory BlogPostSummary({
    required String slug,
    required String title,
    required String summary,
    required DateTime publishedAt,
    required String authorName,
    String? coverImageUrl,
    @Default(<String>[]) List<String> tags,
  }) = _BlogPostSummary;

  factory BlogPostSummary.fromJson(Map<String, Object?> json) =>
      _$BlogPostSummaryFromJson(json);
}

/// `GET /api/blog/{slug}`. [bodyMarkdown] là Markdown thuần do quản trị nhập,
/// CÓ THỂ chứa HTML: chỉ được hiển thị qua `SafeMarkdown`.
@freezed
abstract class BlogPost with _$BlogPost {
  const factory BlogPost({
    required String slug,
    required String title,
    required String summary,
    required DateTime publishedAt,
    required String authorName,
    required String bodyMarkdown,
    String? coverImageUrl,
    @Default(<String>[]) List<String> tags,
  }) = _BlogPost;

  factory BlogPost.fromJson(Map<String, Object?> json) =>
      _$BlogPostFromJson(json);
}
