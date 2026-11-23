import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/blog/data/dto/blog_post.dart';
import 'package:tutorplatform/features/blog/domain/blog_repository.dart';

part 'blog_api.g.dart';

/// `GET /api/blog` và `GET /api/blog/{slug}` (công khai, không cần đăng nhập).
class BlogApi implements BlogRepository {
  const new(this._dio);

  final Dio _dio;

  @override
  Future<PagedResult<BlogPostSummary>> list({
    required int page,
    required int pageSize,
    String? tag,
    String? q,
  }) async {
    try {
      final response = await _dio.get<Object?>(
        '/api/blog',
        queryParameters: {
          if (tag != null && tag.isNotEmpty) 'tag': tag,
          if (q != null && q.isNotEmpty) 'q': q,
          'page': page,
          'pageSize': pageSize,
        },
      );
      return PagedResult.fromJson(response.data, BlogPostSummary.fromJson);
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<BlogPost> get(String slug) async {
    try {
      final response = await _dio.get<Object?>(
        '/api/blog/${Uri.encodeComponent(slug)}',
      );
      return BlogPost.fromJson((response.data! as Map).cast<String, Object?>());
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }
}

@Riverpod(keepAlive: true)
BlogRepository blogRepository(Ref ref) => BlogApi(ref.watch(apiDioProvider));
