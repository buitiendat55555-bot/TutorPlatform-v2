import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/gamification/data/dto/gamification_me.dart';
import 'package:tutorplatform/features/gamification/domain/gamification_repository.dart';

part 'gamification_api.g.dart';

/// `GET /api/gamification/me`.
class GamificationApi implements GamificationRepository {
  const new(this._dio);

  final Dio _dio;

  @override
  Future<GamificationMe> me() async {
    try {
      final response = await _dio.get<Object?>('/api/gamification/me');
      return GamificationMe.fromJson(
        (response.data! as Map).cast<String, Object?>(),
      );
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }
}

@Riverpod(keepAlive: true)
GamificationRepository gamificationRepository(Ref ref) =>
    GamificationApi(ref.watch(apiDioProvider));

/// Thành tích của người dùng hiện tại; `ref.invalidate(gamificationMeProvider)`
/// khi có thông báo `BadgeEarned`.
@riverpod
Future<GamificationMe> gamificationMe(Ref ref) {
  ref.watch(currentUserIdProvider); // dữ liệu theo người dùng
  return ref.watch(gamificationRepositoryProvider).me();
}
