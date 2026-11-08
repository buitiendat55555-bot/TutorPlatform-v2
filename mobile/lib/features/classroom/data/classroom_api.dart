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
}

final classroomRepositoryProvider = Provider<ClassroomRepository>(
  (ref) => ClassroomApi(ref.watch(apiDioProvider)),
);
