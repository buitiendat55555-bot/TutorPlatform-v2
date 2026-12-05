import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/ai/domain/session_review.dart';

/// `POST /api/ai/session-reviews` (Đợt 7): thẻ ghi nhớ + quiz từ buổi học.
class SessionReviewApi implements SessionReviewRepository {
  const new(this._dio);

  final Dio _dio;

  @override
  Future<SessionReview> create(String sessionId) async {
    try {
      final r = await _dio.post<Object?>(
        '/api/ai/session-reviews',
        data: {'sessionId': sessionId},
        // Hai lượt sinh JSON (thẻ rồi quiz) trên máy chủ của lớp: 7B mất
        // khoảng 1–3 phút; backend tự cắt theo thời hạn sinh của từng lượt.
        options: Options(receiveTimeout: const Duration(minutes: 8)),
      );
      return SessionReview.fromJson((r.data! as Map).cast<String, Object?>());
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }
}

final sessionReviewRepositoryProvider = Provider<SessionReviewRepository>(
  (ref) => SessionReviewApi(ref.watch(apiDioProvider)),
);
