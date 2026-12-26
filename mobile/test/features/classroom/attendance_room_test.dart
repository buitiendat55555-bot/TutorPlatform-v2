import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/haptics.dart';

import '../../support/attendance_fixtures.dart';
import '../../support/classroom_harness.dart';
import '../../support/pump_app.dart';

/// Nhắc treo máy (ADR 0030) trong phòng học, cả hai vai.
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

/// Cho đồng hồ của app chạy cùng nhịp với `tester.pump`.
class _Clock {
  DateTime now = classroomStart;

  Future<void> pass(WidgetTester tester, Duration d) async {
    const step = Duration(seconds: 5);
    for (var t = Duration.zero; t < d; t += step) {
      now = now.add(step);
      await tester.pump(step);
    }
  }
}

List<Map<Object?, Object?>> _reports(ClassroomHarness h) => [
  for (final i in h.hub.invocations)
    if (i.method == 'ReportAttendance') i.args[1] as Map<Object?, Object?>,
];

void main() {
  testApp('gia sư: đặt ngưỡng, chỉnh số phút, đổi, tắt', (tester) async {
    final h = ClassroomHarness(role: 'Tutor');
    FakeAttendanceServer(h, participants: [('peer-1', 'Nguyễn Thị Hoa')]);
    await _enterRoom(tester, h);
    await openClassTool(tester, 'Nhắc treo máy');
    expect(find.text('15 phút'), findsOneWidget);
    expect(find.text('10 phút'), findsOneWidget);
    expect(find.text('Học viên lúc này'), findsNothing);

    await tester.tap(find.byTooltip('Tăng số phút: Không có mặt trước camera'));
    await tester.pump();
    expect(find.text('20 phút'), findsOneWidget);
    await tester.tap(find.text('Bật nhắc'));
    await pumpFrames(tester);
    final set = h.hub.invocations.lastWhere(
      (i) => i.method == 'SetAttendanceWatch',
    );
    expect(set.args, [
      's-1',
      {'cameraMinutes': 20, 'idleMinutes': 10, 'appExit': true},
    ]);
    expect(find.text('Học viên lúc này'), findsOneWidget);
    expect(find.text('Chưa nhận được tín hiệu'), findsOneWidget);

    // Chưa đổi gì thì không lưu lại được; tắt một mục rồi lưu.
    FilledButton save() => tester.widget<FilledButton>(
      find.widgetWithText(FilledButton, 'Lưu thay đổi'),
    );
    expect(save().onPressed, isNull);
    await tester.tap(find.text('Không chạm vào màn hình'));
    await tester.pump();
    expect(save().onPressed, isNotNull);
    await tester.tap(find.text('Lưu thay đổi'));
    await pumpFrames(tester);
    expect(
      h.hub.invocations.lastWhere((i) => i.method == 'SetAttendanceWatch').args,
      [
        's-1',
        {'cameraMinutes': 20, 'idleMinutes': null, 'appExit': true},
      ],
    );

    await tester.tap(find.text('Tắt nhắc'));
    await pumpFrames(tester);
    expect(
      h.hub.invocations.lastWhere((i) => i.method == 'SetAttendanceWatch').args,
      [
        's-1',
        {'cameraMinutes': null, 'idleMinutes': null, 'appExit': false},
      ],
    );
    expect(find.text('Học viên lúc này'), findsNothing);
  });

  testApp('gia sư lớp nhóm: cảnh báo từng người, rung một lần, ẩn, báo lại '
      'khi có lý do mới, học viên rời thì hết', (tester) async {
    final h = ClassroomHarness(role: 'Tutor', group: true);
    FakeAttendanceServer(
      h,
      watch: attendanceWatchJson(camera: 15, idle: 10),
      participants: [('lan', 'Trần Lan'), ('minh', 'Lê Minh')],
    );
    await _enterRoom(tester, h);
    void report(Map<String, Object?> s) =>
        h.hub.emit('StudentAttendanceChanged', [s]);

    report(studentAttendanceJson('lan'));
    await pumpFrames(tester);
    expect(find.textContaining('có thể đang treo máy'), findsNothing);

    final before = AppHaptics.debugCount;
    final away = studentAttendanceJson(
      'lan',
      camera: 'away',
      cameraSeconds: 900,
    );
    report(away);
    await pumpFrames(tester);
    expect(find.text('Trần Lan có thể đang treo máy'), findsOneWidget);
    expect(find.text('Không thấy trước camera 15 phút'), findsOneWidget);
    report(away);
    await pumpFrames(tester);
    expect(AppHaptics.debugCount, before + 1);

    await tester.tap(find.byTooltip('Ẩn cảnh báo treo máy'));
    await pumpFrames(tester);
    expect(find.textContaining('có thể đang treo máy'), findsNothing);
    report(away);
    await pumpFrames(tester);
    expect(find.textContaining('có thể đang treo máy'), findsNothing);

    report(studentAttendanceJson('minh', idle: true, idleSeconds: 600));
    await pumpFrames(tester);
    expect(find.text('Lê Minh có thể đang treo máy'), findsOneWidget);
    report(
      studentAttendanceJson(
        'lan',
        camera: 'off',
        cameraSeconds: 1200,
        idle: true,
        idleSeconds: 660,
      ),
    );
    await pumpFrames(tester);
    expect(find.text('2 học viên có thể đang treo máy'), findsOneWidget);

    await tester.tap(find.text('Xem'));
    await pumpFrames(tester);
    expect(
      find.text(
        'Đang tắt camera, không thấy 20 phút\nKhông chạm màn hình 11 phút',
      ),
      findsOneWidget,
    );
    expect(find.text('Không chạm màn hình 10 phút'), findsOneWidget);
    await tester.tapAt(const Offset(20, 20));
    await pumpFrames(tester);

    h.hub.emit('PeerLeft', [
      {'sessionId': 's-1', 'userId': 'lan'},
    ]);
    await pumpFrames(tester);
    expect(find.text('Lê Minh có thể đang treo máy'), findsOneWidget);
  });

  testApp('học viên: được báo khi gia sư bật, nhắc trước, chạm là hết, để '
      'quá ngưỡng thì gửi báo cáo', (tester) async {
    final clock = _Clock();
    final h = ClassroomHarness(clock: () => clock.now);
    FakeAttendanceServer(h);
    await _enterRoom(tester, h);
    expect(find.text('Gia sư đã bật nhắc treo máy'), findsNothing);
    expect(_reports(h), isEmpty);

    h.hub.emit('AttendanceWatchChanged', [
      attendanceWatchJson(camera: 15, idle: 2),
    ]);
    await pumpFrames(tester);
    expect(find.text('Gia sư đã bật nhắc treo máy'), findsOneWidget);
    expect(find.textContaining('không gửi hay lưu ảnh'), findsOneWidget);
    expect(h.faces.calls, greaterThan(0));
    await tester.tap(find.text('Em biết rồi'));
    await pumpFrames(tester);
    expect(find.text('Gia sư đã bật nhắc treo máy'), findsNothing);

    await clock.pass(tester, const Duration(seconds: 65));
    expect(find.text('Em còn ở đó không?'), findsOneWidget);
    expect(_reports(h).last['idle'], isFalse);
    // Chạm bất kỳ đâu cũng tính.
    await tester.tapAt(const Offset(200, 420));
    await pumpFrames(tester);
    expect(find.text('Em còn ở đó không?'), findsNothing);

    await clock.pass(tester, const Duration(seconds: 125));
    expect(_reports(h).last['idle'], isTrue);
    await tester.tap(find.text('Em vẫn đang học'));
    await pumpFrames(tester);
    expect(_reports(h).last['idle'], isFalse);
    expect(find.text('Em còn ở đó không?'), findsNothing);

    // Gói đến trễ (số hiệu cũ) bị bỏ.
    h.hub.emit('AttendanceWatchChanged', [
      attendanceWatchJson(camera: 1, revision: 0),
    ]);
    await pumpFrames(tester);
    expect(find.text('Gia sư đã bật nhắc treo máy'), findsNothing);
  });

  testApp('học viên: tắt camera thì được nhắc và bật lại ngay từ lời nhắc', (
    tester,
  ) async {
    final clock = _Clock();
    final h = ClassroomHarness(clock: () => clock.now);
    FakeAttendanceServer(h, watch: attendanceWatchJson(camera: 1));
    await _enterRoom(tester, h);
    await tester.tap(find.text('Em biết rồi'));
    await pumpFrames(tester);
    await tester.tap(find.byTooltip('Tắt camera').last);
    await pumpFrames(tester);
    await clock.pass(tester, const Duration(seconds: 35));
    expect(find.text('Camera của em đang tắt'), findsOneWidget);
    await clock.pass(tester, const Duration(seconds: 30));
    expect(_reports(h).last['camera'], 'off');
    await tester.tap(find.widgetWithText(FilledButton, 'Bật camera'));
    await clock.pass(tester, const Duration(seconds: 15));
    expect(find.text('Camera của em đang tắt'), findsNothing);
    expect(_reports(h).last['camera'], 'ok');
  });

  testApp('gia sư: rời app dưới 10 giây thì thôi, quá thì báo và giữ cả khi '
      'học viên mất kết nối; quay lại thì hết', (tester) async {
    final clock = _Clock();
    final h = ClassroomHarness(role: 'Tutor', clock: () => clock.now);
    final server = FakeAttendanceServer(
      h,
      watch: attendanceWatchJson(appExit: true),
      participants: [('peer-1', 'Nguyễn Thị Hoa')],
    );
    await _enterRoom(tester, h);
    void report({required bool left}) => h.hub.emit(
      'StudentAttendanceChanged',
      [studentAttendanceJson('peer-1', leftApp: left)],
    );
    final alert = find.text('Nguyễn Thị Hoa có thể đang treo máy');

    report(left: true);
    await clock.pass(tester, const Duration(seconds: 5));
    expect(alert, findsNothing);
    report(left: false);
    await clock.pass(tester, const Duration(seconds: 15));
    expect(alert, findsNothing);

    final before = AppHaptics.debugCount;
    report(left: true);
    await clock.pass(tester, const Duration(seconds: 10));
    expect(alert, findsOneWidget);
    expect(find.text('Vừa rời khỏi app'), findsOneWidget);
    expect(AppHaptics.debugCount, before + 1);

    h.hub.emit('PeerLeft', [
      {'sessionId': 's-1', 'userId': 'peer-1'},
    ]);
    await clock.pass(tester, const Duration(minutes: 4));
    expect(alert, findsOneWidget);
    expect(find.text('Rời khỏi app 4 phút'), findsOneWidget);
    // Server cũng giữ báo cáo rời app khi học viên mất kết nối.
    server.students = [
      studentAttendanceJson('peer-1', leftApp: true, ageSeconds: 250),
    ];
    await tester.tap(find.text('Xem'));
    await pumpFrames(tester);
    expect(find.text('Rời khỏi app 4 phút'), findsNWidgets(2));

    h.hub.emit('PeerJoined', [
      {'sessionId': 's-1', 'userId': 'peer-1', 'fullName': 'Nguyễn Thị Hoa'},
    ]);
    await pumpFrames(tester);
    expect(alert, findsNothing);
  });

  testApp('học viên: chuyển sang app khác là gửi báo cáo ngay', (tester) async {
    final h = ClassroomHarness();
    FakeAttendanceServer(h, watch: attendanceWatchJson(appExit: true));
    await _enterRoom(tester, h);
    expect(find.textContaining('Rời khỏi app quá 10 giây'), findsOneWidget);
    expect(_reports(h).last['leftApp'], isFalse);
    [
      AppLifecycleState.inactive,
      AppLifecycleState.hidden,
      AppLifecycleState.paused,
    ].forEach(tester.binding.handleAppLifecycleStateChanged);
    await tester.pump();
    expect(_reports(h).last['leftApp'], isTrue);
    [
      AppLifecycleState.hidden,
      AppLifecycleState.inactive,
      AppLifecycleState.resumed,
    ].forEach(tester.binding.handleAppLifecycleStateChanged);
    await pumpFrames(tester);
    expect(_reports(h).last['leftApp'], isFalse);
  });
}
