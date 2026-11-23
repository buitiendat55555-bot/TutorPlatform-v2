// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'booking_summary.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_BookingSummary _$BookingSummaryFromJson(Map<String, dynamic> json) =>
    _BookingSummary(
      id: json['id'] as String,
      type: $enumDecode(
        _$BookingTypeEnumMap,
        json['type'],
        unknownValue: BookingType.unknown,
      ),
      mode: $enumDecode(
        _$BookingModeEnumMap,
        json['mode'],
        unknownValue: BookingMode.unknown,
      ),
      status: $enumDecode(
        _$BookingStatusEnumMap,
        json['status'],
        unknownValue: BookingStatus.unknown,
      ),
      counterpartName: json['counterpartName'] as String,
      subjectName: json['subjectName'] as String,
      gradeLevelName: json['gradeLevelName'] as String,
      totalAmount: const MoneyConverter().fromJson(json['totalAmount']),
      createdAt: DateTime.parse(json['createdAt'] as String),
      nextSessionStartsAt: json['nextSessionStartsAt'] == null
          ? null
          : DateTime.parse(json['nextSessionStartsAt'] as String),
      sessionCount: (json['sessionCount'] as num?)?.toInt() ?? 0,
      hasReview: json['hasReview'] as bool? ?? false,
      nextSessionId: json['nextSessionId'] as String?,
      nextSessionEndsAt: json['nextSessionEndsAt'] == null
          ? null
          : DateTime.parse(json['nextSessionEndsAt'] as String),
      paymentExpiresAt: json['paymentExpiresAt'] == null
          ? null
          : DateTime.parse(json['paymentExpiresAt'] as String),
      cancellableUntil: json['cancellableUntil'] == null
          ? null
          : DateTime.parse(json['cancellableUntil'] as String),
      counterpartAvatarUrl: json['counterpartAvatarUrl'] as String?,
      discountAmount: json['discountAmount'] == null
          ? 0
          : const MoneyConverter().fromJson(json['discountAmount']),
      couponCode: json['couponCode'] as String?,
      payableAmountRaw: const NullableMoneyConverter().fromJson(
        json['payableAmount'],
      ),
    );

Map<String, dynamic> _$BookingSummaryToJson(_BookingSummary instance) =>
    <String, dynamic>{
      'id': instance.id,
      'type': _$BookingTypeEnumMap[instance.type]!,
      'mode': _$BookingModeEnumMap[instance.mode]!,
      'status': _$BookingStatusEnumMap[instance.status]!,
      'counterpartName': instance.counterpartName,
      'subjectName': instance.subjectName,
      'gradeLevelName': instance.gradeLevelName,
      'totalAmount': const MoneyConverter().toJson(instance.totalAmount),
      'createdAt': instance.createdAt.toIso8601String(),
      'nextSessionStartsAt': instance.nextSessionStartsAt?.toIso8601String(),
      'sessionCount': instance.sessionCount,
      'hasReview': instance.hasReview,
      'nextSessionId': instance.nextSessionId,
      'nextSessionEndsAt': instance.nextSessionEndsAt?.toIso8601String(),
      'paymentExpiresAt': instance.paymentExpiresAt?.toIso8601String(),
      'cancellableUntil': instance.cancellableUntil?.toIso8601String(),
      'counterpartAvatarUrl': instance.counterpartAvatarUrl,
      'discountAmount': const MoneyConverter().toJson(instance.discountAmount),
      'couponCode': instance.couponCode,
      'payableAmount': const NullableMoneyConverter().toJson(
        instance.payableAmountRaw,
      ),
    };

const _$BookingTypeEnumMap = {
  BookingType.single: 'Single',
  BookingType.recurring: 'Recurring',
  BookingType.unknown: 'Unknown',
};

const _$BookingModeEnumMap = {
  BookingMode.online: 'Online',
  BookingMode.offline: 'Offline',
  BookingMode.unknown: 'Unknown',
};

const _$BookingStatusEnumMap = {
  BookingStatus.pending: 'Pending',
  BookingStatus.confirmed: 'Confirmed',
  BookingStatus.rejected: 'Rejected',
  BookingStatus.cancelled: 'Cancelled',
  BookingStatus.completed: 'Completed',
  BookingStatus.expired: 'Expired',
  BookingStatus.awaitingPayment: 'AwaitingPayment',
  BookingStatus.unknown: 'Unknown',
};
