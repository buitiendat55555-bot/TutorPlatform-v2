import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_repository.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_rules.dart';

part 'assignments_api.g.dart';

/// `/api/assignments*` và `POST /api/bookings/{id}/assignments`.
class AssignmentsApi implements AssignmentRepository {
  const new(this._dio);

  final Dio _dio;

  Future<T> _call<T>(
    Future<Response<Object?>> Function() call,
    T Function(Object? data) parse,
  ) async {
    try {
      return parse((await call()).data);
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  static Assignment _one(Object? data) =>
      Assignment.fromJson((data! as Map).cast<String, Object?>());

  @override
  Future<PagedResult<AssignmentSummary>> list({
    required int page,
    required int pageSize,
    AssignmentStatus? status,
  }) => _call(
    () => _dio.get<Object?>(
      '/api/assignments',
      queryParameters: {
        'status': ?status == null ? null : assignmentStatusWire(status),
        'page': page,
        'pageSize': pageSize,
      },
    ),
    (data) => PagedResult.fromJson(data, AssignmentSummary.fromJson),
  );

  @override
  Future<Assignment> get(String id) =>
      _call(() => _dio.get<Object?>('/api/assignments/$id'), _one);

  @override
  Future<Assignment> create(
    String bookingId, {
    required String title,
    required String instructions,
    required DateTime dueAt,
  }) => _call(
    () => _dio.post<Object?>(
      '/api/bookings/$bookingId/assignments',
      data: {
        'title': title,
        'instructions': instructions,
        'dueAt': dueAt.toUtc().toIso8601String(),
      },
    ),
    _one,
  );

  @override
  Future<Assignment> submit(String id, {required String text}) => _call(
    () => _dio.put<Object?>(
      '/api/assignments/$id/submission',
      data: {'text': text},
    ),
    _one,
  );

  @override
  Future<Assignment> aiGrade(String id) => _call(
    () => _dio.post<Object?>(
      '/api/assignments/$id/ai-grade',
      data: const <String, Object?>{},
    ),
    _one,
  );

  @override
  Future<Assignment> grade(
    String id, {
    required double score,
    String? feedback,
  }) => _call(
    () => _dio.post<Object?>(
      '/api/assignments/$id/grade',
      data: {'score': score, 'feedback': feedback},
    ),
    _one,
  );
}

@Riverpod(keepAlive: true)
AssignmentRepository assignmentRepository(Ref ref) =>
    AssignmentsApi(ref.watch(apiDioProvider));
