import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/router.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/features/gamification/data/badge_seen_store.dart';
import 'package:tutorplatform/features/gamification/data/dto/gamification_me.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/domain/notification_target.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_tile.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

Map<String, Object?> _me({
  int totalXp = 340,
  int level = 3,
  int into = 40,
  int width = 160,
  List<Map<String, Object?>>? badges,
  List<Map<String, Object?>>? recent,
}) => {
  'totalXp': totalXp,
  'level': level,
  'xpIntoLevel': into,
  'xpForNextLevel': width,
  'badges':
      badges ??
      [
        {
          'code': 'first-session',
          'name': 'Buổi học đầu tiên',
          'description': 'Hoàn thành buổi học đầu tiên.',
          'earned': true,
          'awardedAt': '2030-01-05T10:00:00Z',
        },
        {
          'code': 'reviewer',
          'name': 'Người góp ý',
          'description': 'Viết 3 đánh giá sau buổi học.',
          'earned': false,
          'awardedAt': null,
        },
      ],
  'recent':
      recent ??
      [
        {
          'kind': 'SessionCompleted',
          'points': 50,
          'createdAt': '2030-01-05T10:00:00Z',
        },
        {
          'kind': 'ReviewGiven',
          'points': 20,
          'createdAt': '2030-01-04T10:00:00Z',
        },
        {'kind': 'Mystery', 'points': 5, 'createdAt': '2030-01-03T10:00:00Z'},
      ],
};

TestBackend _backend({
  Map<String, Object?>? me,
  bool fail = false,
  List<int>? calls,
  List<Map<String, Object?>>? notifications,
}) => TestBackend(refreshToken: 'rt')
  ..refreshHandler = ((o) => jsonBody(authJson()))
  ..on('GET /api/gamification/me', (_) {
    calls?.add(1);
    return fail ? problemBody(500, title: 'boom') : jsonBody(me ?? _me());
  })
  ..on(
    'GET /api/notifications',
    (_) => jsonBody(paged(notifications ?? const [], pageSize: 20)),
  )
  ..on('GET /api/notifications/unread-count', (_) => jsonBody({'count': 0}))
  ..on('POST /api/notifications/n-9/read', (_) => jsonBody({}));

/// Màn trên cùng (kể cả route được push; currentLocation chỉ thấy gốc).
String _top(ProviderContainer c) => c
    .read(routerProvider)
    .routerDelegate
    .currentConfiguration
    .last
    .matchedLocation;

void main() {
  group('DTO', () {
    test('đọc đủ trường, tiến độ và còn thiếu', () {
      final m = GamificationMe.fromJson(_me());
      expect(m.level, 3);
      expect(m.progress, 0.25);
      expect(m.xpRemaining, 120);
      expect(m.earnedCount, 1);
      expect(m.badges.last.awardedAt, isNull);
      expect(m.recent.first.kind, 'SessionCompleted');
    });

    test('độ rộng 0 hoặc dữ liệu vượt ⇒ tỉ lệ kẹp 0..1', () {
      expect(GamificationMe.fromJson(_me(width: 0)).progress, 0);
      expect(GamificationMe.fromJson(_me(into: 500)).progress, 1);
      expect(GamificationMe.fromJson(_me(into: 500)).xpRemaining, 0);
    });

    test('badges/recent vắng mặt ⇒ danh sách rỗng', () {
      final m = GamificationMe.fromJson({
        'totalXp': 0,
        'level': 1,
        'xpIntoLevel': 0,
        'xpForNextLevel': 100,
      });
      expect(m.badges, isEmpty);
      expect(m.recent, isEmpty);
    });
  });

  group('Thông báo BadgeEarned (logic)', () {
    NotificationDto dto() => NotificationDto.fromJson(
      notificationJson(type: 'BadgeEarned', data: const {}),
    );

    test('đích điều hướng, làm mới, loại lạ vẫn là unknown', () {
      expect(dto().type, NotificationType.badgeEarned);
      for (final role in AppRole.values) {
        expect(notificationTarget(dto(), role), '/thanh-tich');
      }
      expect(refreshFor(NotificationType.badgeEarned), {Refresh.gamification});
      expect(
        NotificationDto.fromJson(notificationJson(type: 'Zzz')).type,
        NotificationType.unknown,
      );
    });
  });

  group('Màn Thành tích', () {
    testWidgets('huy hiệu đạt có ngày, chưa đạt mờ + mô tả; tiến độ XP', (
      tester,
    ) async {
      await pumpApp(tester, backend: _backend(), location: '/thanh-tich');
      expect(find.text('Cấp 3'), findsOneWidget);
      expect(find.text('Tổng điểm: 340 XP'), findsOneWidget);
      expect(find.text('40 / 160 XP'), findsOneWidget);
      expect(find.text('Còn 120 XP nữa để lên cấp 4.'), findsOneWidget);
      expect(find.text('Đã đạt 1/2'), findsOneWidget);
      expect(find.text('Buổi học đầu tiên'), findsOneWidget);
      expect(find.text('Đạt ngày 05/01/2030'), findsOneWidget);
      expect(find.text('Chưa đạt'), findsOneWidget);
      expect(find.text('Viết 3 đánh giá sau buổi học.'), findsOneWidget);
      final bar = tester.widget<LinearProgressIndicator>(
        find.byType(LinearProgressIndicator),
      );
      expect(bar.value, 0.25);
    });

    testWidgets('hoạt động gần đây: nhãn Việt, +điểm, loại lạ ⇒ Cộng điểm', (
      tester,
    ) async {
      await pumpApp(tester, backend: _backend(), location: '/thanh-tich');
      await tester.scrollUntilVisible(
        find.text('Cộng điểm'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Hoàn thành buổi học'), findsOneWidget);
      expect(find.text('Viết đánh giá'), findsOneWidget);
      expect(find.text('+50 XP'), findsOneWidget);
      expect(find.text('Cộng điểm'), findsOneWidget);
      expect(find.text('17:00, 05/01/2030'), findsOneWidget);
    });

    testWidgets('chưa có huy hiệu/điểm ⇒ hai trạng thái rỗng', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(
          me: _me(badges: [], recent: []),
        ),
        location: '/thanh-tich',
      );
      expect(find.text('Chưa có huy hiệu nào'), findsOneWidget);
      await tester.scrollUntilVisible(
        find.text('Chưa có điểm nào'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Chưa có điểm nào'), findsOneWidget);
    });

    testWidgets('lỗi ⇒ Thử lại tải lại được', (tester) async {
      final calls = <int>[];
      final backend = _backend(fail: true, calls: calls);
      await pumpApp(tester, backend: backend, location: '/thanh-tich');
      expect(find.text('Thử lại'), findsOneWidget);
      expect(find.text('Cấp 3'), findsNothing);
      await tester.tap(find.text('Thử lại'));
      await tester.pumpAndSettle();
      expect(calls.length, 2);
    });

    testWidgets('chữ 1.3x: 1 cột, không tràn', (tester) async {
      tester.platformDispatcher.textScaleFactorTestValue = 1.3;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      await pumpApp(tester, backend: _backend(), location: '/thanh-tich');
      expect(tester.takeException(), isNull);
      expect(find.text('Buổi học đầu tiên'), findsOneWidget);
    });
  });

  group('Lối vào và thông báo', () {
    testWidgets('chip Cấp N ở tab Tài khoản mở màn thành tích', (tester) async {
      final c = await pumpApp(
        tester,
        backend: _backend(),
        location: '/tai-khoan',
      );
      expect(find.text('Cấp 3 · 340 XP'), findsOneWidget);
      await tester.tap(find.text('Thành tích'));
      await tester.pumpAndSettle();
      expect(_top(c), '/thanh-tich');
      expect(find.text('Đã đạt 1/2'), findsOneWidget);
    });

    testWidgets('chip vẫn hiện hàng khi tải lỗi (không có cấp)', (
      tester,
    ) async {
      await pumpApp(
        tester,
        backend: _backend(fail: true),
        location: '/tai-khoan',
      );
      expect(find.text('Thành tích'), findsOneWidget);
      expect(find.textContaining('Cấp 3'), findsNothing);
    });

    testWidgets('BadgeEarned: biểu tượng, chạm mở màn, làm mới provider', (
      tester,
    ) async {
      final calls = <int>[];
      final backend = _backend(
        calls: calls,
        notifications: [
          notificationJson(
            id: 'n-9',
            type: 'BadgeEarned',
            title: 'Bạn nhận huy hiệu mới',
            body: 'Buổi học đầu tiên',
            data: const {},
          ),
        ],
      );
      final c = await pumpApp(tester, backend: backend, location: '/thong-bao');
      expect(find.text('Bạn nhận huy hiệu mới'), findsOneWidget);
      expect(
        find.descendant(
          of: find.byType(NotificationTile),
          matching: find.byType(Icon),
        ),
        findsOneWidget,
      );
      await tester.tap(find.text('Bạn nhận huy hiệu mới'));
      await tester.pumpAndSettle();
      expect(_top(c), '/thanh-tich');
      expect(calls.length, 1);

      backend.hubs.of(HubName.notifications).emit('NotificationReceived', [
        notificationJson(
          id: 'n-10',
          type: 'BadgeEarned',
          title: 'Một huy hiệu nữa',
          data: const {},
        ),
      ]);
      await pumpFrames(tester);
      expect(calls.length, 2);
    });
  });

  group('Mở khoá huy hiệu (Đợt 17)', () {
    test(
      'newlyEarned: lần đầu (null) không có gì; chỉ lấy đã đạt mà chưa thấy',
      () {
        final badges = GamificationMe.fromJson(_me()).badges;
        String code(GamificationBadge b) => b.code;
        bool earned(GamificationBadge b) => b.earned;
        expect(
          newlyEarned(badges, seen: null, code: code, earned: earned),
          isEmpty,
        );
        expect(
          newlyEarned(badges, seen: {}, code: code, earned: earned).map(code),
          ['first-session'],
        );
        expect(
          newlyEarned(
            badges,
            seen: {'first-session'},
            code: code,
            earned: earned,
          ),
          isEmpty,
        );
      },
    );

    testWidgets('lần đầu mở màn: ghi nhớ huy hiệu đã có, không chúc mừng', (
      tester,
    ) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/thanh-tich');
      expect(find.text('Mở khoá huy hiệu mới!'), findsNothing);
      expect(backend.badgeSeenStore.value, {'first-session'});
    });

    testWidgets('huy hiệu mới ⇒ hộp chúc mừng một lần, "Tuyệt!" đóng', (
      tester,
    ) async {
      final backend = _backend()..badgeSeenStore.value = {'old-badge'};
      await pumpApp(tester, backend: backend, location: '/thanh-tich');
      expect(find.text('Mở khoá huy hiệu mới!'), findsOneWidget);
      expect(
        find.bySemanticsLabel('Mở khoá huy hiệu Buổi học đầu tiên'),
        findsOneWidget,
      );
      expect(backend.badgeSeenStore.value, {'old-badge', 'first-session'});
      await tester.tap(find.text('Tuyệt!'));
      await tester.pumpAndSettle();
      expect(find.text('Mở khoá huy hiệu mới!'), findsNothing);
      expect(find.text('Đạt ngày 05/01/2030'), findsOneWidget);
    });

    testWidgets('nhiều huy hiệu mới ⇒ hiện cái đầu + "và n huy hiệu khác"', (
      tester,
    ) async {
      Map<String, Object?> badge(String code, String name) => {
        'code': code,
        'name': name,
        'description': 'Mô tả $name.',
        'earned': true,
        'awardedAt': '2030-01-05T10:00:00Z',
      };
      final backend = _backend(
        me: _me(
          badges: [
            badge('a', 'Chăm chỉ'),
            badge('b', 'Tập trung'),
            badge('c', 'Ham hỏi'),
          ],
        ),
      )..badgeSeenStore.value = {};
      await pumpApp(tester, backend: backend, location: '/thanh-tich');
      expect(find.text('Mô tả Chăm chỉ.'), findsNWidgets(2));
      expect(
        find.text('và 2 huy hiệu khác — xem trong lưới bên dưới.'),
        findsOneWidget,
      );
    });
  });
}
