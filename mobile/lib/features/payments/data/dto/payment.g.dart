// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'payment.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_Payment _$PaymentFromJson(Map<String, dynamic> json) => _Payment(
  txnRef: json['txnRef'] as String,
  bookingId: json['bookingId'] as String,
  amount: const MoneyConverter().fromJson(json['amount']),
  status: $enumDecode(
    _$PaymentStatusEnumMap,
    json['status'],
    unknownValue: PaymentStatus.unknown,
  ),
  createdAt: DateTime.parse(json['createdAt'] as String),
  expiresAt: DateTime.parse(json['expiresAt'] as String),
  tutorId: json['tutorId'] as String?,
  provider: json['provider'] as String?,
  responseCode: json['responseCode'] as String?,
  processedAt: json['processedAt'] == null
      ? null
      : DateTime.parse(json['processedAt'] as String),
  outcome: $enumDecodeNullable(
    _$PaymentOutcomeEnumMap,
    json['outcome'],
    unknownValue: PaymentOutcome.unknown,
  ),
  bookingStatus: json['bookingStatus'] as String?,
  discountAmount: json['discountAmount'] == null
      ? 0
      : const MoneyConverter().fromJson(json['discountAmount']),
  couponCode: json['couponCode'] as String?,
);

Map<String, dynamic> _$PaymentToJson(_Payment instance) => <String, dynamic>{
  'txnRef': instance.txnRef,
  'bookingId': instance.bookingId,
  'amount': const MoneyConverter().toJson(instance.amount),
  'status': _$PaymentStatusEnumMap[instance.status]!,
  'createdAt': instance.createdAt.toIso8601String(),
  'expiresAt': instance.expiresAt.toIso8601String(),
  'tutorId': instance.tutorId,
  'provider': instance.provider,
  'responseCode': instance.responseCode,
  'processedAt': instance.processedAt?.toIso8601String(),
  'outcome': _$PaymentOutcomeEnumMap[instance.outcome],
  'bookingStatus': instance.bookingStatus,
  'discountAmount': const MoneyConverter().toJson(instance.discountAmount),
  'couponCode': instance.couponCode,
};

const _$PaymentStatusEnumMap = {
  PaymentStatus.pending: 'Pending',
  PaymentStatus.succeeded: 'Succeeded',
  PaymentStatus.failed: 'Failed',
  PaymentStatus.unknown: 'Unknown',
};

const _$PaymentOutcomeEnumMap = {
  PaymentOutcome.bookingPaid: 'BookingPaid',
  PaymentOutcome.creditedToWallet: 'CreditedToWallet',
  PaymentOutcome.unknown: 'Unknown',
};

_PaymentUrl _$PaymentUrlFromJson(Map<String, dynamic> json) => _PaymentUrl(
  paymentUrl: json['paymentUrl'] as String,
  txnRef: json['txnRef'] as String,
  expiresAt: DateTime.parse(json['expiresAt'] as String),
);

Map<String, dynamic> _$PaymentUrlToJson(_PaymentUrl instance) =>
    <String, dynamic>{
      'paymentUrl': instance.paymentUrl,
      'txnRef': instance.txnRef,
      'expiresAt': instance.expiresAt.toIso8601String(),
    };
