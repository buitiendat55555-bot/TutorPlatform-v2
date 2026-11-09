// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'ai_conversation.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_AiConversation _$AiConversationFromJson(Map<String, dynamic> json) =>
    _AiConversation(
      id: json['id'] as String,
      title: json['title'] as String,
      lastMessageAt: DateTime.parse(json['lastMessageAt'] as String),
      subjectId: json['subjectId'] as String?,
      bookingId: json['bookingId'] as String?,
      messageCount: (json['messageCount'] as num?)?.toInt() ?? 0,
      createdAt: json['createdAt'] == null
          ? null
          : DateTime.parse(json['createdAt'] as String),
    );

Map<String, dynamic> _$AiConversationToJson(_AiConversation instance) =>
    <String, dynamic>{
      'id': instance.id,
      'title': instance.title,
      'lastMessageAt': instance.lastMessageAt.toIso8601String(),
      'subjectId': instance.subjectId,
      'bookingId': instance.bookingId,
      'messageCount': instance.messageCount,
      'createdAt': instance.createdAt?.toIso8601String(),
    };

_AiStoredCitation _$AiStoredCitationFromJson(Map<String, dynamic> json) =>
    _AiStoredCitation(
      index: (json['index'] as num).toInt(),
      documentId: json['documentId'] as String,
      chunkId: json['chunkId'] as String,
      title: json['title'] as String,
      page: (json['page'] as num?)?.toInt(),
    );

Map<String, dynamic> _$AiStoredCitationToJson(_AiStoredCitation instance) =>
    <String, dynamic>{
      'index': instance.index,
      'documentId': instance.documentId,
      'chunkId': instance.chunkId,
      'title': instance.title,
      'page': instance.page,
    };

_AiMessage _$AiMessageFromJson(Map<String, dynamic> json) => _AiMessage(
  id: json['id'] as String,
  role: $enumDecode(
    _$AiMessageRoleEnumMap,
    json['role'],
    unknownValue: AiMessageRole.unknown,
  ),
  content: json['content'] as String,
  status: $enumDecode(
    _$AiMessageStatusEnumMap,
    json['status'],
    unknownValue: AiMessageStatus.unknown,
  ),
  mode:
      $enumDecodeNullable(
        _$AiWireModeEnumMap,
        json['mode'],
        unknownValue: AiWireMode.unknown,
      ) ??
      AiWireMode.hint,
  citations:
      (json['citations'] as List<dynamic>?)
          ?.map((e) => AiStoredCitation.fromJson(e as Map<String, dynamic>))
          .toList() ??
      const <AiStoredCitation>[],
  promptVersion: json['promptVersion'] as String?,
  model: json['model'] as String?,
  ttftMs: (json['ttftMs'] as num?)?.toInt(),
  createdAt: json['createdAt'] == null
      ? null
      : DateTime.parse(json['createdAt'] as String),
);

Map<String, dynamic> _$AiMessageToJson(_AiMessage instance) =>
    <String, dynamic>{
      'id': instance.id,
      'role': _$AiMessageRoleEnumMap[instance.role]!,
      'content': instance.content,
      'status': _$AiMessageStatusEnumMap[instance.status]!,
      'mode': _$AiWireModeEnumMap[instance.mode]!,
      'citations': instance.citations,
      'promptVersion': instance.promptVersion,
      'model': instance.model,
      'ttftMs': instance.ttftMs,
      'createdAt': instance.createdAt?.toIso8601String(),
    };

const _$AiMessageRoleEnumMap = {
  AiMessageRole.user: 'User',
  AiMessageRole.assistant: 'Assistant',
  AiMessageRole.system: 'System',
  AiMessageRole.unknown: 'Unknown',
};

const _$AiMessageStatusEnumMap = {
  AiMessageStatus.completed: 'Completed',
  AiMessageStatus.cancelled: 'Cancelled',
  AiMessageStatus.timedOut: 'TimedOut',
  AiMessageStatus.failed: 'Failed',
  AiMessageStatus.moderated: 'Moderated',
  AiMessageStatus.unknown: 'Unknown',
};

const _$AiWireModeEnumMap = {
  AiWireMode.hint: 'Hint',
  AiWireMode.explain: 'Explain',
  AiWireMode.answer: 'Answer',
  AiWireMode.unknown: 'Unknown',
};

_AiMessagePage _$AiMessagePageFromJson(Map<String, dynamic> json) =>
    _AiMessagePage(
      items: (json['items'] as List<dynamic>)
          .map((e) => AiMessage.fromJson(e as Map<String, dynamic>))
          .toList(),
      nextBefore: json['nextBefore'] as String?,
    );

Map<String, dynamic> _$AiMessagePageToJson(_AiMessagePage instance) =>
    <String, dynamic>{
      'items': instance.items,
      'nextBefore': instance.nextBefore,
    };
