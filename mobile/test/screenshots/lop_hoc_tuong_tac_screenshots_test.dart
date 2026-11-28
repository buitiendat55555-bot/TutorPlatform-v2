@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

import '../support/classroom_harness.dart';
import '../support/fake_webrtc.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';

/// Ảnh Đợt 1 — lớp học tương tác (390x844, sáng + tối): đồng hồ giải lao nổi,
/// bảng cài đặt của gia sư, màn giải lao + bài tập mắt, thanh phản hồi của học
/// viên, bong bóng cảm xúc + thanh mức hiểu bài của gia sư.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/lop_hoc_tuong_tac_screenshots_test.dart
const _out = '../../../docs/screenshots/lop-hoc-tuong-tac';

Widget _video(
  BuildContext context,
  MediaStreamHandle? stream, {
  bool mirror = false,
}) => ColoredBox(
  color: Theme.of(context).colorScheme.primary
      .withValues(alpha: mirror ? 0.25 : 0.12),
);

final DateTime _now = classroomStart.subtract(const Duration(minutes: 5));

Map<String, Object?> _timer(DateTime startedAt) => {
  'sessionId': 's-1',
  'running': true,
  'studyMinutes': 25,
  'breakMinutes': 5,
  'startedAt': startedAt.toIso8601String(),
  'setByUserId': 'peer-1',
  'serverNow': _now.toIso8601String(),
};

Map<String, Object?> _reaction(String kind) => {
  'sessionId': 's-1',
  'fromUserId': 'peer-1',
  'kind': kind,
  'at': _now.toIso8601String(),
};

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<ClassroomHarness> enter(
      WidgetTester tester, {
      String role = 'Student',
    }) async {
      final h = ClassroomHarness(videoView: _video, role: role);
      await pumpApp(
        tester,
        backend: h.backend,
        location: '/phong-hoc/s-1',
        extra: h.overrides,
        brightness: brightness,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.tap(find.text('Vào lớp'));
      await pumpFrames(tester, 10);
      h.hub.emit('PeerJoined', [
        {'sessionId': 's-1', 'userId': 'peer-1', 'fullName': 'Nguyễn Thị Hoa'},
      ]);
      await pumpFrames(tester, 10);
      h.port.onRemoteStream!(FakeStream(id: 'remote'));
      await pumpFrames(tester);
      await tester.pump(const Duration(seconds: 6));
      await pumpFrames(tester);
      return h;
    }

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    testApp('hoc-vien-dong-ho-va-phan-hoi $suffix', (tester) async {
      final h = await enter(tester);
      h.hub.emit('BreakTimerChanged', [
        _timer(_now.subtract(const Duration(minutes: 7, seconds: 18))),
      ]);
      await pumpFrames(tester);
      await tester.tap(find.bySemanticsLabel('Giơ tay'));
      await pumpFrames(tester);
      await shot('hoc-vien-dong-ho-va-phan-hoi');
    });

    testApp('hoc-vien-man-giai-lao $suffix', (tester) async {
      final h = await enter(tester);
      h.hub.emit('BreakTimerChanged', [
        _timer(_now.subtract(const Duration(minutes: 26, seconds: 40))),
      ]);
      await pumpFrames(tester);
      await shot('hoc-vien-man-giai-lao');
    });

    testApp('gia-su-ghi-loi-giang $suffix', (tester) async {
      final h = await enter(tester, role: 'Tutor');
      await tester.tap(find.byTooltip('Ghi lời giảng'));
      await pumpFrames(tester);
      h.hub.emit('ReactionReceived', [_reaction('slow_down')]);
      await pumpFrames(tester, 3);
      await shot('gia-su-ghi-loi-giang');
      await pumpFrames(tester, 25);
    });

    testApp('gia-su-cai-dong-ho $suffix', (tester) async {
      await enter(tester, role: 'Tutor');
      await tester.tap(find.byTooltip('Đồng hồ giải lao'));
      await pumpFrames(tester, 8);
      await shot('gia-su-cai-dong-ho');
    });

    testApp('gia-su-cam-xuc-va-muc-hieu $suffix', (tester) async {
      final h = await enter(tester, role: 'Tutor');
      h.hub.emit('BreakTimerChanged', [
        _timer(_now.subtract(const Duration(minutes: 12, seconds: 5))),
      ]);
      for (final k in ['understood', 'understood', 'slow_down', 'raise_hand']) {
        h.hub.emit('ReactionReceived', [_reaction(k)]);
        await tester.pump(const Duration(milliseconds: 120));
      }
      await pumpFrames(tester, 3);
      await shot('gia-su-cam-xuc-va-muc-hieu');
      // Chờ bong bóng tự tắt trước khi gỡ cây widget.
      await pumpFrames(tester, 25);
    });
  }
}
