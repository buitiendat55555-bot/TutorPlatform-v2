@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';

import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

import '../support/classroom_harness.dart';
import '../support/fake_webrtc.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';

/// Ảnh sảnh phòng học, hộp giải thích quyền, phòng video, bảng trắng
/// (390x844, sáng + tối). Khung video là hình giữ chỗ vì flutter_test không có
/// WebRTC; ảnh thật trên emulator nằm ở `emulator-*.png` (nếu có).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots
const _out = '../../../docs/screenshots/phase-6';

Map<String, Object?> _stroke(
  String id,
  String tool,
  String color,
  List<List<double>> points, {
  int width = 3,
  String? text,
}) => {
  'sessionId': 's-1',
  'userId': 'peer-1',
  'stroke': {
    'id': id,
    'tool': tool,
    'color': color,
    'width': width,
    'points': points,
    'text': text,
  },
};

// Khung giữ chỗ cho video (đúng tông giao diện, không màu lạ).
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
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<ClassroomHarness> open(
      WidgetTester tester,
      ClassroomHarness h,
    ) async {
      await pumpApp(
        tester,
        backend: h.backend,
        location: '/phong-hoc/s-1',
        extra: h.overrides,
        brightness: brightness,
        settle: false,
      );
      await pumpFrames(tester);
      return h;
    }

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    Future<void> enter(WidgetTester tester, ClassroomHarness h) async {
      await tester.tap(find.text('Vào lớp'));
      await pumpFrames(tester, 10);
      h.hub.emit('PeerJoined', [
        {'sessionId': 's-1', 'userId': 'peer-1', 'fullName': 'Nguyễn Thị Hoa'},
      ]);
      await pumpFrames(tester, 10);
      h.port.onRemoteStream!(FakeStream(id: 'remote'));
      await pumpFrames(tester);
      // Chờ thông báo thoáng qua tự tắt để không che ảnh.
      await tester.pump(const Duration(seconds: 6));
      await pumpFrames(tester);
    }

    testApp('phong-hoc-sanh $suffix', (tester) async {
      final h = ClassroomHarness(
        videoView: _video,
        camera: PermissionResult.denied,
        microphone: PermissionResult.denied,
      );
      await open(tester, h);
      await shot('phong-hoc-sanh');
    });

    testApp('phong-hoc-sanh-dem-nguoc $suffix', (tester) async {
      final h = ClassroomHarness(
        videoView: _video,
        canJoinNow: false,
        now: classroomFrom.subtract(const Duration(minutes: 7, seconds: 12)),
      );
      await open(tester, h);
      await shot('phong-hoc-sanh-dem-nguoc');
    });

    testApp('phong-hoc-quyen $suffix', (tester) async {
      final h = ClassroomHarness(
        videoView: _video,
        camera: PermissionResult.denied,
        microphone: PermissionResult.denied,
      );
      await open(tester, h);
      await tester.ensureVisible(find.text('Cho phép'));
      await tester.pump();
      await tester.tap(find.text('Cho phép'));
      await pumpFrames(tester);
      await shot('phong-hoc-quyen');
    });

    testApp('phong-hoc-tu-choi $suffix', (tester) async {
      final h = ClassroomHarness(
        videoView: _video,
        camera: PermissionResult.permanentlyDenied,
        microphone: PermissionResult.permanentlyDenied,
      );
      await open(tester, h);
      await shot('phong-hoc-tu-choi');
    });

    testApp('phong-hoc-video $suffix', (tester) async {
      final h = await open(tester, ClassroomHarness(videoView: _video));
      await enter(tester, h);
      await shot('phong-hoc-video');
    });

    testApp('phong-hoc-bang $suffix', (tester) async {
      final h = await open(tester, ClassroomHarness(videoView: _video));
      await enter(tester, h);
      await tester.tap(find.text('Bảng trắng'));
      await pumpFrames(tester);
      h.hub
        ..emit('StrokeDrawn', [
          _stroke('a', 'pen', '#1B1F23', [
            [0.08, 0.7],
            [0.14, 0.52],
            [0.2, 0.7],
            [0.26, 0.52],
            [0.32, 0.7],
          ]),
        ])
        ..emit('StrokeDrawn', [
          _stroke('b', 'rect', '#0F5C4D', [
            [0.45, 0.18],
            [0.9, 0.5],
          ]),
        ])
        ..emit('StrokeDrawn', [
          _stroke('c', 'ellipse', '#C2612C', [
            [0.55, 0.58],
            [0.8, 0.88],
          ]),
        ])
        ..emit('StrokeDrawn', [
          _stroke(
            'd',
            'text',
            '#1F5FA8',
            [
              [0.08, 0.12],
            ],
            width: 26,
            text: 'x² + 2x + 1',
          ),
        ])
        ..emit('StrokeDrawn', [
          _stroke('e', 'highlighter', '#D9A21B', [
            [0.08, 0.3],
            [0.38, 0.3],
          ], width: 22),
        ]);
      await pumpFrames(tester);
      await shot('phong-hoc-bang');
    });
  }
}
