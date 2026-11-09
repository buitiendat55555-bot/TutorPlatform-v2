// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/core/format/money_converter.dart';

part 'withdrawal.freezed.dart';
part 'withdrawal.g.dart';

@JsonEnum(fieldRename: FieldRename.pascal)
enum WithdrawalStatus { requested, paid, rejected, cancelled, unknown }

/// `WithdrawalDto`: yêu cầu rút tiền (số tài khoản đã che từ server).
@freezed
abstract class Withdrawal with _$Withdrawal {
  const factory Withdrawal({
    required String id,
    @MoneyConverter() required int amount,
    required String bankName,
    required String maskedBankAccount,
    required String accountHolder,
    @JsonKey(unknownEnumValue: WithdrawalStatus.unknown)
    required WithdrawalStatus status,
    required DateTime createdAt,
    String? rejectionReason,
    String? payoutReference,
    DateTime? processedAt,
  }) = _Withdrawal;

  factory Withdrawal.fromJson(Map<String, Object?> json) =>
      _$WithdrawalFromJson(json);
}
