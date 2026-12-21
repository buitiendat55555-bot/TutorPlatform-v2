import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/media_widgets.dart';

import '../../support/classroom_harness.dart';
import '../../support/fake_http.dart';
import '../../support/fake_webrtc.dart';
import '../../support/pump_app.dart';

Future<void> _open(WidgetTester tester, ClassroomHarness h) => pumpApp(
  tester,
  backend: h.backend,
  location: '/phong-hoc/s-1',
  extra: h.overrides,
  settle: false,
).then((_) => pumpFrames(tester));

/// Font Ahem của flutter_test rất rộng nên nội dung dài hơn máy thật: cuộn tới
/// phần tử trước khi bấm.
Future<void> _tapScrolled(WidgetTester tester, String text) async {
  await tester.ensureVisible(find.text(text));
  await tester.pump();
  await tester.tap(find.text(text));
}

Future<void> _enter(WidgetTester tester) async {
  await tester.tap(find.text('Vào lớp'));
  await pumpFrames(tester, 10);
}

void main() {
  group('Sảnh phòng học', () {
    testApp('đã có quyền: xem trước camera, nút Vào lớp bật, không hỏi quyền', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _open(tester, h);
      expect(find.text('Sảnh phòng học'), findsOneWidget);
      expect(find.text('Toán · Nguyễn Thị Hoa'), findsOneWidget);
      expect(find.text('Phòng học đã mở'), findsOneWidget);
      // Đợt 6: tiêu đề không còn đứng trơ trọi, có một dòng hướng dẫn.
      expect(
        find.textContaining('Bấm Vào lớp khi bạn sẵn sàng'),
        findsOneWidget,
      );
      expect(find.textContaining('video:local'), findsOneWidget);
      expect(h.gateway.requests, 0);
      expect(find.text('Cho phép'), findsNothing);
      expect(
        tester.widget<FilledButton>(find.byType(FilledButton).first).onPressed,
        isNotNull,
      );
      expect(find.text('Mở phòng học dự phòng'), findsOneWidget);
    });

    testApp('chưa tới giờ: đếm ngược, nút Vào lớp bị khoá', (tester) async {
      final h = ClassroomHarness(
        canJoinNow: false,
        now: classroomFrom.subtract(const Duration(minutes: 3)),
      );
      await _open(tester, h);
      expect(find.text('Chưa tới giờ vào lớp'), findsOneWidget);
      expect(find.text('3:00'), findsOneWidget);
      expect(find.text('Mở lúc 18:45'), findsOneWidget);
      final join = tester.widget<FilledButton>(find.byType(FilledButton).first);
      expect(join.onPressed, isNull);
    });

    testApp('chưa có quyền: giải thích TRƯỚC, đồng ý mới hỏi hệ điều hành', (
      tester,
    ) async {
      final h = ClassroomHarness(
        camera: PermissionResult.denied,
        microphone: PermissionResult.denied,
        cameraAfter: PermissionResult.granted,
        microphoneAfter: PermissionResult.granted,
      );
      await _open(tester, h);
      expect(find.text('Cho phép camera và micro'), findsOneWidget);
      expect(h.gateway.requests, 0);
      expect(h.source.calls, isEmpty);

      await _tapScrolled(tester, 'Cho phép');
      await pumpFrames(tester);
      expect(find.text('Vì sao cần quyền này?'), findsOneWidget);
      expect(h.gateway.requests, 0);

      await tester.tap(find.text('Tiếp tục'));
      await pumpFrames(tester, 10);
      expect(h.gateway.requests, 2);
      expect(find.textContaining('video:local'), findsOneWidget);
      expect(find.text('Cho phép camera và micro'), findsNothing);
    });

    testApp('"Để sau" ở hộp giải thích: không hỏi quyền, vẫn vào lớp được', (
      tester,
    ) async {
      final h = ClassroomHarness(
        camera: PermissionResult.denied,
        microphone: PermissionResult.denied,
      );
      await _open(tester, h);
      await _tapScrolled(tester, 'Cho phép');
      await pumpFrames(tester);
      await tester.tap(find.text('Để sau'));
      await pumpFrames(tester);
      expect(h.gateway.requests, 0);
      await _enter(tester);
      expect(find.text('Video'), findsOneWidget);
      expect(find.text('Bảng trắng'), findsOneWidget);
    });

    testApp('từ chối vĩnh viễn ⇒ nút Mở cài đặt; vẫn vào lớp không media', (
      tester,
    ) async {
      final h = ClassroomHarness(
        camera: PermissionResult.permanentlyDenied,
        microphone: PermissionResult.permanentlyDenied,
      );
      await _open(tester, h);
      expect(find.text('Chưa có quyền camera hoặc micro'), findsOneWidget);
      expect(find.text('Cho phép'), findsNothing);
      await _tapScrolled(tester, 'Mở cài đặt');
      await pumpFrames(tester);
      expect(h.gateway.settingsOpened, 1);
      expect(
        find.text(
          'Bạn vẫn có thể vào lớp chỉ với bảng trắng và nghe giọng đối phương.',
        ),
        findsOneWidget,
      );
      await _enter(tester);
      expect(find.text('Video'), findsOneWidget);
    });
  });

  group('Phòng học', () {
    testApp('vào lớp: JoinSession, giữ màn hình sáng, chờ đối phương', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _open(tester, h);
      await _enter(tester);
      expect(h.hub.invocations.any((i) => i.method == 'JoinSession'), isTrue);
      expect(h.hub.invocations.first.args.first, 's-1');
      expect(h.wakelockOn, 1);
      expect(find.text('Đang chờ Nguyễn Thị Hoa vào lớp…'), findsOneWidget);
      // Luồng xem trước chuyển sang phòng, không bị tắt.
      expect(h.source.opened.single.stopped, isFalse);
    });

    testApp('đối phương vào ⇒ lập phiên WebRTC; có video từ xa thì hiển thị', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _open(tester, h);
      await _enter(tester);
      h.hub.emit('PeerJoined', [
        {'sessionId': 's-1', 'userId': 'peer-1', 'fullName': 'Nguyễn Thị Hoa'},
      ]);
      await pumpFrames(tester, 10);
      expect(find.text('Đang kết nối video…'), findsOneWidget);
      expect(h.port.addedTracks, isNotEmpty);
      h.port.onRemoteStream!(FakeStream(id: 'remote'));
      await pumpFrames(tester);
      expect(find.text('video:remote'), findsOneWidget);
    });

    // Đợt 19 (tìm ra khi quay video): buổi 1-1 đối phương tắt camera — track
    // video vẫn còn nên trước đây màn kia hiện khung đen. Giờ theo tín hiệu
    // media: chân dung + "Chưa bật camera"; bật lại thì hình quay về.
    testApp('1-1: đối phương tắt camera ⇒ chân dung, không khung đen', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _open(tester, h);
      await _enter(tester);
      h.hub.emit('PeerJoined', [
        {'sessionId': 's-1', 'userId': 'peer-1', 'fullName': 'Nguyễn Thị Hoa'},
      ]);
      await pumpFrames(tester, 10);
      List<Object?> mediaSent() => [
        for (final i in h.hub.invocations)
          if (i.method == 'SendSignal' && (i.args[1] as Map)['type'] == 'media')
            ((i.args[1] as Map)['payload']! as Map)['video'],
      ];
      expect(mediaSent(), [true], reason: 'báo camera của mình khi gặp nhau');

      h.port.onRemoteStream!(FakeStream(id: 'remote'));
      await pumpFrames(tester);
      expect(find.text('video:remote'), findsOneWidget);

      void media({required bool video}) => h.hub.emit('SignalReceived', [
        {
          'sessionId': 's-1',
          'fromUserId': 'peer-1',
          'type': 'media',
          'payload': {'video': video},
        },
      ]);
      media(video: false);
      await pumpFrames(tester);
      expect(find.text('video:remote'), findsNothing);
      expect(find.text('Chưa bật camera'), findsOneWidget);
      expect(find.byType(NoVideoCard), findsOneWidget);

      media(video: true);
      await pumpFrames(tester);
      expect(find.text('video:remote'), findsOneWidget);
      expect(find.text('Chưa bật camera'), findsNothing);

      // Mình tắt camera ⇒ báo đối phương (chờ thông báo "đã vào lớp" khuất).
      await tester.pump(const Duration(seconds: 6));
      await pumpFrames(tester);
      final camOff = find.byTooltip('Tắt camera');
      await tester.ensureVisible(camOff);
      await tester.pump();
      await tester.tap(camOff);
      await pumpFrames(tester);
      expect(mediaSent(), [true, false]);
    });

    testApp('tab Bảng trắng: vẽ một nét ⇒ DrawStroke lên hub', (tester) async {
      final h = ClassroomHarness();
      await _open(tester, h);
      await _enter(tester);
      await tester.tap(find.text('Bảng trắng'));
      await pumpFrames(tester);
      expect(find.bySemanticsLabel('Bút'), findsOneWidget);
      final canvas = find.bySemanticsLabel('Bảng trắng cộng tác');
      final gesture = await tester.startGesture(tester.getCenter(canvas));
      await gesture.moveBy(const Offset(40, 20));
      await gesture.moveBy(const Offset(40, 20));
      await gesture.up();
      await pumpFrames(tester, 4);
      final draws = h.hub.invocations.where((i) => i.method == 'DrawStroke');
      expect(draws, hasLength(1));
      final stroke = draws.single.args[1] as Map<String, Object?>;
      expect(stroke['tool'], 'pen');
      expect((stroke['points']! as List).length, greaterThanOrEqualTo(3));
    });

    testApp('nét của đối phương hiện lên bảng; xoá bảng có xác nhận', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _open(tester, h);
      await _enter(tester);
      await tester.tap(find.text('Bảng trắng'));
      await pumpFrames(tester);
      h.hub.emit('StrokeDrawn', [
        {
          'sessionId': 's-1',
          'userId': 'peer-1',
          'stroke': {
            'id': 'x1',
            'tool': 'line',
            'color': '#B42318',
            'width': 3,
            'points': [
              [0.1, 0.1],
              [0.8, 0.8],
            ],
            'text': null,
          },
        },
      ]);
      await pumpFrames(tester);
      await tester.tap(find.text('Xoá bảng'));
      await pumpFrames(tester);
      expect(find.text('Xoá toàn bộ bảng?'), findsOneWidget);
      await tester.tap(find.widgetWithText(FilledButton, 'Xoá bảng'));
      await pumpFrames(tester, 4);
      expect(h.hub.invocations.any((i) => i.method == 'ClearBoard'), isTrue);
    });

    testApp('rời lớp: hangup, LeaveSession, tắt mọi track, nhả wakelock', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _open(tester, h);
      await _enter(tester);
      h.hub.emit('PeerJoined', [
        {'sessionId': 's-1', 'userId': 'peer-1', 'fullName': 'Hoa'},
      ]);
      await pumpFrames(tester, 10);
      await tester.tap(find.byTooltip('Rời lớp'));
      await pumpFrames(tester);
      expect(find.text('Rời lớp học?'), findsOneWidget);
      await tester.tap(find.widgetWithText(FilledButton, 'Rời lớp'));
      await pumpFrames(tester, 10);
      expect(h.hub.invocations.any((i) => i.method == 'LeaveSession'), isTrue);
      expect(
        h.hub.invocations.any(
          (i) =>
              i.method == 'SendSignal' &&
              (i.args[1] as Map<String, Object?>)['type'] == 'hangup',
        ),
        isTrue,
      );
      expect(h.port.closed, isTrue);
      expect(h.source.opened.single.stopped, isTrue);
      expect(
        h.source.opened.single.tracks.every((t) => (t as FakeTrack).stopped),
        isTrue,
      );
      expect(h.wakelockOff, greaterThanOrEqualTo(1));
    });

    testApp(
      'Đợt 10: rớt mạng ⇒ biểu ngữ đang nối lại; có mạng ⇒ "Đã kết nối lại"',
      (tester) async {
        final h = ClassroomHarness();
        await _open(tester, h);
        await _enter(tester);
        h.hub.dropToReconnecting();
        await pumpFrames(tester, 10);
        expect(find.textContaining('Mạng chập chờn'), findsOneWidget);

        h.hub.reconnectSucceeded();
        await pumpFrames(tester, 10);
        expect(find.textContaining('Mạng chập chờn'), findsNothing);
        expect(find.text('Đã kết nối lại lớp học.'), findsOneWidget);
        await tester.pump(const Duration(seconds: 4));
      },
    );

    testApp('JoinSession trả classroom.outside_window ⇒ màn đã kết thúc', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _open(tester, h);
      await _enter(tester);
      h.hub
        ..onInvoke = (m, a) {
          if (m == 'JoinSession') {
            throw Exception('HubException: classroom.outside_window');
          }
          return null;
        }
        ..dropToReconnecting()
        ..reconnectSucceeded();
      await pumpFrames(tester, 10);
      expect(find.text('Buổi học đã kết thúc'), findsOneWidget);
    });

    testApp(
      'vào không media: bấm micro ⇒ giải thích rồi xin quyền, thay track',
      (tester) async {
        final h = ClassroomHarness(
          camera: PermissionResult.denied,
          microphone: PermissionResult.denied,
          cameraAfter: PermissionResult.granted,
          microphoneAfter: PermissionResult.granted,
        );
        await _open(tester, h);
        await _enter(tester);
        h.hub.emit('PeerJoined', [
          {'sessionId': 's-1', 'userId': 'peer-1', 'fullName': 'Hoa'},
        ]);
        await pumpFrames(tester, 10);
        await tester.tap(
          find.descendant(
            of: find.byTooltip('Bật micro'),
            matching: find.byType(InkWell),
          ),
        );
        await pumpFrames(tester);
        expect(find.text('Vì sao cần quyền này?'), findsOneWidget);
        expect(h.gateway.requests, 0);
        await tester.tap(find.text('Tiếp tục'));
        await pumpFrames(tester, 12);
        expect(h.gateway.requests, 2);
        expect(
          h.port.replaced.map((r) => r.$1),
          containsAll([MediaKind.audio, MediaKind.video]),
        );
      },
    );
  });

  group('Tải thông tin buổi', () {
    testApp('404 (không phải buổi của mình) ⇒ không tìm thấy buổi học', (
      tester,
    ) async {
      final h = ClassroomHarness();
      h.backend.on(
        'GET /api/classroom/sessions/s-1',
        (_) => problemBody(404, title: 'not found'),
      );
      await _open(tester, h);
      expect(find.text('Không tìm thấy buổi học này.'), findsOneWidget);
    });

    testApp('400 session_unavailable ⇒ màn buổi học đã kết thúc', (
      tester,
    ) async {
      final h = ClassroomHarness();
      h.backend.on(
        'GET /api/classroom/sessions/s-1',
        (_) => problemBody(400, code: 'classroom.session_unavailable'),
      );
      await _open(tester, h);
      expect(find.text('Buổi học đã kết thúc'), findsOneWidget);
    });
  });
}
