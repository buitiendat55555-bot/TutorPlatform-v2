import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/ai/domain/session_review.dart';

/// Bài ôn chạy nền (Đợt 8): `POST /api/ai/session-reviews/jobs` trả 202 ngay,
/// `GET .../jobs/{id}` và `GET .../jobs/latest?sessionId=` để theo dõi.
class SessionReviewApi implements SessionReviewRepository {
  const new(this._dio);

  static const _path = '/api/ai/session-reviews/jobs';

  final Dio _dio;

  SessionReviewJob _parse(Response<Object?> r) =>
      SessionReviewJob.fromJson((r.data! as Map).cast<String, Object?>());

  @override
  Future<SessionReviewJob> start(String sessionId) async {
    try {
      return _parse(
        await _dio.post<Object?>(_path, data: {'sessionId': sessionId}),
      );
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<SessionReviewJob> job(String jobId) async {
    try {
      return _parse(await _dio.get<Object?>('$_path/$jobId'));
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<SessionReviewJob?> latest(String sessionId) async {
    try {
      return _parse(
        await _dio.get<Object?>(
          '$_path/latest',
          queryParameters: {'sessionId': sessionId},
        ),
      );
    } on DioException catch (e) {
      if (e.response?.statusCode == 404) return null;
      throw AppException.from(e);
    }
  }
}

final sessionReviewRepositoryProvider = Provider<SessionReviewRepository>(
  (ref) => SessionReviewApi(ref.watch(apiDioProvider)),
);
