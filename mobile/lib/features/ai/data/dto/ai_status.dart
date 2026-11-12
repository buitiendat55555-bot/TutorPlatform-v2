// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'ai_status.freezed.dart';
part 'ai_status.g.dart';

/// Hạn mức còn lại hôm nay (`AiQuotaDto`).
@freezed
abstract class AiQuota with _$AiQuota {
  const factory AiQuota({
    @Default(0) int chatLimit,
    @Default(0) int chatRemaining,
    @Default(0) int generateLimit,
    @Default(0) int generateRemaining,
    @Default(0) int transcribeLimit,
    @Default(0) int transcribeRemaining,
    @Default(0) int outputTokenLimit,
    @Default(0) int outputTokensRemaining,
    DateTime? resetsAt,
  }) = _AiQuota;

  factory AiQuota.fromJson(Map<String, Object?> json) =>
      _$AiQuotaFromJson(json);
}

/// `GET /api/ai/status` (`AiStatusDto`).
@freezed
abstract class AiStatus with _$AiStatus {
  const factory AiStatus({
    @Default(false) bool available,
    @Default(true) bool enabled,
    @Default(false) bool chat,
    @Default(false) bool embeddings,
    @Default(false) bool speech,
    @Default('') String model,
    @Default(true) bool local,
    @Default(AiQuota()) AiQuota quota,
  }) = _AiStatus;

  factory AiStatus.fromJson(Map<String, Object?> json) =>
      _$AiStatusFromJson(json);
}
