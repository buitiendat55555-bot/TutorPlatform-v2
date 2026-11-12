// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'ai_status.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_AiQuota _$AiQuotaFromJson(Map<String, dynamic> json) => _AiQuota(
  chatLimit: (json['chatLimit'] as num?)?.toInt() ?? 0,
  chatRemaining: (json['chatRemaining'] as num?)?.toInt() ?? 0,
  generateLimit: (json['generateLimit'] as num?)?.toInt() ?? 0,
  generateRemaining: (json['generateRemaining'] as num?)?.toInt() ?? 0,
  transcribeLimit: (json['transcribeLimit'] as num?)?.toInt() ?? 0,
  transcribeRemaining: (json['transcribeRemaining'] as num?)?.toInt() ?? 0,
  outputTokenLimit: (json['outputTokenLimit'] as num?)?.toInt() ?? 0,
  outputTokensRemaining: (json['outputTokensRemaining'] as num?)?.toInt() ?? 0,
  resetsAt: json['resetsAt'] == null
      ? null
      : DateTime.parse(json['resetsAt'] as String),
);

Map<String, dynamic> _$AiQuotaToJson(_AiQuota instance) => <String, dynamic>{
  'chatLimit': instance.chatLimit,
  'chatRemaining': instance.chatRemaining,
  'generateLimit': instance.generateLimit,
  'generateRemaining': instance.generateRemaining,
  'transcribeLimit': instance.transcribeLimit,
  'transcribeRemaining': instance.transcribeRemaining,
  'outputTokenLimit': instance.outputTokenLimit,
  'outputTokensRemaining': instance.outputTokensRemaining,
  'resetsAt': instance.resetsAt?.toIso8601String(),
};

_AiStatus _$AiStatusFromJson(Map<String, dynamic> json) => _AiStatus(
  available: json['available'] as bool? ?? false,
  enabled: json['enabled'] as bool? ?? true,
  chat: json['chat'] as bool? ?? false,
  embeddings: json['embeddings'] as bool? ?? false,
  speech: json['speech'] as bool? ?? false,
  model: json['model'] as String? ?? '',
  local: json['local'] as bool? ?? true,
  quota: json['quota'] == null
      ? const AiQuota()
      : AiQuota.fromJson(json['quota'] as Map<String, dynamic>),
);

Map<String, dynamic> _$AiStatusToJson(_AiStatus instance) => <String, dynamic>{
  'available': instance.available,
  'enabled': instance.enabled,
  'chat': instance.chat,
  'embeddings': instance.embeddings,
  'speech': instance.speech,
  'model': instance.model,
  'local': instance.local,
  'quota': instance.quota,
};
