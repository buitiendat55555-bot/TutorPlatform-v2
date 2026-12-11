import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/break_timer.dart';
import 'package:tutorplatform/features/classroom/domain/reactions.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/break_timer_widgets.dart';

import '../../support/classroom_harness.dart';

void main() {
  final t0 = DateTime.utc(2030, 1, 7, 12);

  BreakTimerConfig running({
    int study = 25,
    int rest = 5,
    Duration offset = Duration.zero,
  }) => BreakTimerConfig(
    running: true,
    studyMinutes: study,
    breakMinutes: rest,
    startedAt: t0,
    clockOffset: offset,
  );

  group('BreakTimerConfig', () {
    test('đọc DTO hub; tính lệch đồng hồ theo serverNow', () {
      final c = BreakTimerConfig.tryParse({
        'sessionId': 's-1',
        'running': true,
        'studyMinutes': 25,
        'breakMinutes': 5,
        'startedAt': t0.toIso8601String(),
        'serverNow': t0.add(const Duration(seconds: 30)).toIso8601String(),
      }, receivedAt: t0)!;
      expect(c.running, isTrue);
      expect(c.clockOffset, const Duration(seconds: 30));
      // Máy chậm 30 giây: lúc máy chỉ t0 thì server đã đi được 30 giây.
      expect(
        c.statusAt(t0).remaining,
        const Duration(minutes: 24, seconds: 30),
      );
    });

    test('dừng / dữ liệu hỏng', () {
      final stopped = BreakTimerConfig.tryParse({
        'running': false,
        'studyMinutes': 25,
        'breakMinutes': 5,
        'startedAt': null,
        'serverNow': t0.toIso8601String(),
      }, receivedAt: t0)!;
      expect(stopped.statusAt(t0).phase, BreakPhase.idle);
      expect(stopped.upcoming(t0), isEmpty);
      expect(BreakTimerConfig.tryParse('x', receivedAt: t0), isNull);
      expect(
        BreakTimerConfig.tryParse({
          'running': true,
          'studyMinutes': 25,
          'breakMinutes': 5,
        }, receivedAt: t0),
        isNull,
      );
    });

    test('pha học → nghỉ → học, lặp theo chu kỳ', () {
      final c = running();
      expect(
        c.statusAt(t0),
        const BreakStatus(BreakPhase.study, Duration(minutes: 25), 0),
      );
      expect(
        c.statusAt(t0.add(const Duration(minutes: 24, seconds: 59))).phase,
        BreakPhase.study,
      );
      expect(
        c.statusAt(t0.add(const Duration(minutes: 25))),
        const BreakStatus(BreakPhase.rest, Duration(minutes: 5), 0),
      );
      expect(
        c.statusAt(t0.add(const Duration(minutes: 31))),
        const BreakStatus(BreakPhase.study, Duration(minutes: 24), 1),
      );
      // Máy nhanh hơn mốc bắt đầu một chút: coi như vừa bắt đầu.
      expect(
        c.statusAt(t0.subtract(const Duration(seconds: 2))).remaining,
        const Duration(minutes: 25),
      );
    });

    test('mốc hẹn thông báo kế tiếp xen kẽ nghỉ/học', () {
      final list = running().upcoming(
        t0.add(const Duration(minutes: 10)),
        count: 4,
      );
      expect(list, [
        BreakBoundary(t0.add(const Duration(minutes: 25)), BreakPhase.rest),
        BreakBoundary(t0.add(const Duration(minutes: 30)), BreakPhase.study),
        BreakBoundary(t0.add(const Duration(minutes: 55)), BreakPhase.rest),
        BreakBoundary(t0.add(const Duration(minutes: 60)), BreakPhase.study),
      ]);
    });

    test('formatCountdown làm tròn lên giây', () {
      expect(formatCountdown(const Duration(minutes: 25)), '25:00');
      expect(formatCountdown(const Duration(milliseconds: 59001)), '01:00');
      expect(formatCountdown(Duration.zero), '00:00');
      expect(formatCountdown(const Duration(hours: 1, seconds: 5)), '1:00:05');
    });
  });

  group('BreakTimerController', () {
    test(
      'đang mở app: hết học ⇒ reo + rung + màn nghỉ; hết nghỉ ⇒ reo, tắt',
      () {
        fakeAsync((async) {
          var now = t0;
          final alerts = FakeBreakAlerts();
          var haptics = 0;
          final c = BreakTimerController(
            alerts: alerts,
            haptic: () async => haptics++,
            now: () => now,
          )..apply(running(study: 1, rest: 1));
          expect(c.status.phase, BreakPhase.study);
          expect(c.showBreakScreen, isFalse);

          now = t0.add(const Duration(seconds: 61));
          async.elapse(const Duration(seconds: 1));
          expect(c.status.phase, BreakPhase.rest);
          expect(c.showBreakScreen, isTrue);
          expect(alerts.rung, [BreakPhase.rest]);
          expect(haptics, 1);

          now = t0.add(const Duration(seconds: 121));
          async.elapse(const Duration(seconds: 1));
          expect(c.status.phase, BreakPhase.study);
          expect(c.showBreakScreen, isFalse);
          expect(alerts.rung, [BreakPhase.rest, BreakPhase.study]);
          // Đang mở app thì không hẹn thông báo (tránh reo trùng).
          expect(alerts.scheduled, isEmpty);
          c.dispose();
        });
      },
    );

    test(
      'xuống nền ⇒ hẹn mốc kế tiếp, không reo trong app; lên lại ⇒ huỷ hẹn',
      () {
        fakeAsync((async) {
          var now = t0;
          final alerts = FakeBreakAlerts();
          var haptics = 0;
          final c = BreakTimerController(
            alerts: alerts,
            haptic: () async => haptics++,
            now: () => now,
          )..apply(running(study: 1, rest: 1));
          async.flushMicrotasks();

          c.setForeground(foreground: false);
          async.flushMicrotasks();
          expect(alerts.scheduled, hasLength(1));
          expect(
            alerts.scheduled.single.first,
            BreakBoundary(t0.add(const Duration(minutes: 1)), BreakPhase.rest),
          );

          now = t0.add(const Duration(seconds: 61));
          async.elapse(const Duration(seconds: 1));
          expect(alerts.rung, isEmpty);
          expect(haptics, 0);

          final cancelsBefore = alerts.cancelled;
          c.setForeground(foreground: true);
          async.flushMicrotasks();
          expect(alerts.cancelled, cancelsBefore + 1);
          expect(alerts.scheduled, hasLength(1));
          // Quay lại giữa giờ nghỉ ⇒ hiện màn nghỉ ngay.
          expect(c.showBreakScreen, isTrue);
          c.dispose();
        });
      },
    );

    test('dừng ⇒ hết tick, huỷ hẹn; đóng màn nghỉ sớm vẫn giữ đồng hồ', () {
      fakeAsync((async) {
        var now = t0.add(const Duration(minutes: 26));
        final alerts = FakeBreakAlerts();
        final c = BreakTimerController(
          alerts: alerts,
          haptic: () async {},
          now: () => now,
        )..apply(running());
        // Vào lớp giữa giờ nghỉ ⇒ màn nghỉ.
        expect(c.showBreakScreen, isTrue);
        c.dismissBreakScreen();
        expect(c.showBreakScreen, isFalse);
        expect(c.running, isTrue);

        c.apply(BreakTimerConfig.stopped);
        async.flushMicrotasks();
        expect(c.running, isFalse);
        expect(c.status.phase, BreakPhase.idle);
        now = now.add(const Duration(minutes: 10));
        async.elapse(const Duration(seconds: 5));
        expect(alerts.rung, isEmpty);
        expect(alerts.cancelled, greaterThan(0));
        c.dispose();
      });
    });
  });

  group('Đợt 10 — chuông hết giờ', () {
    test('đổi pha khi đang mở app ⇒ nhấp nháy 6 giây rồi thôi', () {
      fakeAsync((async) {
        var now = t0;
        final c = BreakTimerController(
          alerts: FakeBreakAlerts(),
          haptic: () async {},
          now: () => now,
        )..apply(running(study: 1, rest: 1));
        expect(c.flashing, isFalse);
        now = t0.add(const Duration(seconds: 61));
        async.elapse(const Duration(seconds: 1));
        expect(c.flashing, isTrue);
        async.elapse(const Duration(seconds: 6));
        expect(c.flashing, isFalse);
        c.dispose();
      });
    });

    test('đổi pha lúc ở nền ⇒ mở lại app thì nhấp nháy', () {
      fakeAsync((async) {
        var now = t0;
        final c =
            BreakTimerController(
                alerts: FakeBreakAlerts(),
                haptic: () async {},
                now: () => now,
              )
              ..apply(running(study: 1, rest: 1))
              ..setForeground(foreground: false);
        now = t0.add(const Duration(seconds: 70));
        c.setForeground(foreground: true);
        expect(c.showBreakScreen, isTrue);
        expect(c.flashing, isTrue);
        c.dispose();
      });
    });

    test('thiếu quyền ⇒ alertIssues; Cho phép ⇒ xin quyền và kiểm lại', () {
      fakeAsync((async) {
        final alerts = FakeBreakAlerts()
          ..missing = {
            BreakAlertIssue.notifications,
            BreakAlertIssue.exactAlarm,
          };
        final c = BreakTimerController(
          alerts: alerts,
          haptic: () async {},
          now: () => t0,
        );
        async.flushMicrotasks();
        // Chưa dùng đồng hồ ⇒ không hỏi quyền giữa buổi.
        expect(c.alertIssues, isEmpty);
        c.apply(running());
        async.flushMicrotasks();
        expect(c.alertIssues, {
          BreakAlertIssue.notifications,
          BreakAlertIssue.exactAlarm,
        });
        c.fixAlertIssue(BreakAlertIssue.notifications).ignore();
        async.flushMicrotasks();
        expect(alerts.fixed, [BreakAlertIssue.notifications]);
        expect(c.alertIssues, {BreakAlertIssue.exactAlarm});
        c.dispose();
      });
    });
  });

  group('BreakTimerController — sau review', () {
    test('lớp không dùng đồng hồ ⇒ không đụng thông báo (không xin quyền)', () {
      fakeAsync((async) {
        final alerts = FakeBreakAlerts();
        final c =
            BreakTimerController(
                alerts: alerts,
                haptic: () async {},
                now: () => t0,
              )
              ..apply(BreakTimerConfig.stopped)
              ..setForeground(foreground: false)
              ..setForeground(foreground: true);
        async.flushMicrotasks();
        c.dispose();
        async.flushMicrotasks();
        expect(alerts.cancelled, 0);
        expect(alerts.scheduled, isEmpty);
      });
    });

    test('chỉ hẹn mốc trước khi hết cửa sổ lớp', () {
      fakeAsync((async) {
        final alerts = FakeBreakAlerts();
        final c =
            BreakTimerController(
                alerts: alerts,
                haptic: () async {},
                now: () => t0,
                notifyUntil: t0.add(const Duration(minutes: 40)),
              )
              ..apply(running())
              ..setForeground(foreground: false);
        async.flushMicrotasks();
        // 25 (nghỉ), 30 (học) trước 40 phút; 55 trở đi bị bỏ.
        expect(alerts.scheduled.last.map((b) => b.at), [
          t0.add(const Duration(minutes: 25)),
          t0.add(const Duration(minutes: 30)),
        ]);
        c.dispose();
      });
    });

    test('gói tới trễ (số hiệu nhỏ hơn) bị bỏ', () {
      fakeAsync((async) {
        final c = BreakTimerController(
          alerts: FakeBreakAlerts(),
          haptic: () async {},
          now: () => t0,
        );
        final stop = BreakTimerConfig.tryParse({
          'running': false,
          'studyMinutes': 25,
          'breakMinutes': 5,
          'serverNow': t0.toIso8601String(),
          'revision': 2,
        }, receivedAt: t0)!;
        final lateStart = BreakTimerConfig(
          running: true,
          studyMinutes: 25,
          breakMinutes: 5,
          startedAt: t0,
          revision: 1,
        );
        c
          ..apply(stop)
          ..apply(lateStart);
        expect(c.running, isFalse);
        expect(c.config.revision, 2);
        c.dispose();
      });
    });
  });

  group('Cảm xúc + mức hiểu bài', () {
    ClassReaction r(ReactionKind k, DateTime at) =>
        ClassReaction(kind: k, fromUserId: 'u', at: at);

    test('chưa có tín hiệu ⇒ null; giơ/hạ tay không ảnh hưởng mức hiểu', () {
      expect(UnderstandingMeter.levelAt(const [], t0), isNull);
      expect(
        UnderstandingMeter.levelAt([r(ReactionKind.raiseHand, t0)], t0),
        isNull,
      );
    });

    test(
      'làm trơn: 1 "Đã hiểu" ≈ 67 %, 1 "Chậm lại" ≈ 33 %; cũ hơn 5 phút bị bỏ',
      () {
        expect(
          UnderstandingMeter.levelAt([r(ReactionKind.understood, t0)], t0),
          closeTo(2 / 3, 1e-9),
        );
        expect(
          UnderstandingMeter.levelAt([r(ReactionKind.slowDown, t0)], t0),
          closeTo(1 / 3, 1e-9),
        );
        expect(
          UnderstandingMeter.levelAt([
            r(ReactionKind.slowDown, t0.subtract(const Duration(minutes: 6))),
          ], t0),
          isNull,
        );
      },
    );

    test('tín hiệu mới nặng hơn tín hiệu cũ (nửa đời 90 giây)', () {
      final level = UnderstandingMeter.levelAt([
        r(ReactionKind.slowDown, t0.subtract(const Duration(seconds: 180))),
        r(ReactionKind.understood, t0),
      ], t0)!;
      // Chậm lại cũ còn trọng số 0,25 ⇒ (1+1)/(1+0,25+2).
      expect(level, closeTo(2 / 3.25, 1e-9));
    });

    test(
      'controller: giơ tay/hạ tay, đếm, phát bong bóng (trừ hạ tay)',
      () async {
        final c = ReactionsController(now: () => t0);
        final floated = <ReactionKind>[];
        final sub = c.floating.listen((e) => floated.add(e.kind));
        c
          ..receive(r(ReactionKind.understood, t0))
          ..receive(r(ReactionKind.raiseHand, t0));
        expect(c.handRaised, isTrue);
        c.receive(r(ReactionKind.lowerHand, t0));
        expect(c.handRaised, isFalse);
        await Future<void>.delayed(Duration.zero);
        expect(floated, [ReactionKind.understood, ReactionKind.raiseHand]);
        expect(c.countOf(ReactionKind.understood), 1);
        c.sent(ReactionKind.raiseHand);
        expect(c.handRaised, isTrue);
        await sub.cancel();
        c.dispose();
      },
    );

    test('đọc sự kiện ReactionReceived', () {
      final e = ClassReaction.tryParse({
        'sessionId': 's-1',
        'fromUserId': 'peer-1',
        'kind': 'slow_down',
        'at': t0.toIso8601String(),
      }, receivedAt: t0)!;
      expect(e.kind, ReactionKind.slowDown);
      expect(
        ClassReaction.tryParse({
          'kind': 'bomb',
          'fromUserId': 'x',
        }, receivedAt: t0),
        isNull,
      );
    });
  });
}
