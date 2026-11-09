import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';

abstract class NotificationsRepository {
  Future<PagedResult<NotificationDto>> list({
    required int page,
    required int pageSize,
  });

  Future<int> unreadCount();

  Future<void> markRead(String id);

  /// Trả số thông báo vừa đánh dấu.
  Future<int> markAllRead();
}
