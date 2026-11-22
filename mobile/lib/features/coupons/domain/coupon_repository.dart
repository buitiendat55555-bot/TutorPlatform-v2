import 'package:tutorplatform/features/coupons/data/dto/coupon_check.dart';

abstract class CouponRepository {
  /// Kiểm tra mã với tổng tiền [amount] (VND); không giữ lượt dùng.
  Future<CouponCheck> validate(String code, {int? amount});
}
