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

/// Đoạn tài liệu mở từ trích dẫn: `(documentId, chunkId)`.
final chunkProvider = FutureProvider.autoDispose
    .family<DocumentChunk, (String, String)>(
      (ref, key) => ref.read(aiRepositoryProvider).chunk(key.$1, key.$2),
    );
