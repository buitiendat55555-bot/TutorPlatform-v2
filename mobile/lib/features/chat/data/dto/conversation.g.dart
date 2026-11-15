// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'conversation.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_ConversationCounterpart _$ConversationCounterpartFromJson(
  Map<String, dynamic> json,
) => _ConversationCounterpart(
  id: json['id'] as String,
  fullName: json['fullName'] as String,
  role: json['role'] as String?,
  tutorProfileId: json['tutorProfileId'] as String?,
  avatarUrl: json['avatarUrl'] as String?,
);

Map<String, dynamic> _$ConversationCounterpartToJson(
  _ConversationCounterpart instance,
) => <String, dynamic>{
  'id': instance.id,
  'fullName': instance.fullName,
  'role': instance.role,
  'tutorProfileId': instance.tutorProfileId,
  'avatarUrl': instance.avatarUrl,
};

_LastMessage _$LastMessageFromJson(Map<String, dynamic> json) => _LastMessage(
  id: json['id'] as String,
  senderId: json['senderId'] as String,
  type: $enumDecode(
    _$MessageTypeEnumMap,
    json['type'],
    unknownValue: MessageType.unknown,
  ),
  sentAt: DateTime.parse(json['sentAt'] as String),
  preview: json['preview'] as String?,
);

Map<String, dynamic> _$LastMessageToJson(_LastMessage instance) =>
    <String, dynamic>{
      'id': instance.id,
      'senderId': instance.senderId,
      'type': _$MessageTypeEnumMap[instance.type]!,
      'sentAt': instance.sentAt.toIso8601String(),
      'preview': instance.preview,
    };

const _$MessageTypeEnumMap = {
  MessageType.text: 'Text',
  MessageType.image: 'Image',
  MessageType.file: 'File',
  MessageType.unknown: 'Unknown',
};

_Conversation _$ConversationFromJson(Map<String, dynamic> json) =>
    _Conversation(
      id: json['id'] as String,
      counterpart: ConversationCounterpart.fromJson(
        json['counterpart'] as Map<String, dynamic>,
      ),
      createdAt: DateTime.parse(json['createdAt'] as String),
      lastMessage: json['lastMessage'] == null
          ? null
          : LastMessage.fromJson(json['lastMessage'] as Map<String, dynamic>),
      unreadCount: (json['unreadCount'] as num?)?.toInt() ?? 0,
      lastMessageAt: json['lastMessageAt'] == null
          ? null
          : DateTime.parse(json['lastMessageAt'] as String),
    );

Map<String, dynamic> _$ConversationToJson(_Conversation instance) =>
    <String, dynamic>{
      'id': instance.id,
      'counterpart': instance.counterpart,
      'createdAt': instance.createdAt.toIso8601String(),
      'lastMessage': instance.lastMessage,
      'unreadCount': instance.unreadCount,
      'lastMessageAt': instance.lastMessageAt?.toIso8601String(),
    };
