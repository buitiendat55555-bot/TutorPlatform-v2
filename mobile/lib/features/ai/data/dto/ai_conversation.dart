// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'ai_conversation.freezed.dart';
part 'ai_conversation.g.dart';

@JsonEnum(fieldRename: FieldRename.pascal)
enum AiMessageRole { user, assistant, system, unknown }

@JsonEnum(fieldRename: FieldRename.pascal)
enum AiMessageStatus {
  completed,
  cancelled,
  timedOut,
  failed,
  moderated,
  unknown,
}

@JsonEnum(fieldRename: FieldRename.pascal)
enum AiWireMode { hint, explain, answer, unknown }

/// Cuộc trò chuyện với trợ giảng (`AiConversationDto`).
@freezed
abstract class AiConversation with _$AiConversation {
  const factory AiConversation({
    required String id,
    required String title,
    required DateTime lastMessageAt,
    String? subjectId,
    String? bookingId,
    @Default(0) int messageCount,
    DateTime? createdAt,
  }) = _AiConversation;

  factory AiConversation.fromJson(Map<String, Object?> json) =>
      _$AiConversationFromJson(json);
}

/// Trích dẫn lưu cùng tin trả lời (`AiMessageCitationDto`, không có snippet).
@freezed
abstract class AiStoredCitation with _$AiStoredCitation {
  const factory AiStoredCitation({
    required int index,
    required String documentId,
    required String chunkId,
    required String title,
    int? page,
  }) = _AiStoredCitation;

  factory AiStoredCitation.fromJson(Map<String, Object?> json) =>
      _$AiStoredCitationFromJson(json);
}

/// Một tin trong lịch sử (`AiMessageDto`).
@freezed
abstract class AiMessage with _$AiMessage {
  const factory AiMessage({
    required String id,
    @JsonKey(unknownEnumValue: AiMessageRole.unknown)
    required AiMessageRole role,
    required String content,
    @JsonKey(unknownEnumValue: AiMessageStatus.unknown)
    required AiMessageStatus status,
    @JsonKey(unknownEnumValue: AiWireMode.unknown)
    @Default(AiWireMode.hint)
    AiWireMode mode,
    @Default(<AiStoredCitation>[]) List<AiStoredCitation> citations,
    String? promptVersion,
    String? model,
    int? ttftMs,
    DateTime? createdAt,
  }) = _AiMessage;

  factory AiMessage.fromJson(Map<String, Object?> json) =>
      _$AiMessageFromJson(json);
}

/// Trang lịch sử theo con trỏ: mới nhất trước (`AiMessagePageDto`).
@freezed
abstract class AiMessagePage with _$AiMessagePage {
  const factory AiMessagePage({
    required List<AiMessage> items,
    String? nextBefore,
  }) = _AiMessagePage;

  factory AiMessagePage.fromJson(Map<String, Object?> json) =>
      _$AiMessagePageFromJson(json);
}
