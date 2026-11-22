import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/coupons/data/dto/coupon_check.dart';
import 'package:tutorplatform/features/coupons/domain/coupon_repository.dart';

part 'coupons_api.g.dart';

/// `POST /api/coupons/validate` (Student; 10 lần/phút → 429).
class CouponsApi implements CouponRepository {
  new(this._dio);

  final Dio _dio;

  @override
  Future<CouponCheck> validate(String code, {int? amount}) async {
    try {
      final response = await _dio.post<Object?>(
        '/api/coupons/validate',
        data: {'code': code, 'amount': ?amount},
      );
      return CouponCheck.fromJson(
        (response.data! as Map).cast<String, Object?>(),
      );
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }
}

@Riverpod(keepAlive: true)
CouponRepository couponRepository(Ref ref) =>
    CouponsApi(ref.watch(apiDioProvider));
