import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/group_call_controller.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/domain/peer_session.dart';
import 'package:tutorplatform/features/classroom/domain/reactions.dart';

import '../../support/fake_webrtc.dart';

/// Lớp nhóm (Đợt 3, ADR 0023): WebRTC mesh — mỗi người một phiên, tín hiệu có
/// đích, ai nhường khi va chạm offer, chia sẻ camera/micro, giơ tay nhiều học
/// viên.
void main() {
  const tutor = 'tutor';
  const lan = 'lan';
  const minh = 'minh';

  group('meshPolite', () {
    test(
      'gia sư không nhường; học viên nhường gia sư; học viên id lớn nhường',
      () {
        expect(meshPolite(myId: tutor, peerId: lan, tutorId: tutor), isFalse);
        expect(meshPolite(myId: lan, peerId: tutor, tutorId: tutor), isTrue);
        // Hai học viên tính ra hai kết quả ngược nhau ⇒ đúng một bên nhường.
        final a = meshPolite(myId: lan, peerId: minh, tutorId: tutor);
        final b = meshPolite(myId: minh, peerId: lan, tutorId: tutor);
        expect(a, isNot(b));
        expect(b, isTrue);
      },
    );
  });

  group('GroupCallController', () {
    late List<FakePeerPort> ports;
    late List<(String, OutgoingSignal)> sent;
    late FakeStream local;

    GroupCallController build({String me = lan}) {
      ports = [];
      sent = [];
      local = FakeStream();
      return GroupCallController(
        myId: me,
        tutorId: tutor,
        iceServers: const [],
        portFactory: (_) async {
          final p = FakePeerPort();
          ports.add(p);
          return p;
        },
        sendSignal: (to, s) => sent.add((to, s)),
        localMedia: local,
      );
    }

    test('mỗi người khác một phiên, offer gửi đúng người nhận', () async {
      final call = build();
      await call.setPeers([tutor, minh, lan]);
      expect(call.peerIds, [tutor, minh]);
      expect(ports, hasLength(2));

      // Thêm track ⇒ đàm phán: mỗi phiên tự tạo offer tới đúng người.
      ports[0].onNegotiationNeeded!();
      ports[1].onNegotiationNeeded!();
      await Future<void>.delayed(Duration.zero);
      expect(
        sent.where((s) => s.$2.type == SignalType.offer).map((s) => s.$1),
        [tutor, minh],
      );
      // Cả hai phiên dùng chung camera/micro của máy.
      expect(ports[0].addedTracks, [MediaKind.audio, MediaKind.video]);
      expect(ports[1].addedTracks, [MediaKind.audio, MediaKind.video]);
      call.dispose();
    });

    // Đợt 9: hai người rời gần như cùng lúc ⇒ hai lần gọi chồng nhau.
    test('đổi danh sách chồng nhau: không ném lỗi, theo lần gọi sau', () async {
      const hoa = 'hoa';
      final call = build(me: tutor);
      await call.setPeers([tutor, lan, minh, hoa]);
      expect(call.peerIds, [lan, minh, hoa]);

      // Không await lần đầu, như room_view (unawaited mỗi lần đổi).
      final first = call.setPeers([tutor, minh, hoa]);
      final second = call.setPeers([tutor, hoa]);
      await Future.wait([first, second]);

      expect(call.peerIds, [hoa]);
      expect(ports.where((p) => p.closed), hasLength(2));
      call.dispose();
    });

    test(
      'tín hiệu phân theo người gửi; offer từ người chưa có phiên ⇒ mở',
      () async {
        final call = build();
        await call.setPeers([tutor]);
        await call.handleSignal(
          const SignalMessage(
            type: SignalType.offer,
            fromUserId: minh,
            payload: {
              'description': {'type': 'offer', 'sdp': 'minh-offer'},
            },
          ),
        );
        expect(call.peerIds, [tutor, minh]);
        expect(ports[1].remoteDescriptions.single.sdp, 'minh-offer');
        expect(ports[0].remoteDescriptions, isEmpty);
        expect(
          sent.where((s) => s.$2.type == SignalType.answer).single.$1,
          minh,
        );
        // Không có người gửi / chính mình ⇒ bỏ qua.
        await call.handleSignal(const SignalMessage(type: SignalType.offer));
        await call.handleSignal(
          const SignalMessage(type: SignalType.offer, fromUserId: lan),
        );
        expect(ports, hasLength(2));
        call.dispose();
      },
    );

    // Đợt 15: ô của người tắt camera đen vì track tắt vẫn gửi khung đen ⇒
    // mỗi máy báo trạng thái camera bằng tín hiệu media có đích.
    test(
      'báo trạng thái camera cho người mới, khi bật/tắt; nhận theo người gửi',
      () async {
        final call = build();
        List<(String, Object?)> media() => [
          for (final (to, s) in sent)
            if (s.type == SignalType.media) (to, s.payload?['video']),
        ];

        await call.setPeers([tutor, minh]);
        expect(media(), [(tutor, true), (minh, true)]);

        sent.clear();
        call.toggleCamera();
        expect(call.camOn, isFalse);
        expect(media(), [(tutor, false), (minh, false)]);

        // Người vào sau cũng được báo ngay (mình đang tắt camera).
        sent.clear();
        await call.setPeers([tutor, minh, 'hoa']);
        expect(media(), [('hoa', false)]);

        // Nhận: chỉ đổi ô của đúng người gửi; payload sai bị bỏ qua.
        expect(call.cameraOffOf(tutor), isFalse);
        await call.handleSignal(
          const SignalMessage(
            type: SignalType.media,
            fromUserId: tutor,
            payload: {'video': false},
          ),
        );
        await call.handleSignal(
          const SignalMessage(
            type: SignalType.media,
            fromUserId: minh,
            payload: {'video': 'khong'},
          ),
        );
        expect(call.cameraOffOf(tutor), isTrue);
        expect(call.cameraOffOf(minh), isFalse);
        // Tín hiệu media không động tới phiên WebRTC.
        expect(ports.every((p) => p.remoteDescriptions.isEmpty), isTrue);

        await call.handleSignal(
          const SignalMessage(
            type: SignalType.media,
            fromUserId: tutor,
            payload: {'video': true},
          ),
        );
        expect(call.cameraOffOf(tutor), isFalse);

        // Người rời ⇒ quên trạng thái (vào lại mặc định chưa biết).
        await call.handleSignal(
          const SignalMessage(
            type: SignalType.media,
            fromUserId: minh,
            payload: {'video': false},
          ),
        );
        await call.setPeers([tutor]);
        expect(call.cameraOffOf(minh), isFalse);
        call.dispose();
      },
    );

    test('vào lớp không có camera ⇒ báo video: false', () async {
      final call = GroupCallController(
        myId: lan,
        tutorId: tutor,
        iceServers: const [],
        portFactory: (_) async => FakePeerPort(),
        sendSignal: (to, s) => sent.add((to, s)),
        localMedia: FakeStream(video: false),
      );
      sent = [];
      await call.setPeers([tutor]);
      final media = sent.where((s) => s.$2.type == SignalType.media).single;
      expect(media.$1, tutor);
      expect(media.$2.payload, {'video': false});
      call.dispose();
    });

    test('tối đa 4 phiên (mesh ≤ 5 người)', () async {
      final call = build(me: tutor);
      await call.setPeers(['a', 'b', 'c', 'd', 'e']);
      expect(call.peerIds, hasLength(maxMeshPeers));
      call.dispose();
    });

    test('người rời ⇒ đóng phiên, không tắt camera dùng chung', () async {
      final call = build();
      await call.setPeers([tutor, minh]);
      await call.setPeers([tutor]);
      expect(call.peerIds, [tutor]);
      expect(ports[1].closed, isTrue);
      expect(local.stopped, isFalse);
      expect(
        sent.where((s) => s.$2.type == SignalType.hangup),
        isEmpty,
        reason: 'người kia đã rời, không gửi hangup',
      );
      call.dispose();
      expect(local.stopped, isTrue);
    });

    test(
      'gác máy với cả lớp, gọi lại; mic/cam bật tắt một lần cho mọi phiên',
      () async {
        final call = build();
        await call.setPeers([tutor, minh]);
        expect(call.micOn, isTrue);
        call.toggleMic();
        expect(call.micOn, isFalse);
        expect(local.firstTrack(MediaKind.audio)!.enabled, isFalse);

        await call.hangup();
        expect(call.hungUp, isTrue);
        expect(
          sent.where((s) => s.$2.type == SignalType.hangup).map((s) => s.$1),
          unorderedEquals([tutor, minh]),
        );
        expect(ports.every((p) => p.closed), isTrue);

        await call.callAgain();
        expect(call.hungUp, isFalse);
        expect(ports, hasLength(4));
        await call.close();
        expect(local.stopped, isTrue);
        call.dispose();
      },
    );

    test('hangup displaced ⇒ "video đang mở ở thiết bị khác"', () async {
      final call = build();
      await call.setPeers([tutor, minh]);
      for (final from in [tutor, minh]) {
        await call.handleSignal(
          SignalMessage(
            type: SignalType.hangup,
            fromUserId: from,
            payload: const {'reason': 'displaced'},
          ),
        );
      }
      expect(call.displaced, isTrue);
      call.dispose();
    });
  });

  group('ReactionsController lớp nhóm', () {
    final t0 = DateTime.utc(2026, 11, 28, 12);
    ClassReaction r(ReactionKind kind, String from, {String? target}) =>
        ClassReaction(
          kind: kind,
          fromUserId: from,
          at: t0,
          targetUserId: target,
        );

    test('gia sư thấy nhiều học viên giơ tay, hạ đúng một người', () {
      final c = ReactionsController(now: () => t0)
        ..receive(r(ReactionKind.raiseHand, lan))
        ..receive(r(ReactionKind.raiseHand, minh));
      expect(c.raisedBy, [lan, minh]);
      c.lowered(lan);
      expect(c.raisedBy, [minh]);
      // Minh tự hạ tay.
      c.receive(r(ReactionKind.lowerHand, minh));
      expect(c.handRaised, isFalse);
      c
        ..receive(r(ReactionKind.raiseHand, lan))
        ..forget(lan);
      expect(c.raisedBy, isEmpty);
      c.dispose();
    });

    test('học viên: bạn giơ tay không làm tay mình giơ; hạ đúng mình', () {
      final c = ReactionsController(now: () => t0, asTutor: false, selfId: lan)
        ..sent(ReactionKind.raiseHand)
        ..receive(r(ReactionKind.raiseHand, minh));
      expect(c.handRaised, isTrue);
      // Gia sư hạ tay Minh ⇒ tay Lan vẫn giơ.
      c.receive(r(ReactionKind.lowerHand, tutor, target: minh));
      expect(c.handRaised, isTrue);
      c.receive(r(ReactionKind.lowerHand, tutor, target: lan));
      expect(c.handRaised, isFalse);

      final other = ReactionsController(
        now: () => t0,
        asTutor: false,
        selfId: minh,
      )..receive(r(ReactionKind.raiseHand, lan));
      expect(other.handRaised, isFalse);
      c.dispose();
      other.dispose();
    });

    test('đọc targetUserId của ReactionReceived', () {
      final e = ClassReaction.tryParse({
        'kind': 'lower_hand',
        'fromUserId': tutor,
        'targetUserId': lan,
      }, receivedAt: t0)!;
      expect(e.targetUserId, lan);
    });
  });
}
