// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'withdrawal.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_Withdrawal _$WithdrawalFromJson(Map<String, dynamic> json) => _Withdrawal(
  id: json['id'] as String,
  amount: const MoneyConverter().fromJson(json['amount']),
  bankName: json['bankName'] as String,
  maskedBankAccount: json['maskedBankAccount'] as String,
  accountHolder: json['accountHolder'] as String,
  status: $enumDecode(
    _$WithdrawalStatusEnumMap,
    json['status'],
    unknownValue: WithdrawalStatus.unknown,
  ),
  createdAt: DateTime.parse(json['createdAt'] as String),
  rejectionReason: json['rejectionReason'] as String?,
  payoutReference: json['payoutReference'] as String?,
  processedAt: json['processedAt'] == null
      ? null
      : DateTime.parse(json['processedAt'] as String),
);

Map<String, dynamic> _$WithdrawalToJson(_Withdrawal instance) =>
    <String, dynamic>{
      'id': instance.id,
      'amount': const MoneyConverter().toJson(instance.amount),
      'bankName': instance.bankName,
      'maskedBankAccount': instance.maskedBankAccount,
      'accountHolder': instance.accountHolder,
      'status': _$WithdrawalStatusEnumMap[instance.status]!,
      'createdAt': instance.createdAt.toIso8601String(),
      'rejectionReason': instance.rejectionReason,
      'payoutReference': instance.payoutReference,
      'processedAt': instance.processedAt?.toIso8601String(),
    };

const _$WithdrawalStatusEnumMap = {
  WithdrawalStatus.requested: 'Requested',
  WithdrawalStatus.paid: 'Paid',
  WithdrawalStatus.rejected: 'Rejected',
  WithdrawalStatus.cancelled: 'Cancelled',
  WithdrawalStatus.unknown: 'Unknown',
};
