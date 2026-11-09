// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'wallet_transaction.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_WalletTransaction _$WalletTransactionFromJson(Map<String, dynamic> json) =>
    _WalletTransaction(
      id: json['id'] as String,
      journalType: $enumDecode(
        _$JournalTypeEnumMap,
        json['journalType'],
        unknownValue: JournalType.unknown,
      ),
      account: $enumDecode(
        _$LedgerAccountEnumMap,
        json['account'],
        unknownValue: LedgerAccount.unknown,
      ),
      amount: const MoneyConverter().fromJson(json['amount']),
      balanceAfter: const MoneyConverter().fromJson(json['balanceAfter']),
      description: json['description'] as String,
      createdAt: DateTime.parse(json['createdAt'] as String),
      journalId: json['journalId'] as String?,
      bookingId: json['bookingId'] as String?,
      withdrawalId: json['withdrawalId'] as String?,
    );

Map<String, dynamic> _$WalletTransactionToJson(_WalletTransaction instance) =>
    <String, dynamic>{
      'id': instance.id,
      'journalType': _$JournalTypeEnumMap[instance.journalType]!,
      'account': _$LedgerAccountEnumMap[instance.account]!,
      'amount': const MoneyConverter().toJson(instance.amount),
      'balanceAfter': const MoneyConverter().toJson(instance.balanceAfter),
      'description': instance.description,
      'createdAt': instance.createdAt.toIso8601String(),
      'journalId': instance.journalId,
      'bookingId': instance.bookingId,
      'withdrawalId': instance.withdrawalId,
    };

const _$JournalTypeEnumMap = {
  JournalType.deposit: 'Deposit',
  JournalType.depositToWallet: 'DepositToWallet',
  JournalType.walletPayment: 'WalletPayment',
  JournalType.refund: 'Refund',
  JournalType.release: 'Release',
  JournalType.withdrawalRequest: 'WithdrawalRequest',
  JournalType.withdrawalPaid: 'WithdrawalPaid',
  JournalType.withdrawalReturned: 'WithdrawalReturned',
  JournalType.unknown: 'Unknown',
};

const _$LedgerAccountEnumMap = {
  LedgerAccount.available: 'Available',
  LedgerAccount.escrow: 'Escrow',
  LedgerAccount.withdrawalHold: 'WithdrawalHold',
  LedgerAccount.platformRevenue: 'PlatformRevenue',
  LedgerAccount.gatewayClearing: 'GatewayClearing',
  LedgerAccount.payoutClearing: 'PayoutClearing',
  LedgerAccount.unknown: 'Unknown',
};
