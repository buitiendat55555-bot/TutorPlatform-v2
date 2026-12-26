@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

import '../support/attendance_fixtures.dart';
import '../support/classroom_harness.dart';
import '../support/fake_webrtc.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';

/// Ảnh nhắc treo máy (ADR 0030, 390x844, sáng + tối): bảng cài đặt và cảnh báo
/// của gia sư, dải thông báo và các lời nhắc của học viên.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/nhac_treo_may_screenshots_test.dart
const _out = '../../../docs/screenshots/nhac-treo-may';

Widget _video(
  BuildContext context,
  MediaStreamHandle? stream, {
  bool mirror = false,
}) => ColoredBox(
  color: Theme.of(context).colorScheme.primary
      .withValues(alpha: mirror ? 0.25 : 0.12),
);

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    Future<ClassroomHarness> enter(
      WidgetTester tester, {
      required String role,
      required Map<String, Object?> watch,
      List<Map<String, Object?>> students = const [],
      DateTime Function()? clock,
    }) async {
      final tutor = role == 'Tutor';
      final h = ClassroomHarness(
        videoView: _video,
        role: role,
        group: tutor,
        clock: clock,
      )..multiPort = true;
      FakeAttendanceServer(
        h,
        watch: watch,
        students: students,
        participants: tutor
            ? [('lan', 'Trần Lan'), ('minh', 'Lê Minh')]
            : [('peer-1', 'Nguyễn Thị Hoa')],
      );
      await pumpApp(
        tester,
        backend: h.backend,
        location: '/phong-hoc/s-1',
        extra: h.overrides,
        brightness: dark ? Brightness.dark : Brightness.light,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.tap(find.text('Vào lớp'));
      await pumpFrames(tester, 10);
      for (final p in h.ports) {
        p.onRemoteStream?.call(FakeStream(id: 'remote'));
      }
      await pumpFrames(tester, 10);
      return h;
    }

    testApp('gia-su-cai-dat $suffix', (tester) async {
      await enter(tester, role: 'Tutor', watch: attendanceWatchJson());
      await openClassTool(tester, 'Nhắc treo máy');
      await pumpFrames(tester, 10);
      await shot('gia-su-cai-dat');
    });

    testApp('gia-su-canh-bao $suffix', (tester) async {
      await enter(
        tester,
        role: 'Tutor',
        watch: attendanceWatchJson(camera: 15, idle: 10, appExit: true),
        students: [
          studentAttendanceJson('lan', camera: 'away', cameraSeconds: 960),
          studentAttendanceJson('minh', leftApp: true, leftSeconds: 130),
        ],
      );
      await tester.pump(const Duration(seconds: 6));
      await shot('gia-su-canh-bao');
      await tester.tap(find.text('Xem'));
      await pumpFrames(tester, 10);
      await shot('gia-su-danh-sach');
    });

    testApp('hoc-vien $suffix', (tester) async {
      var now = classroomStart;
      await enter(
        tester,
        role: 'Student',
        watch: attendanceWatchJson(camera: 15, idle: 10, appExit: true),
        clock: () => now,
      );
      await tester.pump(const Duration(seconds: 6));
      await shot('hoc-vien-thong-bao');
      await tester.tap(find.text('Em biết rồi'));
      now = now.add(const Duration(minutes: 9, seconds: 30));
      await tester.pump(const Duration(seconds: 5));
      await pumpFrames(tester, 10);
      await shot('hoc-vien-nhac-thao-tac');
      await tester.tap(find.bySemanticsLabel('Tắt camera'));
      now = now.add(const Duration(minutes: 14, seconds: 30));
      await tester.pump(const Duration(seconds: 5));
      await pumpFrames(tester, 10);
      await shot('hoc-vien-nhac-camera');
    });
  }
}
