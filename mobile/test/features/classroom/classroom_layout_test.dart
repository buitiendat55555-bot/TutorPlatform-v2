import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/router.dart';

import '../../support/attendance_fixtures.dart';
import '../../support/classroom_harness.dart';
import '../../support/live_quiz_fixtures.dart';
import '../../support/pump_app.dart';

/// Đợt 11: phòng học ở 360x800 với chữ phóng to 1.3 — không lỗi tràn, tiêu đề
/// thanh trên không bị cắt vì chữ trạng thái (chấm trạng thái đậu trên nút AI).
Future<ClassroomHarness> _open(
  WidgetTester tester, {
  String role = 'Student',
  bool group = false,
  Brightness brightness = Brightness.light,
  bool enter = true,
}) async {
  final h = ClassroomHarness(role: role, group: group);
  final container = await pumpApp(
    tester,
    backend: h.backend,
    extra: h.overrides,
    brightness: brightness,
    size: const Size(360, 800),
    settle: false,
  );
  tester.platformDispatcher.textScaleFactorTestValue = 1.3;
  addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
  container.read(routerProvider).go('/phong-hoc/s-1');
  await pumpFrames(tester);
  await pumpFrames(tester);
  if (enter) {
    await tester.tap(find.text('Vào lớp'));
    await pumpFrames(tester, 10);
  }
  return h;
}

void main() {
  for (final brightness in Brightness.values) {
    final mode = brightness.name;
    group('Phòng học 360x800, chữ 1.3 ($mode)', () {
      testApp('sảnh chờ', (tester) async {
        await _open(tester, brightness: brightness, enter: false);
        expect(tester.takeException(), isNull);
      });

      testApp('phòng 1-1 học viên', (tester) async {
        await _open(tester, brightness: brightness);
        expect(tester.takeException(), isNull);
        expect(find.text('Đã kết nối'), findsNothing);
        expect(find.bySemanticsLabel('Đã kết nối'), findsWidgets);
      });

      testApp('lớp nhóm gia sư', (tester) async {
        await _open(tester, role: 'Tutor', group: true, brightness: brightness);
        expect(tester.takeException(), isNull);
      });

      testApp('nhắc treo máy: học viên', (tester) async {
        final h = await _open(tester, brightness: brightness);
        h.hub.emit('AttendanceWatchChanged', [
          attendanceWatchJson(camera: 15, idle: 10, appExit: true),
        ]);
        await pumpFrames(tester);
        expect(tester.takeException(), isNull);
        expect(find.text('Em biết rồi'), findsOneWidget);
      });

      testApp('nhắc treo máy: cảnh báo và bảng cài đặt của gia sư', (
        tester,
      ) async {
        final h = await _open(
          tester,
          role: 'Tutor',
          group: true,
          brightness: brightness,
        );
        h.hub
          ..emit('AttendanceWatchChanged', [
            attendanceWatchJson(camera: 15, idle: 10),
          ])
          ..emit('StudentAttendanceChanged', [
            studentAttendanceJson(
              'lan',
              camera: 'off',
              cameraSeconds: 900,
              idle: true,
              idleSeconds: 600,
            ),
          ]);
        await pumpFrames(tester);
        expect(tester.takeException(), isNull);
        await tester.tap(find.text('Xem'));
        await pumpFrames(tester);
        expect(tester.takeException(), isNull);
        expect(find.text('Tắt nhắc'), findsOneWidget);
      });

      testApp('giải lao + kiểm tra nhanh', (tester) async {
        final h = await _open(tester, brightness: brightness);
        h.hub.emit('LiveQuizStarted', [
          liveQuizJson(startIn: const Duration(seconds: -6)),
        ]);
        await pumpFrames(tester, 3);
        expect(tester.takeException(), isNull);
        expect(find.text('Kiểm tra nhanh'), findsOneWidget);
      });
    });
  }
}
