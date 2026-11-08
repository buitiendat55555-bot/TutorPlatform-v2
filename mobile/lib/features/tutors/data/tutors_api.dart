import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/tutors/data/dto/busy_slot.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_detail.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_review.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_summary.dart';
import 'package:tutorplatform/features/tutors/domain/tutor_filters.dart';
import 'package:tutorplatform/features/tutors/domain/tutors_repository.dart';

part 'tutors_api.g.dart';

/// `/api/tutors*` (công khai; vẫn gắn Bearer nếu đã đăng nhập).
class TutorsApi implements TutorsRepository {
  new(this._dio);

  final Dio _dio;

  Future<T> _get<T>(
    String path,
    T Function(Object? data) parse, {
    Map<String, Object?>? query,
  }) async {
    try {
      final response = await _dio.get<Object?>(path, queryParameters: query);
      return parse(response.data);
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<PagedResult<TutorSummary>> search(
    TutorFilters filters, {
    required int page,
    required int pageSize,
  }) => _get(
    '/api/tutors',
    (data) => PagedResult.fromJson(data, TutorSummary.fromJson),
    query: filters.toQuery(page: page, pageSize: pageSize),
  );

  @override
  Future<TutorDetail> detail(String id) => _get(
    '/api/tutors/$id',
    (data) => TutorDetail.fromJson((data! as Map).cast<String, Object?>()),
  );

  @override
  Future<PagedResult<TutorReview>> reviews(
    String id, {
    required int page,
    required int pageSize,
  }) => _get(
    '/api/tutors/$id/reviews',
    (data) => PagedResult.fromJson(data, TutorReview.fromJson),
    query: {'page': page, 'pageSize': pageSize},
  );

  @override
  Future<List<BusySlot>> busy(String id, DateTime from, DateTime to) => _get(
    '/api/tutors/$id/busy',
    (data) => [
      for (final e in data! as List<Object?>)
        BusySlot.fromJson((e! as Map).cast<String, Object?>()),
    ],
    query: {
      'from': from.toUtc().toIso8601String(),
      'to': to.toUtc().toIso8601String(),
    },
  );
}

@Riverpod(keepAlive: true)
TutorsRepository tutorsRepository(Ref ref) =>
    TutorsApi(ref.watch(apiDioProvider));

/// Hồ sơ công khai của gia sư.
@riverpod
Future<TutorDetail> tutorDetail(Ref ref, String id) =>
    ref.watch(tutorsRepositoryProvider).detail(id);

/// Khung bận của gia sư trong tuần bắt đầu từ [weekStart] (UTC).
@riverpod
Future<List<BusySlot>> tutorBusy(Ref ref, String id, DateTime weekStart) => ref
    .watch(tutorsRepositoryProvider)
    .busy(id, weekStart, weekStart.add(const Duration(days: 7)));
