import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/tutor_home/data/dto/my_tutor_profile.dart';
import 'package:tutorplatform/features/tutor_home/data/dto/withdrawal.dart';
import 'package:tutorplatform/features/tutor_home/domain/tutor_repository.dart';

part 'tutor_api.g.dart';

/// `/api/tutors/me/profile` (đọc) và `/api/withdrawals*`.
class TutorApi implements TutorRepository {
  new(this._dio);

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

  static Withdrawal _withdrawal(Object? data) =>
      Withdrawal.fromJson((data! as Map).cast<String, Object?>());

  @override
  Future<MyTutorProfile?> myProfile() async {
    try {
      final r = await _dio.get<Object?>('/api/tutors/me/profile');
      return MyTutorProfile.fromJson((r.data! as Map).cast<String, Object?>());
    } on DioException catch (e) {
      final error = AppException.from(e);
      if (error.status == 404) return null;
      throw error;
    }
  }

  @override
  Future<PagedResult<Withdrawal>> withdrawals({
    required int page,
    required int pageSize,
  }) => _call(
    () => _dio.get<Object?>(
      '/api/withdrawals',
      queryParameters: {'page': page, 'pageSize': pageSize},
    ),
    (data) => PagedResult.fromJson(data, Withdrawal.fromJson),
  );

  @override
  Future<Withdrawal> createWithdrawal({
    required int amount,
    required String bankName,
    required String bankAccount,
    required String accountHolder,
  }) => _call(
    () => _dio.post<Object?>(
      '/api/withdrawals',
      data: {
        'amount': amount,
        'bankName': bankName,
        'bankAccount': bankAccount,
        'accountHolder': accountHolder,
      },
    ),
    _withdrawal,
  );

  @override
  Future<Withdrawal> cancelWithdrawal(String id) => _call(
    () => _dio.post<Object?>('/api/withdrawals/$id/cancel'),
    _withdrawal,
  );
}

@Riverpod(keepAlive: true)
TutorRepository tutorRepository(Ref ref) => TutorApi(ref.watch(apiDioProvider));

/// Hồ sơ gia sư của tôi (chỉ đọc); `null` = chưa tạo.
@riverpod
Future<MyTutorProfile?> myTutorProfile(Ref ref) {
  ref.watch(currentUserIdProvider); // dữ liệu theo người dùng
  return ref.watch(tutorRepositoryProvider).myProfile();
}
