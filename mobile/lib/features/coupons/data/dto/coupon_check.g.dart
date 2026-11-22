// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'coupon_check.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_CouponCheck _$CouponCheckFromJson(Map<String, dynamic> json) => _CouponCheck(
  valid: json['valid'] as bool,
  code: json['code'] as String? ?? '',
  kind: json['kind'] as String?,
  value: const NullableMoneyConverter().fromJson(json['value']),
  discountAmount: const NullableMoneyConverter().fromJson(
    json['discountAmount'],
  ),
  finalAmount: const NullableMoneyConverter().fromJson(json['finalAmount']),
  reason: json['reason'] as String?,
  message: json['message'] as String?,
);

Map<String, dynamic> _$CouponCheckToJson(
  _CouponCheck instance,
) => <String, dynamic>{
  'valid': instance.valid,
  'code': instance.code,
  'kind': instance.kind,
  'value': const NullableMoneyConverter().toJson(instance.value),
  'discountAmount': const NullableMoneyConverter().toJson(
    instance.discountAmount,
  ),
  'finalAmount': const NullableMoneyConverter().toJson(instance.finalAmount),
  'reason': instance.reason,
  'message': instance.message,
};
