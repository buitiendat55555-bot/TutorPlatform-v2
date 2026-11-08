// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'wallet_balance.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_WalletBalance _$WalletBalanceFromJson(Map<String, dynamic> json) =>
    _WalletBalance(
      available: const MoneyConverter().fromJson(json['available']),
      escrow: const MoneyConverter().fromJson(json['escrow']),
      withdrawalHold: const MoneyConverter().fromJson(json['withdrawalHold']),
    );

Map<String, dynamic> _$WalletBalanceToJson(_WalletBalance instance) =>
    <String, dynamic>{
      'available': const MoneyConverter().toJson(instance.available),
      'escrow': const MoneyConverter().toJson(instance.escrow),
      'withdrawalHold': const MoneyConverter().toJson(instance.withdrawalHold),
    };
