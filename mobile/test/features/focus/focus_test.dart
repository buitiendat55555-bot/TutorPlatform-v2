import 'dart:async';

import 'package:fake_async/fake_async.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/focus/domain/focus.dart';
import 'package:tutorplatform/features/focus/presentation/widgets/sapling.dart';

import '../../support/fake_ai.dart';
import '../../support/focus_fixtures.dart';
import '../../support/pump_app.dart';

void main() {
  group('FocusController', () {
    late FocusRig rig;
    late FocusController c;

    setUp(() {
      rig = FocusRig();
      c = rig.controller();
    });

    tearDown(() => c.dispose());

    test(
      'trọn phiên: đếm lùi, cây lớn, xong thì +15 XP và tắt giữ màn hình',
      () async {
        await c.load();
        expect(c.state.stage, FocusStage.idle);
        await c.start();
        expect(c.state.stage, FocusStage.growing);
        expect(c.state.remaining, const Duration(minutes: 25));
        expect(rig.screenOn, [true]);

        rig.clock.advance(const Duration(minutes: 10));
        c.tick();
        expect(c.state.remaining, const Duration(minutes: 15));
        expect(c.state.progress, closeTo(0.4, 0.001));

        rig.clock.advance(const Duration(minutes: 15));
        c.tick();
        await pumpEventQueue();
        expect(c.state.stage, FocusStage.done);
        expect(c.state.completion!.xpAwarded, 15);
        expect(c.state.summary.completedToday, 1);
        // Đợt 17: chuỗi 0 → 1 ngày ⇒ màn kết quả có hiệu ứng mở khoá.
        expect(c.state.streakBefore, 0);
        expect(c.state.streakGrew, isTrue);
        expect(rig.repository.completed, ['f-1']);
        expect(rig.screenOn.last, isFalse);
        expect(rig.haptics, [FocusHaptic.start, FocusHaptic.done]);
      },
    );

    test('rời app quá 10 giây: cây héo, báo máy chủ', () async {
      await c.load();
      await c.start();
      rig.clock.advance(const Duration(minutes: 3));
      c.appLeft();
      rig.clock.advance(const Duration(seconds: 42));
      await c.appReturned();

      expect(c.state.stage, FocusStage.wilted);
      expect(c.state.wiltReason, WiltReason.leftApp);
      expect(c.state.awaySeconds, 42);
      expect(rig.repository.wilted, ['f-1']);
      expect(rig.haptics.last, FocusHaptic.wilt);
      expect(c.state.summary.garden.first.status, FocusStatus.wilted);
    });

    test('rời app ngắn (kéo thông báo) thì cây vẫn lớn', () async {
      await c.load();
      await c.start();
      c.appLeft();
      rig.clock.advance(const Duration(seconds: 8));
      await c.appReturned();
      expect(c.state.stage, FocusStage.growing);
      expect(rig.repository.wilted, isEmpty);
    });

    test('đang ở ngoài app khi hết giờ: không tự xác nhận', () async {
      await c.load();
      await c.start();
      c.appLeft();
      rig.clock.advance(const Duration(minutes: 30));
      c.tick();
      await pumpEventQueue();
      expect(rig.repository.completed, isEmpty);
      await c.appReturned();
      expect(c.state.stage, FocusStage.wilted);
    });

    test('Đợt 17: phiên thứ hai trong ngày không tăng chuỗi', () async {
      rig.repository.streakDays = 3;
      await c.load();
      await c.start();
      rig.clock.advance(const Duration(minutes: 25));
      c.tick();
      await pumpEventQueue();
      expect(c.state.stage, FocusStage.done);
      expect(c.state.streakBefore, 3);
      expect(c.state.streakGrew, isFalse);
    });

    test('bỏ cuộc', () async {
      await c.load();
      await c.start();
      await c.giveUp();
      expect(c.state.stage, FocusStage.wilted);
      expect(c.state.wiltReason, WiltReason.gaveUp);
      c.again();
      expect(c.state.stage, FocusStage.idle);
    });

    test('máy chủ báo chưa đủ giờ (lệch đồng hồ): thử lại rồi xong', () {
      fakeAsync((async) {
        rig.repository.completeError = const AppException(
          status: 409,
          code: 'focus.too_early',
        );
        unawaited(c.load());
        async.flushMicrotasks();
        unawaited(c.start());
        async.flushMicrotasks();
        rig.clock.advance(const Duration(minutes: 25));
        c.tick();
        async.flushMicrotasks();
        expect(c.state.stage, FocusStage.growing);
        async
          ..elapse(FocusController.retryDelay)
          ..flushMicrotasks();
        expect(c.state.stage, FocusStage.done);
      });
    });

    test('đã đủ trần XP ngày: xong nhưng không cộng', () async {
      rig.repository.xpLeft = 0;
      await c.load();
      await c.start();
      rig.clock.advance(const Duration(minutes: 25));
      c.tick();
      await pumpEventQueue();
      expect(c.state.completion!.xpAwarded, 0);
      expect(c.state.completion!.dailyCapReached, isTrue);
    });

    test('mở màn còn phiên cũ đang chạy (app bị tắt) ⇒ phiên cũ héo', () async {
      rig.repository.running = FocusSession(
        id: 'cu',
        status: FocusStatus.running,
        startedAt: DateTime.utc(2026, 12, 5),
        durationSeconds: 1500,
      );
      await c.load();
      expect(rig.repository.wilted, ['cu']);
      expect(c.state.summary.running, isNull);
      expect(c.state.stage, FocusStage.idle);
    });

    test('lỗi tải ⇒ failed', () async {
      rig.repository.meError = const AppException(status: 500);
      await c.load();
      expect(c.state.stage, FocusStage.failed);
    });

    test('fromJson', () {
      final s = FocusSummary.fromJson(const {
        'completedToday': 2,
        'xpSessionsLeftToday': 2,
        'totalCompleted': 9,
        'totalMinutes': 225,
        'totalXp': 135,
        'running': null,
        'garden': [
          {'status': 'Wilted', 'startedAt': '2026-12-05T02:00:00Z'},
          {'status': 'Completed', 'startedAt': '2026-12-04T02:00:00Z'},
        ],
      });
      expect(s.totalMinutes, 225);
      expect(s.garden.map((t) => t.status), [
        FocusStatus.wilted,
        FocusStatus.completed,
      ]);
      // Máy chủ cũ không gửi sessionSeconds ⇒ 25 phút.
      expect(s.sessionSeconds, 1500);
      expect(s.sessionMinutes, 25);
      expect(
        FocusSummary.fromJson(const {'sessionSeconds': 60}).sessionMinutes,
        1,
      );
    });
  });

  group('Màn Học tập trung', () {
    Future<FocusRig> open(WidgetTester tester, [FocusRig? rig]) async {
      final r = rig ?? FocusRig();
      await pumpApp(
        tester,
        backend: aiBackend(),
        location: '/tap-trung',
        extra: r.overrides,
      );
      return r;
    }

    testApp('bắt đầu → đồng hồ chạy → đủ 25 phút → +15 XP', (tester) async {
      final rig = await open(tester);
      expect(find.text('Trồng một cây trong 25 phút'), findsOneWidget);
      await tester.tap(find.text('Bắt đầu 25 phút'));
      await tester.pumpAndSettle();
      expect(find.text('25:00'), findsOneWidget);
      // Đợt 5: đồng hồ nằm giữa màn. Chỉ là kiểm tra phụ: font thử của
      // flutter_test rộng nên dòng chữ dưới đồng hồ luôn kéo cột ra đầy màn và
      // không tái hiện lỗi lệch trái. Ảnh golden tap_trung_screenshots_test
      // (font thật) mới bắt được lỗi đó.
      final width =
          tester.view.physicalSize.width / tester.view.devicePixelRatio;
      expect(tester.getCenter(find.text('25:00')).dx, closeTo(width / 2, 1));

      rig.clock.advance(const Duration(minutes: 7, seconds: 30));
      await tester.pump(const Duration(seconds: 1));
      expect(find.text('17:30'), findsOneWidget);

      rig.clock.advance(const Duration(minutes: 17, seconds: 30));
      await tester.pump(const Duration(seconds: 1));
      await tester.pumpAndSettle();
      expect(find.text('Một cây mới trong vườn'), findsOneWidget);
      expect(find.text('+15 XP'), findsOneWidget);
    });

    testApp('xuống nền 30 giây rồi quay lại: cây héo', (tester) async {
      final rig = await open(tester);
      await tester.tap(find.text('Bắt đầu 25 phút'));
      await tester.pump();
      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.inactive);
      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.hidden);
      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.paused);
      rig.clock.advance(const Duration(seconds: 30));
      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.hidden);
      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.inactive);
      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.resumed);
      await tester.pumpAndSettle();
      expect(find.text('Cây đã héo'), findsOneWidget);
      expect(
        find.text('Bạn rời ứng dụng 30 giây nên cây không chịu nổi.'),
        findsOneWidget,
      );
      expect(rig.repository.wilted, hasLength(1));
    });

    testApp('Bỏ cuộc hỏi lại; Học tiếp thì cây vẫn lớn', (tester) async {
      final rig = await open(tester);
      await tester.tap(find.text('Bắt đầu 25 phút'));
      await tester.pump();
      await tester.tap(find.text('Bỏ cuộc'));
      await tester.pumpAndSettle();
      expect(find.text('Bỏ cuộc?'), findsOneWidget);
      await tester.tap(find.text('Học tiếp'));
      await tester.pumpAndSettle();
      expect(find.text('25:00'), findsOneWidget);

      await tester.tap(find.text('Bỏ cuộc'));
      await tester.pumpAndSettle();
      await tester.tap(find.widgetWithText(TextButton, 'Bỏ cuộc'));
      await tester.pumpAndSettle();
      expect(find.text('Cây đã héo'), findsOneWidget);
      expect(rig.repository.wilted, hasLength(1));
    });

    testApp(
      'Đợt 5: đang tải ⇒ khung xương, trình đọc màn hình nghe "Đang tải…"',
      (tester) async {
        final semantics = tester.ensureSemantics();
        final rig = FocusRig();
        final gate = rig.repository.meGate = Completer<void>();
        await open(tester, rig);
        await tester.pump();
        expect(find.byType(Skeleton), findsWidgets);
        expect(find.bySemanticsLabel('Đang tải…'), findsOneWidget);

        gate.complete();
        await tester.pumpAndSettle();
        expect(find.byType(Skeleton), findsNothing);
        expect(find.text('Trồng một cây trong 25 phút'), findsOneWidget);
        semantics.dispose();
      },
    );

    testApp('Đợt 5: lỗi tải ⇒ trạng thái lỗi chung có Thử lại; thử lại được', (
      tester,
    ) async {
      final rig = FocusRig();
      rig.repository.meError = const AppException.network();
      await open(tester, rig);
      await tester.pumpAndSettle();
      expect(find.text('Không tải được dữ liệu'), findsOneWidget);
      expect(find.byType(Skeleton), findsNothing);

      rig.repository.meError = null;
      await tester.tap(find.text('Thử lại'));
      await tester.pumpAndSettle();
      expect(find.text('Trồng một cây trong 25 phút'), findsOneWidget);
    });

    testApp('Đợt 5: máy chủ bật cờ demo 60 giây ⇒ nhãn và đồng hồ 1 phút', (
      tester,
    ) async {
      final rig = FocusRig()..repository.sessionSeconds = 60;
      await open(tester, rig);
      await tester.pumpAndSettle();
      expect(find.text('Trồng một cây trong 1 phút'), findsOneWidget);
      await tester.tap(find.text('Bắt đầu 1 phút'));
      await tester.pumpAndSettle();
      expect(find.text('01:00'), findsOneWidget);

      rig.clock.advance(const Duration(seconds: 60));
      await tester.pump(const Duration(seconds: 1));
      await tester.pumpAndSettle();
      expect(find.text('+15 XP'), findsOneWidget);
    });

    testApp('khu vườn hiện cây cũ, số liệu hôm nay', (tester) async {
      final rig = FocusRig(
        repository: FakeFocusRepository(
          garden: sampleGarden(),
          completedToday: 2,
          xpLeft: 2,
        ),
      );
      rig.repository
        ..xpToday = 30
        ..streakDays = 4
        ..totalMinutes = 125
        ..totalXp = 75;
      await open(tester, rig);
      expect(find.text('Khu vườn của bạn'), findsOneWidget);
      expect(
        find.textContaining('Hôm nay còn 2 phiên được cộng XP.'),
        findsOneWidget,
      );
      // Đợt 12: XP hôm nay, chuỗi ngày, tổng cộng, đếm cây.
      final semantics = tester.ensureSemantics();
      await tester.pump();
      expect(find.bySemanticsLabel(RegExp('30 XP hôm nay')), findsOneWidget);
      expect(find.bySemanticsLabel(RegExp('4 ngày liên tiếp')), findsOneWidget);
      expect(find.textContaining('Tổng cộng 125 phút · 75 XP'), findsOneWidget);
      expect(find.textContaining('cây đã trồng'), findsOneWidget);
      expect(
        find.byWidgetPredicate((w) => w is Sapling && w.wilted),
        findsNWidgets(2),
      );
      semantics.dispose();
    });

    testApp('Đợt 17: chuỗi lên mốc 7 ngày ⇒ ngọn lửa mở khoá + "Mốc mới!"', (
      tester,
    ) async {
      final rig = FocusRig()
        ..repository.sessionSeconds = 60
        ..repository.streakDays = 6
        ..repository.streakGrows = true;
      await open(tester, rig);
      await tester.pumpAndSettle();
      await tester.tap(find.text('Bắt đầu 1 phút'));
      await tester.pumpAndSettle();
      rig.clock.advance(const Duration(seconds: 60));
      await tester.pump(const Duration(seconds: 1));
      await tester.pumpAndSettle();
      await tester.scrollUntilVisible(
        find.text('Chuỗi 7 ngày học!'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Chuỗi 7 ngày học!'), findsOneWidget);
      expect(find.text('Mốc mới!'), findsOneWidget);
      expect(find.text('Mai học tiếp để giữ lửa nhé.'), findsOneWidget);
    });

    testApp('Đợt 17: phiên đầu tiên ⇒ "Ngày đầu của chuỗi mới", chưa có mốc', (
      tester,
    ) async {
      final rig = FocusRig()..repository.sessionSeconds = 60;
      await open(tester, rig);
      await tester.pumpAndSettle();
      await tester.tap(find.text('Bắt đầu 1 phút'));
      await tester.pumpAndSettle();
      rig.clock.advance(const Duration(seconds: 60));
      await tester.pump(const Duration(seconds: 1));
      await tester.pumpAndSettle();
      await tester.scrollUntilVisible(
        find.text('Chuỗi 1 ngày học!'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Ngày đầu của chuỗi mới'), findsOneWidget);
      expect(find.text('Mốc mới!'), findsNothing);
    });
  });
}
