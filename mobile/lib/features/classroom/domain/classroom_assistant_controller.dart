// Provider thủ công (notifier có tham số); kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';

/// Số trang hội thoại tối đa được dò để tìm hội thoại gắn buổi học.
const int _maxLookupPages = 5;

/// Tiền tố khoá của lớp nhóm (không có booking): `group:<tiêu đề hội thoại>`.
const String classroomAssistantGroupPrefix = 'group:';

/// Khoá [classroomAssistantProvider] cho lớp nhóm: hội thoại riêng không gắn
/// booking, nhận ra lại bằng [title] (Đợt 3).
String classroomAssistantGroupKey(String title) =>
    '$classroomAssistantGroupPrefix$title';

/// Hội thoại RIÊNG của người dùng gắn `bookingId` của buổi đang học (giống
/// web): dùng lại hội thoại gần nhất của buổi; chưa có thì tạo khi gửi câu đầu.
/// State là id hội thoại (`null` = chưa có). Hỏi qua REST/SSE, không đi qua hub
/// phòng học nên người cùng lớp không thấy.
class ClassroomAssistantController extends AsyncNotifier<String?> {
  new(this.bookingId);

  /// Id booking của buổi 1-1, hoặc [classroomAssistantGroupKey] của lớp nhóm.
  final String bookingId;

  String? get _groupTitle => bookingId.startsWith(classroomAssistantGroupPrefix)
      ? bookingId.substring(classroomAssistantGroupPrefix.length)
      : null;

  @override
  Future<String?> build() async {
    ref.watch(currentUserIdProvider);
    final repo = ref.read(aiRepositoryProvider);
    final group = _groupTitle;
    for (var page = 1; page <= _maxLookupPages; page++) {
      final result = await repo.conversations(page: page, pageSize: aiPageSize);
      final hit = result.items
          .where(
            (c) => group == null
                ? c.bookingId == bookingId
                : c.bookingId == null && c.title == group,
          )
          .firstOrNull;
      if (hit != null) return hit.id;
      if (!result.hasMore) break;
    }
    return null;
  }

  /// Id hội thoại của buổi, tạo mới nếu chưa có.
  Future<String> ensure() async {
    final existing = state.value;
    if (existing != null) return existing;
    final group = _groupTitle;
    final created = await ref
        .read(aiRepositoryProvider)
        .createConversation(
          bookingId: group == null ? bookingId : null,
          title: group,
        );
    state = AsyncData(created.id);
    return created.id;
  }
}

final classroomAssistantProvider = AsyncNotifierProvider.autoDispose
    .family<ClassroomAssistantController, String?, String>(
      ClassroomAssistantController.new,
    );
