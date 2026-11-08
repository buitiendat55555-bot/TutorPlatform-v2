// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'message.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_ChatAttachment _$ChatAttachmentFromJson(Map<String, dynamic> json) =>
    _ChatAttachment(
      id: json['id'] as String,
      fileName: json['fileName'] as String,
      contentType: json['contentType'] as String,
      sizeBytes: (json['sizeBytes'] as num).toInt(),
      isImage: json['isImage'] as bool? ?? false,
    );

Map<String, dynamic> _$ChatAttachmentToJson(_ChatAttachment instance) =>
    <String, dynamic>{
      'id': instance.id,
      'fileName': instance.fileName,
      'contentType': instance.contentType,
      'sizeBytes': instance.sizeBytes,
      'isImage': instance.isImage,
    };

_ChatMessage _$ChatMessageFromJson(Map<String, dynamic> json) => _ChatMessage(
  id: json['id'] as String,
  conversationId: json['conversationId'] as String,
  senderId: json['senderId'] as String,
  type: $enumDecode(
    _$MessageTypeEnumMap,
    json['type'],
    unknownValue: MessageType.unknown,
  ),
  sentAt: DateTime.parse(json['sentAt'] as String),
  content: json['content'] as String?,
  attachment: json['attachment'] == null
      ? null
      : ChatAttachment.fromJson(json['attachment'] as Map<String, dynamic>),
  clientMessageId: json['clientMessageId'] as String?,
);

Map<String, dynamic> _$ChatMessageToJson(_ChatMessage instance) =>
    <String, dynamic>{
      'id': instance.id,
      'conversationId': instance.conversationId,
      'senderId': instance.senderId,
      'type': _$MessageTypeEnumMap[instance.type]!,
      'sentAt': instance.sentAt.toIso8601String(),
      'content': instance.content,
      'attachment': instance.attachment,
      'clientMessageId': instance.clientMessageId,
    };

const _$MessageTypeEnumMap = {
  MessageType.text: 'Text',
  MessageType.image: 'Image',
  MessageType.file: 'File',
  MessageType.unknown: 'Unknown',
};

_MessagePage _$MessagePageFromJson(Map<String, dynamic> json) => _MessagePage(
  items: (json['items'] as List<dynamic>)
      .map((e) => ChatMessage.fromJson(e as Map<String, dynamic>))
      .toList(),
  hasMore: json['hasMore'] as bool? ?? false,
  nextBefore: json['nextBefore'] as String?,
);

Map<String, dynamic> _$MessagePageToJson(_MessagePage instance) =>
    <String, dynamic>{
      'items': instance.items,
      'hasMore': instance.hasMore,
      'nextBefore': instance.nextBefore,
    };
