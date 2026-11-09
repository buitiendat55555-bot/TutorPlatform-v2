// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/core/format/money_converter.dart';

part 'wallet_balance.freezed.dart';
part 'wallet_balance.g.dart';

/// `WalletDto`: ba số dư của ví (VND).
@freezed
abstract class WalletBalance with _$WalletBalance {
  const factory WalletBalance({
    @MoneyConverter() required int available,
    @MoneyConverter() required int escrow,
    @MoneyConverter() required int withdrawalHold,
  }) = _WalletBalance;

  factory WalletBalance.fromJson(Map<String, Object?> json) =>
      _$WalletBalanceFromJson(json);
}
