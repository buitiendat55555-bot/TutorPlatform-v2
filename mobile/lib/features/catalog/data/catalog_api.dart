import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/catalog/data/dto/grade_level.dart';
import 'package:tutorplatform/features/catalog/data/dto/subject.dart';
import 'package:tutorplatform/features/catalog/domain/catalog_repository.dart';

part 'catalog_api.g.dart';

/// `/api/catalog/{subjects,grade-levels}` (công khai).
class CatalogApi implements CatalogRepository {
  new(this._dio);

  final Dio _dio;

  Future<List<Map<String, Object?>>> _list(String path) async {
    try {
      final response = await _dio.get<Object?>(path);
      return [
        for (final e in response.data! as List<Object?>)
          (e! as Map).cast<String, Object?>(),
      ];
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<Catalog> load() async {
    final results = await Future.wait([
      _list('/api/catalog/subjects'),
      _list('/api/catalog/grade-levels'),
    ]);
    return Catalog(
      subjects: results[0].map(Subject.fromJson).toList(),
      grades: results[1].map(GradeLevel.fromJson).toList(),
    );
  }
}

@Riverpod(keepAlive: true)
CatalogRepository catalogRepository(Ref ref) =>
    CatalogApi(ref.watch(apiDioProvider));

/// Danh mục được giữ trong bộ nhớ suốt phiên chạy; kéo-để-làm-mới ở màn
/// Khám phá gọi `ref.invalidate` để tải lại.
@Riverpod(keepAlive: true)
Future<Catalog> catalog(Ref ref) => ref.watch(catalogRepositoryProvider).load();
