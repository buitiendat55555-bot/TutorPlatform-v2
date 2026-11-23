// `ref.exists` bị đánh dấu deprecated nhưng `provider.exist` thay thế chưa có
// trong API công khai của riverpod 3.5.
// ignore_for_file: deprecated_member_use

import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_providers.dart';
import 'package:tutorplatform/features/assignments/presentation/assignments_controllers.dart';
import 'package:tutorplatform/features/booking/data/booking_api.dart';
import 'package:tutorplatform/features/bookings/presentation/bookings_controllers.dart';
import 'package:tutorplatform/features/chat/presentation/chat_thread_controller.dart';
import 'package:tutorplatform/features/chat/presentation/conversations_controller.dart';
import 'package:tutorplatform/features/gamification/data/gamification_api.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/domain/notification_target.dart';
import 'package:tutorplatform/features/notifications/presentation/notifications_controller.dart';
import 'package:tutorplatform/features/wallet/presentation/wallet_controllers.dart';

/// Thông báo mới nhất vừa đến lúc app mở (để hiện snackbar "Xem").
class IncomingNotification extends Notifier<NotificationDto?> {
  @override
  NotificationDto? build() => null;

  // Hàm đặt giá trị, không phải setter.
  // ignore: use_setters_to_change_properties
  void push(NotificationDto n) => state = n;
}

final incomingNotificationProvider =
    NotifierProvider<IncomingNotification, NotificationDto?>(
      IncomingNotification.new,
    );

/// Làm mới dữ liệu nghiệp vụ liên quan tới một thông báo.
void applyRefresh(Ref ref, NotificationDto n) {
  for (final target in refreshFor(n.type)) {
    switch (target) {
      case Refresh.bookings:
        ref
          ..invalidate(myBookingsProvider)
          ..invalidate(bookingDetailProvider);
      case Refresh.wallet:
        ref.read(walletRefresherProvider)();
      case Refresh.assignments:
        ref
          ..invalidate(assignmentsProvider)
          ..invalidate(assignmentDetailProvider);
      case Refresh.gamification:
        ref.invalidate(gamificationMeProvider);
      case Refresh.conversations:
        ref.invalidate(conversationsProvider);
        final id = n.data.conversationId;
        if (id != null && ref.exists(chatThreadProvider(id))) {
          unawaited(ref.read(chatThreadProvider(id).notifier).refresh());
        }
    }
  }
}

/// Nối sự kiện hub thông báo vào cache Riverpod (đọc bởi `RealtimeGate` khi
/// đã đăng nhập). `NotificationReceived` ⇒ upsert + làm mới dữ liệu liên quan;
/// `UnreadCountChanged` ⇒ badge; nối lại ⇒ tải lại để lấp khoảng hở.
final realtimeBinderProvider = Provider<void>((ref) {
  if (ref.watch(currentUserIdProvider) == null) return;
  final manager = ref.read(hubManagerProvider);

  final offReceived = manager.on(
    HubName.notifications,
    'NotificationReceived',
    (args) {
      if (args == null || args.isEmpty || args.first is! Map) return;
      final NotificationDto n;
      try {
        n = NotificationDto.fromJson(
          (args.first! as Map).cast<String, Object?>(),
        );
      } on Object {
        return;
      }
      if (!ref.read(notificationsProvider.notifier).upsert(n)) return;
      applyRefresh(ref, n);
      if (!n.read) ref.read(incomingNotificationProvider.notifier).push(n);
    },
  );

  final offCount = manager.on(HubName.notifications, 'UnreadCountChanged', (
    args,
  ) {
    final value = args == null || args.isEmpty ? null : args.first;
    if (value is num) {
      ref.read(unreadCountProvider.notifier).set(value.toInt());
    }
  });

  final sub = manager.reconnects.listen((name) {
    if (name != HubName.notifications) return;
    ref
      ..invalidate(notificationsProvider)
      ..invalidate(unreadCountProvider)
      ..invalidate(myBookingsProvider)
      ..invalidate(bookingDetailProvider);
    ref.read(walletRefresherProvider)();
  });

  ref.onDispose(() {
    offReceived();
    offCount();
    unawaited(sub.cancel());
  });
});
