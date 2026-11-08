import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/data/notifications_api.dart';

const int notificationsPageSize = 20;

/// Danh sách thông báo (trang 20 mục + "Xem thêm"). Sống suốt phiên để nhận
/// sự kiện realtime kể cả khi màn hình đang đóng; đổi người dùng ⇒ dựng lại.
class NotificationsController extends PagedNotifier<NotificationDto> {
  @override
  Object? keyOf(NotificationDto item) => item.id;

  @override
  void prepare() => ref.watch(currentUserIdProvider);

  @override
  Future<PagedResult<NotificationDto>> fetch(int page) => ref
      .read(notificationsRepositoryProvider)
      .list(page: page, pageSize: notificationsPageSize);

  /// Upsert theo `id` + `updatedAt` (hợp đồng realtime §Chống trùng): cùng
  /// `id` ⇒ thay khi `updatedAt` mới hơn hoặc bằng; cũ hơn ⇒ bỏ qua (trả
  /// `false`). Bản thay được đưa lên đầu (thông báo gộp nổi lên). Chưa tải
  /// danh sách ⇒ bỏ qua, REST sẽ cung cấp.
  bool upsert(NotificationDto incoming) {
    final current = state.value;
    if (current == null) return true;
    final existing = current.items
        .where((n) => n.id == incoming.id)
        .firstOrNull;
    if (existing != null && incoming.updatedAt.isBefore(existing.updatedAt)) {
      return false;
    }
    state = AsyncData(
      current.copyWith(
        items: [incoming, ...current.items.where((n) => n.id != incoming.id)],
        totalCount: existing == null
            ? current.totalCount + 1
            : current.totalCount,
      ),
    );
    return true;
  }

  void _markLocally(bool Function(NotificationDto n) test) {
    final current = state.value;
    if (current == null) return;
    final now = DateTime.now().toUtc();
    state = AsyncData(
      current.copyWith(
        items: [
          for (final n in current.items)
            if (!n.read && test(n))
              n.copyWith(isRead: true, readAt: now)
            else
              n,
        ],
      ),
    );
  }

  /// Đánh dấu đã đọc (lạc quan). Lỗi mạng bị bỏ qua: số chưa đọc đúng sẽ đến
  /// qua `UnreadCountChanged`/tải lại.
  Future<void> markRead(String id) async {
    _markLocally((n) => n.id == id);
    try {
      await ref.read(notificationsRepositoryProvider).markRead(id);
    } on Object {
      // Giữ trạng thái cục bộ.
    }
    ref.invalidate(unreadCountProvider);
  }

  Future<void> markAllRead() async {
    await ref.read(notificationsRepositoryProvider).markAllRead();
    _markLocally((_) => true);
    ref.invalidate(unreadCountProvider);
  }
}

final notificationsProvider =
    AsyncNotifierProvider<NotificationsController, PagedState<NotificationDto>>(
      NotificationsController.new,
    );

/// Số thông báo chưa đọc (badge).
class UnreadCountController extends AsyncNotifier<int> {
  @override
  Future<int> build() {
    ref.watch(currentUserIdProvider);
    return ref.read(notificationsRepositoryProvider).unreadCount();
  }

  void set(int count) => state = AsyncData(count < 0 ? 0 : count);
}

final unreadCountProvider = AsyncNotifierProvider<UnreadCountController, int>(
  UnreadCountController.new,
);
