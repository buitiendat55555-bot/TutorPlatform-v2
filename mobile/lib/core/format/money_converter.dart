import 'package:json_annotation/json_annotation.dart';
import 'package:tutorplatform/core/format/money.dart';

/// Số tiền JSON (số nguyên, `1250000.0` hoặc chuỗi) ⇄ `int` VND (quy tắc 7).
class MoneyConverter implements JsonConverter<int, Object?> {
  const new();

  @override
  int fromJson(Object? json) => parseVnd(json);

  @override
  Object? toJson(int object) => object;
}

/// Như [MoneyConverter] nhưng cho phép thiếu/null (trường mới của API).
class NullableMoneyConverter implements JsonConverter<int?, Object?> {
  const new();

  @override
  int? fromJson(Object? json) => json == null ? null : parseVnd(json);

  @override
  Object? toJson(int? object) => object;
}
