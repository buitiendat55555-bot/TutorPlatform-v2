import 'package:flutter/widgets.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/features/ai/application/ai_thread_controller.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';

/// Mở trích dẫn `[n]` thẳng tới đúng đoạn trong trình xem tài liệu. Kèm mọi
/// đoạn của cùng tài liệu từng được trích dẫn trong cuộc trò chuyện, để
/// PDF/DOCX (chưa có API đọc toàn văn) vẫn có nội dung xung quanh.
Future<void> openCitation(
  BuildContext context,
  ThreadState state,
  AiCitation citation,
) {
  final ids = <String>{
    for (final e in state.entries)
      for (final c in e.citations)
        if (c.documentId == citation.documentId) c.chunkId,
  }.toList();
  return context.push<void>(
    AppRoutes.aiDocumentViewer(
      citation.documentId,
      chunkIds: ids,
      focusChunkId: citation.chunkId,
    ),
  );
}
