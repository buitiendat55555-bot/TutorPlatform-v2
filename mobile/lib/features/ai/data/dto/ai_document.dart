// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'ai_document.freezed.dart';
part 'ai_document.g.dart';

@JsonEnum(fieldRename: FieldRename.pascal)
enum DocumentKind { pdf, docx, note, unknown }

@JsonEnum(fieldRename: FieldRename.pascal)
enum DocumentStatus { pending, processing, ready, failed, unknown }

/// Tài liệu học (nguồn RAG), `LearningDocumentDto`.
@freezed
abstract class LearningDocument with _$LearningDocument {
  const factory LearningDocument({
    required String id,
    required String title,
    @JsonKey(unknownEnumValue: DocumentKind.unknown) required DocumentKind kind,
    @JsonKey(unknownEnumValue: DocumentStatus.unknown)
    required DocumentStatus status,
    String? errorCode,
    String? fileName,
    @Default(0) int sizeBytes,
    @Default(0) int pageCount,
    @Default(0) int chunkCount,
    String? bookingId,
    @Default(false) bool isMine,
    @Default(false) bool canDelete,
    DateTime? createdAt,
    DateTime? processedAt,
  }) = _LearningDocument;

  factory LearningDocument.fromJson(Map<String, Object?> json) =>
      _$LearningDocumentFromJson(json);
}

/// Một đoạn tài liệu (mở từ trích dẫn), `DocumentChunkDto`.
@freezed
abstract class DocumentChunk with _$DocumentChunk {
  const factory DocumentChunk({
    required String id,
    required String documentId,
    required String documentTitle,
    required String content,
    @Default(0) int ordinal,
    int? page,
    String? section,
  }) = _DocumentChunk;

  factory DocumentChunk.fromJson(Map<String, Object?> json) =>
      _$DocumentChunkFromJson(json);
}
