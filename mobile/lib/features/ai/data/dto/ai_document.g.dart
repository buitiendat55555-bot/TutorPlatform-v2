// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'ai_document.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_LearningDocument _$LearningDocumentFromJson(Map<String, dynamic> json) =>
    _LearningDocument(
      id: json['id'] as String,
      title: json['title'] as String,
      kind: $enumDecode(
        _$DocumentKindEnumMap,
        json['kind'],
        unknownValue: DocumentKind.unknown,
      ),
      status: $enumDecode(
        _$DocumentStatusEnumMap,
        json['status'],
        unknownValue: DocumentStatus.unknown,
      ),
      errorCode: json['errorCode'] as String?,
      fileName: json['fileName'] as String?,
      sizeBytes: (json['sizeBytes'] as num?)?.toInt() ?? 0,
      pageCount: (json['pageCount'] as num?)?.toInt() ?? 0,
      chunkCount: (json['chunkCount'] as num?)?.toInt() ?? 0,
      bookingId: json['bookingId'] as String?,
      isMine: json['isMine'] as bool? ?? false,
      canDelete: json['canDelete'] as bool? ?? false,
      createdAt: json['createdAt'] == null
          ? null
          : DateTime.parse(json['createdAt'] as String),
      processedAt: json['processedAt'] == null
          ? null
          : DateTime.parse(json['processedAt'] as String),
    );

Map<String, dynamic> _$LearningDocumentToJson(_LearningDocument instance) =>
    <String, dynamic>{
      'id': instance.id,
      'title': instance.title,
      'kind': _$DocumentKindEnumMap[instance.kind]!,
      'status': _$DocumentStatusEnumMap[instance.status]!,
      'errorCode': instance.errorCode,
      'fileName': instance.fileName,
      'sizeBytes': instance.sizeBytes,
      'pageCount': instance.pageCount,
      'chunkCount': instance.chunkCount,
      'bookingId': instance.bookingId,
      'isMine': instance.isMine,
      'canDelete': instance.canDelete,
      'createdAt': instance.createdAt?.toIso8601String(),
      'processedAt': instance.processedAt?.toIso8601String(),
    };

const _$DocumentKindEnumMap = {
  DocumentKind.pdf: 'Pdf',
  DocumentKind.docx: 'Docx',
  DocumentKind.note: 'Note',
  DocumentKind.unknown: 'Unknown',
};

const _$DocumentStatusEnumMap = {
  DocumentStatus.pending: 'Pending',
  DocumentStatus.processing: 'Processing',
  DocumentStatus.ready: 'Ready',
  DocumentStatus.failed: 'Failed',
  DocumentStatus.unknown: 'Unknown',
};

_DocumentChunk _$DocumentChunkFromJson(Map<String, dynamic> json) =>
    _DocumentChunk(
      id: json['id'] as String,
      documentId: json['documentId'] as String,
      documentTitle: json['documentTitle'] as String,
      content: json['content'] as String,
      ordinal: (json['ordinal'] as num?)?.toInt() ?? 0,
      page: (json['page'] as num?)?.toInt(),
      section: json['section'] as String?,
    );

Map<String, dynamic> _$DocumentChunkToJson(_DocumentChunk instance) =>
    <String, dynamic>{
      'id': instance.id,
      'documentId': instance.documentId,
      'documentTitle': instance.documentTitle,
      'content': instance.content,
      'ordinal': instance.ordinal,
      'page': instance.page,
      'section': instance.section,
    };
