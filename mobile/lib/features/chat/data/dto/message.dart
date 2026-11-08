// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'message.freezed.dart';
part 'message.g.dart';

@JsonEnum(fieldRename: FieldRename.pascal)
enum MessageType { text, image, file, unknown }

/// `ChatAttachmentDto`.
@freezed
abstract class ChatAttachment with _$ChatAttachment {
  const factory ChatAttachment({
    required String id,
    required String fileName,
    required String contentType,
    required int sizeBytes,
    @Default(false) bool isImage,
  }) = _ChatAttachment;

  factory ChatAttachment.fromJson(Map<String, Object?> json) =>
      _$ChatAttachmentFromJson(json);
}

/// `MessageDto`. [content] là văn bản thuần: không bao giờ render như HTML.
@freezed
abstract class ChatMessage with _$ChatMessage {
  const factory ChatMessage({
    required String id,
    required String conversationId,
    required String senderId,
    @JsonKey(unknownEnumValue: MessageType.unknown) required MessageType type,
    required DateTime sentAt,
    String? content,
    ChatAttachment? attachment,
    String? clientMessageId,
  }) = _ChatMessage;

  factory ChatMessage.fromJson(Map<String, Object?> json) =>
      _$ChatMessageFromJson(json);
}

/// `MessagePageDto`: phân trang theo con trỏ `before`.
@freezed
abstract class MessagePage with _$MessagePage {
  const factory MessagePage({
    required List<ChatMessage> items,
    @Default(false) bool hasMore,
    String? nextBefore,
  }) = _MessagePage;

  factory MessagePage.fromJson(Map<String, Object?> json) =>
      _$MessagePageFromJson(json);
}
