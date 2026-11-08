import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/router.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/domain/notification_target.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_tile.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

NotificationDto _dto(
  NotificationType type, {
  Map<String, Object?> data = const {},
}) => NotificationDto.fromJson(
  notificationJson(
    type: type.name[0].toUpperCase() + type.name.substring(1),
    data: data,
  ),
);

TestBackend _backend({
  List<Map<String, Object?>>? items,
  int unread = 2,
  List<String>? readCalls,
}) {
  final list =
      items ?? [notificationJson(), notificationJson(id: 'n-2', read: true)];
  return TestBackend(refreshToken: 'rt')
    ..refreshHandler = ((o) => jsonBody(authJson()))
    ..on('GET /api/notifications', (o) => jsonBody(paged(list, pageSize: 20)))
    ..on(
      'GET /api/notifications/unread-count',
      (_) => jsonBody({'count': unread}),
    )
    ..on('POST /api/notifications/n-1/read', (o) {
      readCalls?.add('n-1');
      return jsonBody({});
    })
    ..on('POST /api/notifications/read-all', (_) {
      readCalls?.add('all');
      return jsonBody({'count': 1});
    })
    ..on('GET /api/bookings', (_) => jsonBody(paged(const [])))
    ..on(
      'GET /api/wallet',
      (_) => jsonBody({'available': 1000, 'escrow': 0, 'withdrawalHold': 0}),
    )
    ..on('GET /api/wallet/transactions', (_) => jsonBody(paged(const [])));
}

Future<void> _emit(
  WidgetTester tester,
  TestBackend backend,
  String event,
  List<Object?> args,
) async {
  backend.hubs.of(HubName.notifications).emit(event, args);
  await pumpFrames(tester);
}

void main() {
  group('notificationTarget', () {
    test('map đủ 15 loại', () {
      final cases =
          <NotificationType, ({Map<String, Object?> data, String? student})>{
            NotificationType.bookingPaid: (
              data: {'bookingId': 'b1'},
              student: '/bookings/b1',
            ),
            NotificationType.bookingConfirmed: (
              data: {'bookingId': 'b1'},
              student: '/bookings/b1',
            ),
            NotificationType.bookingRejected: (
              data: {'bookingId': 'b1'},
              student: '/bookings/b1',
            ),
            NotificationType.bookingCancelled: (
              data: {'bookingId': 'b1'},
              student: '/bookings/b1',
            ),
            NotificationType.bookingExpired: (
              data: {'bookingId': 'b1'},
              student: '/bookings/b1',
            ),
            NotificationType.sessionReminder: (
              data: {'bookingId': 'b1'},
              student: '/bookings/b1',
            ),
            NotificationType.sessionAutoCompleted: (
              data: {'bookingId': 'b1'},
              student: '/bookings/b1',
            ),
            NotificationType.payoutReleased: (
              data: {'bookingId': 'b1'},
              student: '/vi',
            ),
            NotificationType.disputeOpened: (
              data: {'bookingId': 'b1'},
              student: '/bookings/b1',
            ),
            NotificationType.disputeResolved: (
              data: {'bookingId': 'b1'},
              student: '/bookings/b1',
            ),
            NotificationType.withdrawalPaid: (data: {}, student: '/vi'),
            NotificationType.withdrawalRejected: (data: {}, student: '/vi'),
            NotificationType.tutorProfileApproved: (
              data: {},
              student: '/tai-khoan',
            ),
            NotificationType.tutorProfileRejected: (
              data: {},
              student: '/tai-khoan',
            ),
            NotificationType.newMessage: (
              data: {'conversationId': 'c9'},
              student: '/tin-nhan/c9',
            ),
          };
      expect(cases.length, 15);
      cases.forEach((type, c) {
        expect(
          notificationTarget(_dto(type, data: c.data), AppRole.student),
          c.student,
          reason: type.name,
        );
      });
    });

    test('thiếu id ⇒ rơi về danh sách theo vai trò; admin ⇒ màn quản trị', () {
      expect(
        notificationTarget(_dto(NotificationType.bookingPaid), AppRole.student),
        '/hoc-vien/lich-hoc',
      );
      expect(
        notificationTarget(_dto(NotificationType.bookingPaid), AppRole.tutor),
        '/gia-su-cua-toi/lich-day',
      );
      expect(
        notificationTarget(_dto(NotificationType.newMessage), AppRole.student),
        '/tin-nhan',
      );
      expect(
        notificationTarget(_dto(NotificationType.disputeOpened), AppRole.admin),
        '/quan-tri',
      );
      expect(
        notificationTarget(
          _dto(NotificationType.disputeOpened),
          AppRole.student,
        ),
        isNull,
      );
    });

    test(
      'refreshFor: Booking*/Payout* ⇒ bookings + wallet; Withdrawal* ⇒ wallet',
      () {
        expect(refreshFor(NotificationType.bookingPaid), {
          Refresh.bookings,
          Refresh.wallet,
        });
        expect(
          refreshFor(NotificationType.payoutReleased),
          contains(Refresh.wallet),
        );
        expect(refreshFor(NotificationType.withdrawalPaid), {Refresh.wallet});
        expect(refreshFor(NotificationType.newMessage), {
          Refresh.conversations,
        });
        expect(refreshFor(NotificationType.tutorProfileApproved), isEmpty);
      },
    );
  });

  group('Thông báo realtime', () {
    testApp('danh sách + đọc một mục: gọi API, điều hướng theo loại', (
      tester,
    ) async {
      final reads = <String>[];
      final backend = _backend(readCalls: reads)
        ..on('GET /api/bookings/b-1', (_) => problemBody(404));
      await pumpApp(tester, backend: backend, location: '/thong-bao');
      expect(find.text('Lịch học đã được thanh toán'), findsNWidgets(2));
      await tester.tap(find.text('Lịch học đã được thanh toán').first);
      await pumpFrames(tester);
      expect(reads, ['n-1']);
      expect(find.text('Không tìm thấy lịch học này.'), findsOneWidget);
    });

    testApp(
      'NotificationReceived: thêm, thay cùng id nếu updatedAt mới, bỏ bản cũ',
      (tester) async {
        final backend = _backend(items: const []);
        await pumpApp(tester, backend: backend, location: '/thong-bao');
        expect(find.text('Chưa có thông báo'), findsOneWidget);

        await _emit(tester, backend, 'NotificationReceived', [
          notificationJson(
            id: 'm-1',
            type: 'NewMessage',
            title: 'Tin nhắn mới (1)',
            data: {'conversationId': 'c-1', 'count': 1},
            updatedAt: '2030-01-07T10:00:00Z',
          ),
        ]);
        expect(
          find.widgetWithText(NotificationTile, 'Tin nhắn mới (1)'),
          findsOneWidget,
        );

        // Cùng id, updatedAt mới hơn ⇒ thay (không nhân đôi).
        await _emit(tester, backend, 'NotificationReceived', [
          notificationJson(
            id: 'm-1',
            type: 'NewMessage',
            title: 'Tin nhắn mới (3)',
            data: {'conversationId': 'c-1', 'count': 3},
            updatedAt: '2030-01-07T10:05:00Z',
          ),
        ]);
        expect(
          find.widgetWithText(NotificationTile, 'Tin nhắn mới (1)'),
          findsNothing,
        );
        expect(
          find.widgetWithText(NotificationTile, 'Tin nhắn mới (3)'),
          findsOneWidget,
        );

        // Bản cũ hơn bị bỏ.
        await _emit(tester, backend, 'NotificationReceived', [
          notificationJson(
            id: 'm-1',
            type: 'NewMessage',
            title: 'Tin nhắn mới (2)',
            updatedAt: '2030-01-07T10:02:00Z',
          ),
        ]);
        expect(
          find.widgetWithText(NotificationTile, 'Tin nhắn mới (2)'),
          findsNothing,
        );
        expect(
          find.widgetWithText(NotificationTile, 'Tin nhắn mới (3)'),
          findsOneWidget,
        );
      },
    );

    testApp('UnreadCountChanged cập nhật badge trên chuông', (tester) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/');
      expect(find.text('2'), findsOneWidget);
      await _emit(tester, backend, 'UnreadCountChanged', [7]);
      expect(find.text('7'), findsOneWidget);
      await _emit(tester, backend, 'UnreadCountChanged', [0]);
      expect(find.byType(Badge), findsOneWidget);
      expect(find.text('7'), findsNothing);
    });

    testApp('BookingPaid ⇒ tải lại lịch học; PayoutReleased ⇒ tải lại ví', (
      tester,
    ) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/hoc-vien/lich-hoc');
      final before = backend.api.count('/api/bookings');
      expect(before, greaterThan(0));
      await _emit(tester, backend, 'NotificationReceived', [
        notificationJson(id: 'p-1'),
      ]);
      expect(backend.api.count('/api/bookings'), greaterThan(before));

      final walletBefore = backend.api.count('/api/wallet');
      await _emit(tester, backend, 'NotificationReceived', [
        notificationJson(id: 'p-2', type: 'PayoutReleased', data: {}),
      ]);
      // Ví chưa mở ⇒ provider tự huỷ, không gọi thừa; mở ví thì dữ liệu mới.
      expect(backend.api.count('/api/wallet'), walletBefore);
    });

    testApp('Withdrawal* làm mới ví đang mở', (tester) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/vi');
      final before = backend.api.count('/api/wallet');
      await _emit(tester, backend, 'NotificationReceived', [
        notificationJson(id: 'w-1', type: 'WithdrawalPaid', data: {}),
      ]);
      expect(backend.api.count('/api/wallet'), greaterThan(before));
    });

    testApp('snackbar "Xem" khi có thông báo mới và dẫn tới đích', (
      tester,
    ) async {
      final backend = _backend()
        ..on('GET /api/bookings/b-9', (_) => problemBody(404));
      await pumpApp(tester, backend: backend, location: '/');
      await _emit(tester, backend, 'NotificationReceived', [
        notificationJson(
          id: 'z-1',
          title: 'Lịch mới',
          data: {'bookingId': 'b-9'},
        ),
      ]);
      expect(find.text('Lịch mới'), findsOneWidget);
      await tester.tap(find.text('Xem'));
      await pumpFrames(tester);
      expect(find.text('Không tìm thấy lịch học này.'), findsOneWidget);
    });

    testApp('đánh dấu đã đọc hết', (tester) async {
      final reads = <String>[];
      final backend = _backend(readCalls: reads);
      await pumpApp(tester, backend: backend, location: '/thong-bao');
      await tester.tap(find.text('Đánh dấu đã đọc hết'));
      await pumpFrames(tester);
      expect(reads, ['all']);
      expect(find.text('Đánh dấu đã đọc hết'), findsNothing);
    });

    testApp('lỗi tải ⇒ ErrorState có Thử lại', (tester) async {
      final backend = _backend()
        ..on('GET /api/notifications', (_) => problemBody(500, title: 'boom'));
      await pumpApp(tester, backend: backend, location: '/thong-bao');
      expect(find.text('Thử lại'), findsOneWidget);
    });

    testApp('hub dùng token lấy qua refresher; nối lại ⇒ tải lại danh sách', (
      tester,
    ) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/thong-bao');
      final hub = backend.hubs.of(HubName.notifications);
      expect(hub.tokensUsed, ['access-1']);
      final before = backend.api.count('/api/notifications');
      await tester.pump(const Duration(seconds: 5));
      hub
        ..dropToReconnecting()
        ..reconnectSucceeded();
      await pumpFrames(tester);
      expect(backend.api.count('/api/notifications'), greaterThan(before));
    });

    testApp('paused 30 giây ⇒ ngắt hub; resumed ⇒ nối lại và tải lại', (
      tester,
    ) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/thong-bao');
      final hub = backend.hubs.of(HubName.notifications);
      final before = backend.api.count('/api/notifications');

      _background(tester);
      await tester.pump(const Duration(seconds: 29));
      expect(hub.stopCount, 0);
      await tester.pump(const Duration(seconds: 2));
      expect(hub.stopCount, 1);

      _foreground(tester);
      await pumpFrames(tester);
      expect(hub.startCount, 2);
      expect(hub.state, HubLinkState.connected);
      expect(backend.api.count('/api/notifications'), greaterThan(before));
    });

    testApp('quay lại trước 30 giây ⇒ không ngắt hub', (tester) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/');
      final hub = backend.hubs.of(HubName.notifications);
      _background(tester);
      await tester.pump(const Duration(seconds: 10));
      _foreground(tester);
      await tester.pump(const Duration(seconds: 40));
      expect(hub.stopCount, 0);
      expect(hub.startCount, 1);
    });

    testApp('đăng xuất ngắt mọi hub và không lộ thông báo sang người sau', (
      tester,
    ) async {
      const otherId = '99999999-9999-9999-9999-999999999999';
      var asOther = false;
      final backend = _backend()
        ..on('GET /api/notifications', (_) {
          return jsonBody(
            paged([
              if (asOther)
                notificationJson(id: 'o-1', title: 'Của người B')
              else
                notificationJson(title: 'Của người A'),
            ]),
          );
        })
        ..on('POST /api/auth/login', (_) {
          asOther = true;
          return jsonBody(
            authJson()
              ..['user'] = {
                'id': otherId,
                'email': 'b@vidu.vn',
                'fullName': 'Người B',
                'roles': ['Student'],
              },
          );
        })
        ..on('POST /api/auth/logout', (_) => jsonBody({}));
      final container = await pumpApp(
        tester,
        backend: backend,
        location: '/thong-bao',
      );
      expect(find.text('Của người A'), findsOneWidget);
      final hub = backend.hubs.of(HubName.notifications);

      unawaited(container.read(authControllerProvider.notifier).signOut());
      await pumpFrames(tester);
      expect(hub.stopCount, greaterThanOrEqualTo(1));

      unawaited(
        container
            .read(authControllerProvider.notifier)
            .login('b@vidu.vn', 'matkhau123'),
      );
      await pumpFrames(tester);
      container.read(routerProvider).go('/thong-bao');
      await pumpFrames(tester);
      expect(find.text('Của người A'), findsNothing);
      expect(find.text('Của người B'), findsOneWidget);
      // Phiên mới dùng kết nối mới.
      expect(backend.hubs.created, greaterThanOrEqualTo(2));
    });
  });
}

/// Chuỗi trạng thái thật của Android khi app xuống nền / trở lại.
void _background(WidgetTester tester) {
  [
    AppLifecycleState.inactive,
    AppLifecycleState.hidden,
    AppLifecycleState.paused,
  ].forEach(tester.binding.handleAppLifecycleStateChanged);
}

void _foreground(WidgetTester tester) {
  [
    AppLifecycleState.hidden,
    AppLifecycleState.inactive,
    AppLifecycleState.resumed,
  ].forEach(tester.binding.handleAppLifecycleStateChanged);
}
