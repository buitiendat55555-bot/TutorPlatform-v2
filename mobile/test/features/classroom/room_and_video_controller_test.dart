// Bỏ qua lint thuần thẩm mỹ trong test (dễ đọc hơn khi viết rõ từng bước).
// ignore_for_file: cascade_invocations
// ignore_for_file: curly_braces_in_flow_control_structures

import 'dart:async';

import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_manager.dart';
import 'package:tutorplatform/core/realtime/realtime_errors.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_room_controller.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/domain/peer_session.dart';
import 'package:tutorplatform/features/classroom/domain/video_call_controller.dart';
import 'package:tutorplatform/features/classroom/domain/whiteboard_state.dart';

import '../../support/fake_hub.dart';
import '../../support/fake_webrtc.dart';

const sid = 'session-1';
const me = 'me';
const peerId = 'peer';

Map<String, Object?> strokeJson(String id) => stroke(id).toJson();
Stroke stroke(String id) => Stroke(
  id: id,
  tool: StrokeTool.pen,
  color: '#1B1F23',
  width: 3,
  points: const [BoardPoint(0.1, 0.1), BoardPoint(0.2, 0.2)],
);

void main() {
  group('ClassroomRoomController', () {
    late FakeHubFactory hubs;
    late HubManager manager;
    late ClassroomRoomController room;
    var started = false;
    late List<SignalMessage> signals;
    late List<bool> peerChanges;
    late List<RoomNotice> notices;

    Map<String, Object?> joined({
      List<Object?> strokes = const [],
      bool withPeer = true,
    }) => {
      'sessionId': sid,
      'strokes': strokes,
      'participants': [
        {'userId': me, 'fullName': 'Tôi'},
        if (withPeer) {'userId': peerId, 'fullName': 'Cô Lan'},
      ],
    };

    Future<FakeHub> startRoom({
      Object? Function(String, List<Object>)? onInvoke,
    }) async {
      hubs = FakeHubFactory();
      final handler =
          onInvoke ?? (m, a) => m == 'JoinSession' ? joined() : null;
      manager = HubManager(
        factory: (name, token) {
          final hub = hubs.call(name, token) as FakeHub;
          hub.onInvoke = handler;
          return hub;
        },
        accessToken: () async => 'tok',
        releaseDelay: Duration.zero,
      );
      signals = [];
      peerChanges = [];
      notices = [];
      started = true;
      room = ClassroomRoomController(
        hub: manager,
        sessionId: sid,
        myId: me,
        onSignal: signals.add,
        onPeerChanged: ({required present}) => peerChanges.add(present),
      );
      room.notices.listen(notices.add);
      room.start();
      await pumpEventQueue();
      return hubs.of(HubName.classroom);
    }

    tearDown(() async {
      if (started) {
        started = false;
        room.dispose();
        await manager.dispose();
      }
    });

    test(
      'hub kết nối ⇒ JoinSession; nạp bảng (bỏ trùng) và đối phương',
      () async {
        final hub = await startRoom(
          onInvoke: (m, a) => m == 'JoinSession'
              ? joined(
                  strokes: [strokeJson('a'), strokeJson('a'), strokeJson('b')],
                )
              : null,
        );
        expect(
          hub.invocations.any(
            (i) => i.method == 'JoinSession' && i.args.first == sid,
          ),
          isTrue,
        );
        expect(room.joined, isTrue);
        expect(room.peer?.fullName, 'Cô Lan');
        expect(room.board.strokeCount, 2);
        expect(peerChanges.last, isTrue);
      },
    );

    test(
      'PeerJoined / PeerLeft của buổi khác hoặc của chính mình bị bỏ',
      () async {
        final hub = await startRoom(
          onInvoke: (m, a) =>
              m == 'JoinSession' ? joined(withPeer: false) : null,
        );
        expect(room.peer, isNull);
        hub.emit('PeerJoined', [
          {'sessionId': 'khac', 'userId': peerId, 'fullName': 'X'},
        ]);
        hub.emit('PeerJoined', [
          {'sessionId': sid, 'userId': me, 'fullName': 'Tôi'},
        ]);
        expect(room.peer, isNull);
        hub.emit('PeerJoined', [
          {'sessionId': sid, 'userId': peerId, 'fullName': 'Cô Lan'},
        ]);
        expect(room.peer?.userId, peerId);
        await pumpEventQueue();
        expect(notices.last.kind, RoomNoticeKind.peerJoined);
        hub.emit('PeerLeft', [
          {'sessionId': sid, 'userId': peerId},
        ]);
        expect(room.peer, isNull);
        expect(peerChanges.last, isFalse);
      },
    );

    test(
      'StrokeDrawn/StrokeUndone/BoardCleared cập nhật bảng, bỏ trùng id',
      () async {
        final hub = await startRoom();
        hub
          ..emit('StrokeDrawn', [
            {'sessionId': sid, 'userId': peerId, 'stroke': strokeJson('s1')},
          ])
          ..emit('StrokeDrawn', [
            {'sessionId': sid, 'userId': peerId, 'stroke': strokeJson('s1')},
          ])
          ..emit('StrokeDrawn', [
            {'sessionId': sid, 'userId': peerId, 'stroke': 'rác'},
          ]);
        expect(room.board.strokeCount, 1);
        hub.emit('StrokeUndone', [
          {'sessionId': sid, 'userId': peerId, 'strokeId': 's1'},
        ]);
        expect(room.board.strokeCount, 0);
        room.board.add(stroke('s2'));
        hub.emit('BoardCleared', [
          {'sessionId': sid, 'userId': peerId},
        ]);
        expect(room.board.strokeCount, 0);
        await pumpEventQueue();
        expect(notices.last.kind, RoomNoticeKind.boardCleared);
      },
    );

    test(
      'SignalReceived chuyển cho cuộc gọi; tín hiệu của mình/sai loại bị bỏ',
      () async {
        final hub = await startRoom();
        hub
          ..emit('SignalReceived', [
            {
              'sessionId': sid,
              'fromUserId': peerId,
              'type': 'offer',
              'payload': {'description': <String, Object?>{}},
            },
          ])
          ..emit('SignalReceived', [
            {
              'sessionId': sid,
              'fromUserId': me,
              'type': 'offer',
              'payload': null,
            },
          ])
          ..emit('SignalReceived', [
            {
              'sessionId': sid,
              'fromUserId': peerId,
              'type': 'lạ',
              'payload': null,
            },
          ]);
        expect(signals.single.type, SignalType.offer);
      },
    );

    test(
      'vẽ ⇒ DrawStroke qua hàng đợi; gửi lỗi ⇒ gỡ nét cục bộ + thông báo',
      () async {
        final hub = await startRoom(
          onInvoke: (m, a) {
            if (m == 'JoinSession') return joined();
            if (m == 'DrawStroke')
              throw Exception('HubException: classroom.board_full');
            return null;
          },
        );
        room.board
          ..pointerDown(const BoardPoint(0.1, 0.1))
          ..pointerMove(const BoardPoint(0.3, 0.3))
          ..pointerUp();
        expect(room.board.strokeCount, 1);
        await pumpEventQueue();
        expect(
          hub.invocations.where((i) => i.method == 'DrawStroke'),
          hasLength(1),
        );
        expect(room.board.strokeCount, 0);
        await pumpEventQueue();
        expect(notices.last.kind, RoomNoticeKind.error);
        await pumpEventQueue();
        expect(notices.last.message, contains('Bảng trắng đã đầy'));
      },
    );

    test('undo ⇒ UndoStroke', () async {
      final hub = await startRoom();
      room.board
        ..pointerDown(const BoardPoint(0.1, 0.1))
        ..pointerMove(const BoardPoint(0.3, 0.3))
        ..pointerUp()
        ..undo();
      await pumpEventQueue();
      expect(hub.invocations.any((i) => i.method == 'UndoStroke'), isTrue);
    });

    test('mã lỗi hub classroom.* ⇒ câu tiếng Việt', () {
      expect(
        realtimeErrorMessage(
          Exception('HubException: classroom.outside_window'),
        ),
        'Chưa tới giờ vào lớp hoặc buổi học đã qua.',
      );
      expect(
        realtimeErrorMessage(
          Exception('HubException: classroom.too_many_connections'),
        ),
        contains('quá nhiều kết nối'),
      );
      expect(
        realtimeErrorMessage(
          Exception('HubException: classroom.session_unavailable'),
        ),
        'Buổi học đã kết thúc hoặc không còn mở.',
      );
    });

    test(
      'JoinSession lỗi outside_window / session_unavailable ⇒ ended',
      () async {
        await startRoom(
          onInvoke: (m, a) {
            if (m == 'JoinSession')
              throw Exception('HubException: classroom.outside_window');
            return null;
          },
        );
        expect(room.endedCode, 'classroom.outside_window');
        expect(room.joined, isFalse);
      },
    );

    test(
      'JoinSession lỗi khác (too_many_connections) ⇒ joinError, thử lại được',
      () async {
        var fail = true;
        final hub = await startRoom(
          onInvoke: (m, a) {
            if (m == 'JoinSession') {
              if (fail)
                throw Exception('HubException: classroom.too_many_connections');
              return joined();
            }
            return null;
          },
        );
        expect(room.joinError, isNotNull);
        expect(room.endedCode, isNull);
        fail = false;
        room.retry();
        await pumpEventQueue();
        expect(room.joined, isTrue);
        expect(room.joinError, isNull);
        expect(
          hub.invocations.where((i) => i.method == 'JoinSession').length,
          greaterThan(1),
        );
      },
    );

    test('thao tác giữa chừng trả session_unavailable ⇒ ended', () async {
      await startRoom(
        onInvoke: (m, a) {
          if (m == 'JoinSession') return joined();
          if (m == 'ClearBoard')
            throw Exception('HubException: classroom.session_unavailable');
          return null;
        },
      );
      await room.clearBoard();
      expect(room.endedCode, 'classroom.session_unavailable');
    });

    test('nối lại hub ⇒ JoinSession lại và nạp lại bảng', () async {
      var round = 0;
      final hub = await startRoom(
        onInvoke: (m, a) => m == 'JoinSession'
            ? joined(strokes: [strokeJson('r${round++}')])
            : null,
      );
      final before = hub.invocations
          .where((i) => i.method == 'JoinSession')
          .length;
      hub
        ..dropToReconnecting()
        ..reconnectSucceeded();
      await pumpEventQueue();
      expect(
        hub.invocations.where((i) => i.method == 'JoinSession').length,
        greaterThan(before),
      );
      expect(room.board.strokes.single.id, startsWith('r'));
    });

    test('lưu ảnh chụp báo số nét; xoá bảng gọi ClearBoard', () async {
      final hub = await startRoom(
        onInvoke: (m, a) {
          if (m == 'JoinSession') return joined();
          if (m == 'SaveSnapshot') return {'id': 'x', 'strokeCount': 7};
          return null;
        },
      );
      await room.saveSnapshot();
      await pumpEventQueue();
      expect(notices.last.kind, RoomNoticeKind.snapshotSaved);
      await pumpEventQueue();
      expect(notices.last.count, 7);
      room.board.add(stroke('z'));
      await room.clearBoard();
      expect(hub.invocations.any((i) => i.method == 'ClearBoard'), isTrue);
      expect(room.board.strokeCount, 0);
    });

    test('rời lớp: LeaveSession, bỏ handler, nhả hub', () async {
      final hub = await startRoom();
      await room.leave();
      expect(hub.invocations.last.method, 'LeaveSession');
      expect(hub.handlerCount('StrokeDrawn'), 0);
      expect(hub.handlerCount('SignalReceived'), 0);
      await Future<void>.delayed(const Duration(milliseconds: 20));
      expect(hub.stopCount, greaterThan(0));
    });
  });

  group('VideoCallController', () {
    late FakePeerPort port;
    late List<OutgoingSignal> sent;
    late int created;
    late FakeAudioRouter audio;

    VideoCallController make({
      FakeStream? local,
      bool polite = true,
      Duration lost = const Duration(seconds: 20),
      bool failCreate = false,
    }) {
      port = FakePeerPort();
      sent = [];
      created = 0;
      audio = FakeAudioRouter();
      return VideoCallController(
        polite: polite,
        iceServers: const [],
        portFactory: (_) async {
          created++;
          if (failCreate) throw StateError('no webrtc');
          return port;
        },
        sendSignal: sent.add,
        localMedia: local,
        audio: audio,
        lostAfter: lost,
      );
    }

    test(
      'đối phương vào ⇒ lập phiên và gắn media; rời ⇒ đóng, không gửi hangup',
      () async {
        final call = make(local: FakeStream());
        await call.setPeerPresent(present: true);
        expect(created, 1);
        expect(port.addedTracks, [MediaKind.audio, MediaKind.video]);
        expect(call.hasSession, isTrue);
        await call.setPeerPresent(present: false);
        expect(port.closed, isTrue);
        expect(sent.where((s) => s.type == SignalType.hangup), isEmpty);
        call.dispose();
      },
    );

    test('vào lớp không media vẫn lập phiên với recvonly', () async {
      final call = make();
      await call.setPeerPresent(present: true);
      expect(port.recvOnly, hasLength(2));
      expect(call.hasLocalVideo, isFalse);
      call.dispose();
    });

    test(
      'ICE/answer tới khi chưa có phiên bị bỏ; chỉ offer mới mở phiên',
      () async {
        final call = make();
        await call.handleSignal(
          const SignalMessage(
            type: SignalType.answer,
            payload: {
              'description': {'type': 'answer', 'sdp': 's'},
            },
          ),
        );
        await call.handleSignal(
          const SignalMessage(
            type: SignalType.ice,
            payload: {
              'candidate': {'candidate': 'c'},
            },
          ),
        );
        expect(created, 0);
        await call.handleSignal(
          const SignalMessage(
            type: SignalType.offer,
            payload: {
              'description': {'type': 'offer', 'sdp': 's'},
            },
          ),
        );
        expect(created, 1);
        expect(sent.map((s) => s.type), contains(SignalType.answer));
        call.dispose();
      },
    );

    test(
      'sau hangup của đối phương: ICE muộn không dựng lại phiên ma',
      () async {
        final call = make();
        await call.setPeerPresent(present: true);
        await call.handleSignal(const SignalMessage(type: SignalType.hangup));
        expect(call.hasSession, isFalse);
        await call.handleSignal(
          const SignalMessage(
            type: SignalType.ice,
            payload: {
              'candidate': {'candidate': 'c'},
            },
          ),
        );
        expect(created, 1);
        call.dispose();
      },
    );

    test(
      'tự gác máy: gửi hangup, không tự dựng lại; offer mới nhận cuộc gọi lại',
      () async {
        final call = make();
        await call.setPeerPresent(present: true);
        await call.hangup();
        expect(call.hungUp, isTrue);
        expect(sent.last.type, SignalType.hangup);
        await call.setPeerPresent(present: true);
        expect(created, 1);
        await call.handleSignal(
          const SignalMessage(
            type: SignalType.offer,
            payload: {
              'description': {'type': 'offer', 'sdp': 's'},
            },
          ),
        );
        expect(call.hungUp, isFalse);
        expect(created, 2);
        call.dispose();
      },
    );

    test('đối phương đổi thiết bị giữ video: hangup rồi offer của thiết bị mới '
        '⇒ dựng phiên mới và trả lời', () async {
      // Mỗi phiên một cổng WebRTC mới như thật (cổng cũ đã đóng).
      final ports = <FakePeerPort>[];
      final out = <OutgoingSignal>[];
      final call = VideoCallController(
        polite: false,
        iceServers: const [],
        portFactory: (_) async {
          final p = FakePeerPort();
          ports.add(p);
          return p;
        },
        sendSignal: out.add,
      );
      await call.setPeerPresent(present: true);
      await call.handleSignal(const SignalMessage(type: SignalType.hangup));
      expect(call.hasSession, isFalse);
      expect(call.hungUp, isFalse);
      expect(ports.single.closed, isTrue);
      await call.handleSignal(
        const SignalMessage(
          type: SignalType.offer,
          payload: {
            'description': {'type': 'offer', 'sdp': 'moi'},
          },
        ),
      );
      expect(ports, hasLength(2));
      expect(ports.last.closed, isFalse);
      expect(call.hasSession, isTrue);
      expect(out.map((s) => s.type), contains(SignalType.answer));
      call.dispose();
    });

    test('bị thiết bị khác của mình thay video: hangup displaced ⇒ cờ, '
        'offer mới ⇒ hết cờ', () async {
      final call = make();
      await call.setPeerPresent(present: true);
      await call.handleSignal(
        const SignalMessage(
          type: SignalType.hangup,
          payload: {'reason': 'displaced'},
        ),
      );
      expect(call.displaced, isTrue);
      expect(call.hasSession, isFalse);
      // Đối phương dừng video thường (không lý do) ⇒ không phải bị thay.
      final other = make();
      await other.setPeerPresent(present: true);
      await other.handleSignal(const SignalMessage(type: SignalType.hangup));
      expect(other.displaced, isFalse);
      other.dispose();
      await call.handleSignal(
        const SignalMessage(
          type: SignalType.offer,
          payload: {
            'description': {'type': 'offer', 'sdp': 's'},
          },
        ),
      );
      expect(call.displaced, isFalse);
      call.dispose();
    });

    test('video trả về thiết bị cũ: hangup rồi PeerJoined (vẫn có mặt) '
        '⇒ tự dựng phiên mới để gọi lại', () async {
      final call = make();
      await call.setPeerPresent(present: true);
      await call.handleSignal(const SignalMessage(type: SignalType.hangup));
      await call.setPeerPresent(present: true);
      expect(created, 2);
      expect(call.hasSession, isTrue);
      call.dispose();
    });

    test('callAgain dựng lại phiên', () async {
      final call = make();
      await call.setPeerPresent(present: true);
      await call.hangup();
      await call.callAgain();
      expect(created, 2);
      call.dispose();
    });

    test('mất video > 20 giây ⇒ videoLost; nối lại ⇒ hết cờ', () {
      fakeAsync((async) {
        final call = make();
        unawaited(call.setPeerPresent(present: true));
        async.flushMicrotasks();
        port.onConnectionState!(PeerState.disconnected);
        expect(call.videoReconnecting, isTrue, reason: 'Đợt 10: báo ngay');
        async.elapse(const Duration(seconds: 19));
        expect(call.videoLost, isFalse);
        async.elapse(const Duration(seconds: 2));
        expect(call.videoLost, isTrue);
        expect(call.videoReconnecting, isFalse, reason: 'đã thành mất hình');
        port.onConnectionState!(PeerState.connected);
        expect(call.videoLost, isFalse);
        expect(call.videoReconnecting, isFalse);
        call.dispose();
      });
    });

    test('huỷ trong lúc dựng cổng ⇒ đóng cổng, không rò', () async {
      final call = make();
      final gate = Completer<PeerConnectionPort>();
      final other = VideoCallController(
        polite: true,
        iceServers: const [],
        portFactory: (_) => gate.future,
        sendSignal: sent.add,
      );
      final pending = other.setPeerPresent(present: true);
      await Future<void>.delayed(Duration.zero);
      other.dispose();
      gate.complete(port);
      await pending;
      expect(port.closed, isTrue);
      expect(other.hasSession, isFalse);
      call.dispose();
    });

    test('attachLocal ném ⇒ đóng phiên, KHÔNG đặt unsupported', () async {
      final call = make(local: FakeStream());
      port.failAddTrack = true;
      await call.setPeerPresent(present: true);
      expect(port.closed, isTrue);
      expect(call.hasSession, isFalse);
      expect(call.unsupported, isFalse);
      call.dispose();
    });

    test('không dựng được WebRTC ⇒ unsupported, không ném', () async {
      final call = make(failCreate: true);
      await call.setPeerPresent(present: true);
      expect(call.unsupported, isTrue);
      expect(call.hasSession, isFalse);
      call.dispose();
    });

    test('mic/cam/đổi camera/loa ngoài', () async {
      final local = FakeStream();
      final call = make(local: local);
      call.toggleMic();
      expect(local.tracks[0].enabled, isFalse);
      expect(call.micOn, isFalse);
      call.toggleCamera();
      expect(call.camOn, isFalse);
      expect(await call.switchCamera(), isTrue);
      await call.toggleSpeaker();
      expect(audio.calls, [false]);
      call.dispose();
    });

    test(
      'cấp quyền muộn: adoptLocalMedia thay track trong phiên đang chạy',
      () async {
        final call = make();
        await call.setPeerPresent(present: true);
        final late = FakeStream();
        await call.adoptLocalMedia(late);
        expect(port.replaced.map((r) => r.$1), [
          MediaKind.audio,
          MediaKind.video,
        ]);
        expect(call.hasLocalVideo, isTrue);
        call.dispose();
      },
    );

    group('Đợt 19: tín hiệu media buổi 1-1 (tắt camera ⇒ không khung đen)', () {
      List<Object?> mediaSent() => [
        for (final o in sent)
          if (o.type == SignalType.media) (o.payload! as Map)['video'],
      ];

      test(
        'đối phương có mặt ⇒ báo camera của mình; bật/tắt ⇒ báo lại',
        () async {
          final call = make(local: FakeStream());
          await call.setPeerPresent(present: true);
          expect(mediaSent(), [true]);
          call.toggleCamera();
          expect(mediaSent(), [true, false]);
          call.toggleCamera();
          expect(mediaSent(), [true, false, true]);
          call.dispose();
        },
      );

      test('vào lớp không camera ⇒ báo video: false', () async {
        final call = make();
        await call.setPeerPresent(present: true);
        expect(mediaSent(), [false]);
        call.dispose();
      });

      test('chưa có đối phương ⇒ không gửi gì khi bật/tắt camera', () {
        final call = make(local: FakeStream())..toggleCamera();
        expect(mediaSent(), isEmpty);
        call.dispose();
      });

      test(
        'nhận media của đối phương ⇒ peerVideoOn; đối phương rời ⇒ null',
        () async {
          final call = make();
          var notified = 0;
          call.addListener(() => notified++);
          await call.setPeerPresent(present: true);
          expect(call.peerVideoOn, isNull);
          await call.handleSignal(
            const SignalMessage(
              type: SignalType.media,
              payload: {'video': false},
            ),
          );
          expect(call.peerVideoOn, isFalse);
          final before = notified;
          await call.handleSignal(
            const SignalMessage(
              type: SignalType.media,
              payload: {'video': true},
            ),
          );
          expect(call.peerVideoOn, isTrue);
          expect(notified, greaterThan(before));
          await call.handleSignal(
            const SignalMessage(type: SignalType.media, payload: {'video': 1}),
          );
          expect(call.peerVideoOn, isTrue, reason: 'payload sai bị bỏ qua');
          await call.setPeerPresent(present: false);
          expect(call.peerVideoOn, isNull);
          expect(created, 1, reason: 'media không mở phiên');
          call.dispose();
        },
      );

      test(
        'phiên con của lớp nhóm (không giữ media) không tự báo/nhận',
        () async {
          port = FakePeerPort();
          sent = [];
          final call = VideoCallController(
            polite: true,
            iceServers: const [],
            portFactory: (_) async => port,
            sendSignal: sent.add,
            localMedia: FakeStream(),
            ownsLocalMedia: false,
          );
          await call.setPeerPresent(present: true);
          call.toggleCamera();
          await call.handleSignal(
            const SignalMessage(
              type: SignalType.media,
              payload: {'video': false},
            ),
          );
          expect(mediaSent(), isEmpty);
          expect(call.peerVideoOn, isNull);
          call.dispose();
        },
      );
    });

    test(
      'rời lớp (close): gửi hangup, đóng PeerConnection, tắt mọi track',
      () async {
        final local = FakeStream();
        final call = make(local: local);
        await call.setPeerPresent(present: true);
        await call.close();
        expect(sent.last.type, SignalType.hangup);
        expect(port.closed, isTrue);
        expect(local.stopped, isTrue);
        expect(local.tracks.every((t) => (t as FakeTrack).stopped), isTrue);
        call.dispose();
      },
    );
  });
}
