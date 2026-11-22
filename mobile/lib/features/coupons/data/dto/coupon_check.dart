// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/core/format/money_converter.dart';

part 'coupon_check.freezed.dart';
part 'coupon_check.g.dart';

/// Kết quả `POST /api/coupons/validate`. Mã không dùng được vẫn là 200 với
/// `valid = false` + [reason] (`coupon.*`) + [message] tiếng Việt.
@freezed
abstract class CouponCheck with _$CouponCheck {
  const factory CouponCheck({
    required bool valid,
    @Default('') String code,
    String? kind,
    @NullableMoneyConverter() int? value,
    @NullableMoneyConverter() int? discountAmount,
    @NullableMoneyConverter() int? finalAmount,
    String? reason,
    String? message,
  }) = _CouponCheck;

  factory CouponCheck.fromJson(Map<String, Object?> json) =>
      _$CouponCheckFromJson(json);
}
