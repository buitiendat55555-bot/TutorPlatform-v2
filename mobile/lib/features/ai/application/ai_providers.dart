// Provider thủ công (notifier/family); kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_conversation.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_document.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_status.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';
import 'package:tutorplatform/features/ai/domain/document_view.dart';

const int aiPageSize = 20;

/// Tình trạng trợ giảng (banner "tạm nghỉ", hạn mức, micro). Ollama tắt vẫn
/// trả 200 với `available=false`.
final aiStatusProvider = FutureProvider.autoDispose<AiStatus>((ref) {
  ref.watch(currentUserIdProvider);
  return ref.read(aiRepositoryProvider).status();
});

/// Danh sách hội thoại, mới hoạt động nhất trước.
class AiConversationsController extends PagedNotifier<AiConversation> {
  @override
  Object? keyOf(AiConversation item) => item.id;

  @override
  Future<PagedResult<AiConversation>> fetch(int page) => ref
      .read(aiRepositoryProvider)
      .conversations(page: page, pageSize: aiPageSize);

  Future<void> remove(String id) async {
    await ref.read(aiRepositoryProvider).deleteConversation(id);
    final current = state.value;
    if (current == null) return;
    state = AsyncData(
      current.copyWith(
        items: current.items.where((c) => c.id != id).toList(),
        totalCount: current.totalCount - 1,
      ),
    );
  }
}

final aiConversationsProvider =
    AsyncNotifierProvider.autoDispose<
      AiConversationsController,
      PagedState<AiConversation>
    >(AiConversationsController.new);

final aiConversationProvider = FutureProvider.autoDispose
    .family<AiConversation, String>((ref, id) {
      ref.watch(currentUserIdProvider);
      return ref.read(aiRepositoryProvider).conversation(id);
    });

/// Tài liệu của tôi / của một buổi học. Còn tài liệu đang xử lý thì tự tải lại
/// mỗi 5 giây (worker nền).
class AiDocumentsController extends PagedNotifier<LearningDocument> {
  new(this.bookingId);

  final String? bookingId;

  @override
  Object? keyOf(LearningDocument item) => item.id;

  @override
  Future<PagedState<LearningDocument>> build() async {
    final result = await super.build();
    final working = result.items.any(
      (d) =>
          d.status == DocumentStatus.pending ||
          d.status == DocumentStatus.processing,
    );
    if (working) {
      final timer = Timer(const Duration(seconds: 5), ref.invalidateSelf);
      ref.onDispose(timer.cancel);
    }
    return result;
  }

  @override
  Future<PagedResult<LearningDocument>> fetch(int page) => ref
      .read(aiRepositoryProvider)
      .documents(bookingId: bookingId, page: page, pageSize: aiPageSize);

  Future<void> remove(String id) async {
    await ref.read(aiRepositoryProvider).deleteDocument(id);
    final current = state.value;
    if (current == null) return;
    state = AsyncData(
      current.copyWith(
        items: current.items.where((d) => d.id != id).toList(),
        totalCount: current.totalCount - 1,
      ),
    );
  }
}

final aiDocumentsProvider = AsyncNotifierProvider.autoDispose
    .family<AiDocumentsController, PagedState<LearningDocument>, String?>(
      AiDocumentsController.new,
    );

class StudyItemsController extends PagedNotifier<StudyItemSummary> {
  @override
  Object? keyOf(StudyItemSummary item) => item.id;

  @override
  Future<PagedResult<StudyItemSummary>> fetch(int page) => ref
      .read(aiRepositoryProvider)
      .studyItems(page: page, pageSize: aiPageSize);

  Future<void> remove(String id) async {
    await ref.read(aiRepositoryProvider).deleteStudyItem(id);
    final current = state.value;
    if (current == null) return;
    state = AsyncData(
      current.copyWith(
        items: current.items.where((c) => c.id != id).toList(),
        totalCount: current.totalCount - 1,
      ),
    );
  }
}

final studyItemsProvider =
    AsyncNotifierProvider.autoDispose<
      StudyItemsController,
      PagedState<StudyItemSummary>
    >(StudyItemsController.new);

final studyItemProvider = FutureProvider.autoDispose.family<StudyItem, String>((
  ref,
  id,
) {
  ref.watch(currentUserIdProvider);
  return ref.read(aiRepositoryProvider).studyItem(id);
});

/// Nội dung trình xem tài liệu. Backend chưa có API liệt kê đoạn/toàn văn:
/// ghi chú (và .md/.txt) đọc toàn văn qua `GET .../file`; PDF/DOCX chỉ có các
/// đoạn đã biết id (từ trích dẫn) qua `GET .../chunks/{id}`.
final documentViewProvider = FutureProvider.autoDispose
    .family<DocumentViewData, DocumentViewArgs>((ref, args) async {
      ref.watch(currentUserIdProvider);
      final repo = ref.read(aiRepositoryProvider);
      final doc = await repo.document(args.documentId);
      if (doc.status != DocumentStatus.ready) {
        return DocumentViewData(document: doc, blocks: const []);
      }
      final ids = {...args.chunkIds, ?args.focusChunkId}.toList();
      Future<DocumentChunk?> load(String id) async {
        try {
          return await repo.chunk(doc.id, id);
        } on Object {
          return null;
        }
      }

      final loaded = (await Future.wait(ids.map(load))).nonNulls.toList();
      final focus = loaded.where((c) => c.id == args.focusChunkId).firstOrNull;
      final focusMissing = args.focusChunkId != null && focus == null;

      List<ViewerBlock> fromChunks() {
        loaded.sort((a, b) => a.ordinal.compareTo(b.ordinal));
        return [
          for (final c in loaded)
            ViewerBlock(
              text: c.content,
              page: c.page,
              section: c.section,
              chunkId: c.id,
              cited: c.id == args.focusChunkId,
            ),
        ];
      }

      if (doc.kind == DocumentKind.note) {
        try {
          final text = await repo.documentText(doc.id);
          var blocks = blocksFromText(text, chunkContent: focus?.content);
          if (focus != null && !blocks.any((b) => b.cited)) {
            blocks = [
              ViewerBlock(text: focus.content, chunkId: focus.id, cited: true),
              ...blocks,
            ];
          }
          return DocumentViewData(
            document: doc,
            blocks: blocks,
            focusMissing: focusMissing,
          );
        } on Object {
          // Không đọc được tệp: lùi về các đoạn đã trích dẫn.
        }
      }
      return DocumentViewData(
        document: doc,
        blocks: fromChunks(),
        partial: true,
        focusMissing: focusMissing,
      );
    });
