// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/core/format/money_converter.dart';

part 'wallet_transaction.freezed.dart';
part 'wallet_transaction.g.dart';

/// `JournalType`; giá trị lạ rơi về [unknown].
@JsonEnum(fieldRename: FieldRename.pascal)
enum JournalType {
  deposit,
  depositToWallet,
  walletPayment,
  refund,
  release,
  withdrawalRequest,
  withdrawalPaid,
  withdrawalReturned,
  unknown,
}

/// `LedgerAccountType`.
@JsonEnum(fieldRename: FieldRename.pascal)
enum LedgerAccount {
  available,
  escrow,
  withdrawalHold,
  platformRevenue,
  gatewayClearing,
  payoutClearing,
  unknown,
}

/// `WalletTransactionDto`: một bút toán trên ví (số âm = trừ).
@freezed
abstract class WalletTransaction with _$WalletTransaction {
  const factory WalletTransaction({
    required String id,
    @JsonKey(unknownEnumValue: JournalType.unknown)
    required JournalType journalType,
    @JsonKey(unknownEnumValue: LedgerAccount.unknown)
    required LedgerAccount account,
    @MoneyConverter() required int amount,
    @MoneyConverter() required int balanceAfter,
    required String description,
    required DateTime createdAt,
    String? journalId,
    String? bookingId,
    String? withdrawalId,
  }) = _WalletTransaction;

  factory WalletTransaction.fromJson(Map<String, Object?> json) =>
      _$WalletTransactionFromJson(json);
}
