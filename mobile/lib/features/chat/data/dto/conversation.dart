// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/features/chat/data/dto/message.dart';

part 'conversation.freezed.dart';
part 'conversation.g.dart';

@freezed
abstract class ConversationCounterpart with _$ConversationCounterpart {
  const factory ConversationCounterpart({
    required String id,
    required String fullName,
    String? role,
    String? tutorProfileId,

    /// Đường dẫn tương đối tới ảnh đại diện (cần token); null khi chưa có.
    String? avatarUrl,
  }) = _ConversationCounterpart;

  factory ConversationCounterpart.fromJson(Map<String, Object?> json) =>
      _$ConversationCounterpartFromJson(json);
}

@freezed
abstract class LastMessage with _$LastMessage {
  const factory LastMessage({
    required String id,
    required String senderId,
    @JsonKey(unknownEnumValue: MessageType.unknown) required MessageType type,
    required DateTime sentAt,
    String? preview,
  }) = _LastMessage;

  factory LastMessage.fromJson(Map<String, Object?> json) =>
      _$LastMessageFromJson(json);
}

/// `ConversationDto`.
@freezed
abstract class Conversation with _$Conversation {
  const factory Conversation({
    required String id,
    required ConversationCounterpart counterpart,
    required DateTime createdAt,
    LastMessage? lastMessage,
    @Default(0) int unreadCount,
    DateTime? lastMessageAt,
  }) = _Conversation;

  factory Conversation.fromJson(Map<String, Object?> json) =>
      _$ConversationFromJson(json);
}
