import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/break_timer.dart';

import '../../support/classroom_harness.dart';
import '../../support/pump_app.dart';

/// Đồng hồ giải lao + thả cảm xúc trong phòng học (Đợt 1).
Future<void> _enterRoom(WidgetTester tester, ClassroomHarness h) async {
  await pumpApp(
    tester,
    backend: h.backend,
    location: '/phong-hoc/s-1',
    extra: h.overrides,
    settle: false,
  );
  await pumpFrames(tester);
  await tester.tap(find.text('Vào lớp'));
  await pumpFrames(tester, 10);
}

/// Giờ máy trong harness: 5 phút trước giờ học.
final DateTime _now = classroomStart.subtract(const Duration(minutes: 5));

Map<String, Object?> _timer({
  required DateTime startedAt,
  int study = 25,
  int rest = 5,
  bool running = true,
}) => {
  'sessionId': 's-1',
  'running': running,
  'studyMinutes': study,
  'breakMinutes': rest,
  'startedAt': running ? startedAt.toIso8601String() : null,
  'setByUserId': 'peer-1',
  'serverNow': _now.toIso8601String(),
};

List<({String method, List<Object> args})> _calls(
  ClassroomHarness h,
  String method,
) => h.hub.invocations.where((i) => i.method == method).toList();

void main() {
  group('Học viên', () {
    testApp('thanh phản hồi: giơ tay ⇒ SendReaction, nút thành "Hạ tay"', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _enterRoom(tester, h);
      expect(find.bySemanticsLabel('Đã hiểu'), findsOneWidget);
      expect(find.bySemanticsLabel('Chậm lại'), findsOneWidget);
      // Học viên không có nút đặt đồng hồ.
      expect(find.byTooltip('Công cụ lớp'), findsNothing);

      await tester.tap(find.bySemanticsLabel('Giơ tay'));
      await pumpFrames(tester);
      final sent = _calls(h, 'SendReaction').single;
      expect(sent.args, ['s-1', 'raise_hand']);
      expect(find.bySemanticsLabel('Hạ tay'), findsOneWidget);

      await tester.tap(find.bySemanticsLabel('Đã hiểu'));
      await pumpFrames(tester);
      expect(_calls(h, 'SendReaction').last.args, ['s-1', 'understood']);
    });

    testApp('gia sư bật đồng hồ ⇒ đồng hồ nổi hiện ở góc, chạm xem chu kỳ', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _enterRoom(tester, h);
      expect(find.text('Đang học'), findsNothing);

      h.hub.emit('BreakTimerChanged', [_timer(startedAt: _now)]);
      await pumpFrames(tester);
      expect(find.text('25:00'), findsOneWidget);
      expect(find.text('Đang học'), findsOneWidget);

      // Kéo được: vị trí đổi theo cử chỉ.
      final chip = find.text('25:00');
      final before = tester.getTopLeft(chip);
      await tester.drag(chip, const Offset(-60, 120));
      await pumpFrames(tester);
      expect(tester.getTopLeft(chip), isNot(before));

      await tester.tap(chip);
      await pumpFrames(tester);
      expect(
        find.textContaining('Gia sư đặt 25 phút học, 5 phút nghỉ'),
        findsOneWidget,
      );
      expect(find.text('Bắt đầu'), findsNothing);
    });

    testApp('vào giữa giờ nghỉ ⇒ màn giải lao + bài tập mắt; quay lại lớp', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _enterRoom(tester, h);
      // Bắt đầu 27 phút trước ⇒ đang nghỉ, còn 3 phút.
      h.hub.emit('BreakTimerChanged', [
        _timer(startedAt: _now.subtract(const Duration(minutes: 27))),
      ]);
      await pumpFrames(tester);
      expect(find.text('Giải lao'), findsWidgets);
      expect(find.text('Còn 03:00 rồi học tiếp'), findsOneWidget);
      expect(find.text('Nhìn xa'), findsOneWidget);
      expect(find.text('Bài 1/4'), findsOneWidget);

      await tester.tap(find.text('Bài tiếp'));
      await pumpFrames(tester);
      expect(find.text('Chớp mắt chậm'), findsOneWidget);

      await tester.tap(find.text('Quay lại lớp'));
      await pumpFrames(tester);
      expect(find.text('Nhìn xa'), findsNothing);
      expect(find.text('Chớp mắt chậm'), findsNothing);
      // Đồng hồ vẫn chạy ở góc.
      expect(find.text('03:00'), findsOneWidget);
    });

    testApp('Đợt 10: thiếu quyền thông báo ⇒ thẻ hướng dẫn, Cho phép ⇒ xin', (
      tester,
    ) async {
      final h = ClassroomHarness();
      h.alerts.missing = {BreakAlertIssue.notifications};
      await _enterRoom(tester, h);
      h.hub.emit('BreakTimerChanged', [_timer(startedAt: _now)]);
      await pumpFrames(tester);
      expect(
        find.text('Chuông hết giờ có thể không reo khi bạn rời app'),
        findsOneWidget,
      );
      await tester.tap(find.text('Cho phép'));
      await pumpFrames(tester);
      expect(h.alerts.fixed, [BreakAlertIssue.notifications]);
      expect(
        find.text('Chuông hết giờ có thể không reo khi bạn rời app'),
        findsNothing,
      );
    });

    testApp('gia sư dừng đồng hồ ⇒ đồng hồ nổi biến mất', (tester) async {
      final h = ClassroomHarness();
      await _enterRoom(tester, h);
      h.hub.emit('BreakTimerChanged', [_timer(startedAt: _now)]);
      await pumpFrames(tester);
      expect(find.text('25:00'), findsOneWidget);
      h.hub.emit('BreakTimerChanged', [
        _timer(startedAt: _now, running: false),
      ]);
      await pumpFrames(tester);
      expect(find.text('25:00'), findsNothing);
    });
  });

  group('Gia sư', () {
    testApp('đặt đồng hồ: chọn 1/1 thử nhanh rồi Bắt đầu ⇒ SetBreakTimer', (
      tester,
    ) async {
      final h = ClassroomHarness(role: 'Tutor');
      await _enterRoom(tester, h);
      await openClassTool(tester, 'Đồng hồ giải lao');
      await pumpFrames(tester);
      expect(find.text('25 phút'), findsOneWidget);

      await tester.tap(find.text('1 / 1 · thử nhanh'));
      await pumpFrames(tester);
      expect(find.text('1 phút'), findsNWidgets(2));
      await tester.tap(find.byTooltip('Tăng Học'));
      await pumpFrames(tester);
      expect(find.text('5 phút'), findsOneWidget);
      await tester.tap(find.byTooltip('Giảm Học'));
      await pumpFrames(tester);

      await tester.tap(find.text('Bắt đầu'));
      await pumpFrames(tester);
      final call = _calls(h, 'SetBreakTimer').single;
      expect(call.args.first, 's-1');
      expect(call.args[1], {'studyMinutes': 1, 'breakMinutes': 1});
    });

    testApp('đồng hồ đang chạy: sheet có Đặt lại và Dừng ⇒ StopBreakTimer', (
      tester,
    ) async {
      final h = ClassroomHarness(role: 'Tutor');
      await _enterRoom(tester, h);
      h.hub.emit('BreakTimerChanged', [_timer(startedAt: _now)]);
      await pumpFrames(tester);
      await tester.tap(find.text('25:00'));
      await pumpFrames(tester);
      expect(find.text('Đặt lại từ đầu'), findsOneWidget);
      await tester.tap(find.text('Dừng đồng hồ'));
      await pumpFrames(tester);
      expect(_calls(h, 'StopBreakTimer'), hasLength(1));
    });

    testApp('nhận cảm xúc ⇒ bong bóng bay lên, thanh mức hiểu, giơ tay', (
      tester,
    ) async {
      final h = ClassroomHarness(role: 'Tutor');
      await _enterRoom(tester, h);
      expect(find.text('Chưa có tín hiệu'), findsOneWidget);
      // Đợt 12: nhãn không bị ép vào 52 dp rồi cắt thành "Chưa…".
      expect(
        tester.getSize(find.text('Chưa có tín hiệu')).width,
        greaterThan(52),
      );
      // Gia sư không có thanh thả cảm xúc.
      expect(find.bySemanticsLabel('Chậm lại'), findsNothing);

      h.hub.emit('ReactionReceived', [
        {
          'sessionId': 's-1',
          'fromUserId': 'peer-1',
          'kind': 'understood',
          'at': _now.toIso8601String(),
        },
      ]);
      await tester.pump();
      await tester.pump(const Duration(milliseconds: 100));
      expect(find.text('Đã hiểu'), findsOneWidget);
      expect(find.text('67%'), findsOneWidget);

      // Bong bóng tự biến mất sau ~1,8 giây.
      await pumpFrames(tester, 25);
      expect(find.text('Đã hiểu'), findsNothing);

      h.hub.emit('ReactionReceived', [
        {
          'sessionId': 's-1',
          'fromUserId': 'peer-1',
          'kind': 'raise_hand',
          'at': _now.toIso8601String(),
        },
      ]);
      await pumpFrames(tester, 25);
      expect(find.text('Nguyễn Thị Hoa đang giơ tay'), findsOneWidget);
      await tester.tap(find.text('Nguyễn Thị Hoa đang giơ tay'));
      await pumpFrames(tester);
      expect(_calls(h, 'SendReaction').single.args, ['s-1', 'lower_hand']);
      expect(find.text('Nguyễn Thị Hoa đang giơ tay'), findsNothing);
    });
  });

  testApp('chữ 1.3x: thanh phản hồi và đồng hồ nổi không tràn', (tester) async {
    tester.platformDispatcher.textScaleFactorTestValue = 1.3;
    addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
    final h = ClassroomHarness();
    await _enterRoom(tester, h);
    h.hub.emit('BreakTimerChanged', [_timer(startedAt: _now)]);
    await pumpFrames(tester);
    expect(tester.takeException(), isNull);
    final size = tester.getSize(find.bySemanticsLabel('Giơ tay'));
    expect(size.height, greaterThanOrEqualTo(48));
    expect(find.byType(Material), findsWidgets);
  });
}
