import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_repository.dart';

/// `/api/classroom/*`.
class ClassroomApi implements ClassroomRepository {
  new(this._dio);

  final Dio _dio;

  @override
  Future<ClassroomSessionInfo> session(String sessionId) async {
    try {
      final res = await _dio.get<Object?>('/api/classroom/sessions/$sessionId');
      return ClassroomSessionInfo.fromJson(
        (res.data! as Map).cast<String, Object?>(),
      );
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<Object?> startLiveQuiz(String sessionId) async {
    try {
      final res = await _dio.post<Object?>(
        '/api/classroom/sessions/$sessionId/live-quiz',
        // AI cục bộ soạn câu hỏi có thể mất vài chục giây.
        options: Options(receiveTimeout: const Duration(seconds: 150)),
      );
      return res.data;
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  String _invitePath(String sessionId) =>
      '/api/classroom/sessions/$sessionId/guest-invite';

  @override
  Future<GuestInvite> createGuestInvite(String sessionId) async {
    try {
      final res = await _dio.post<Object?>(
        _invitePath(sessionId),
        data: const <String, Object?>{},
      );
      return GuestInvite.fromJson((res.data! as Map).cast<String, Object?>());
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<GuestInvite?> guestInvite(String sessionId) async {
    try {
      final res = await _dio.get<Object?>(_invitePath(sessionId));
      final data = res.data;
      return data is Map
          ? GuestInvite.fromJson(data.cast<String, Object?>())
          : null;
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<void> revokeGuestInvite(String sessionId) async {
    try {
      await _dio.delete<Object?>(_invitePath(sessionId));
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }
}

final classroomRepositoryProvider = Provider<ClassroomRepository>(
  (ref) => ClassroomApi(ref.watch(apiDioProvider)),
);
