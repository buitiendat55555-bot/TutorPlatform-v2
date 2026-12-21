// Bỏ qua lint thuần thẩm mỹ trong test (dễ đọc hơn khi viết rõ từng bước).
// ignore_for_file: cascade_invocations

import 'dart:async';

import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/domain/peer_session.dart';

import '../../support/fake_webrtc.dart';

Map<String, Object?> desc(String type, [String sdp = 'sdp']) => {
  'description': {'type': type, 'sdp': sdp},
};

void main() {
  late FakePeerPort port;
  late List<OutgoingSignal> sent;
  late List<PeerState> states;
  late List<MediaStreamHandle?> remotes;

  PeerSession make({
    required bool polite,
    Duration iceRestartAfter = const Duration(seconds: 4),
  }) {
    port = FakePeerPort();
    sent = [];
    states = [];
    remotes = [];
    return PeerSession(
      polite: polite,
      port: port,
      send: sent.add,
      onRemoteStream: remotes.add,
      onState: states.add,
      iceRestartAfter: iceRestartAfter,
    );
  }

  group('gắn media cục bộ', () {
    test(
      'không có track vẫn thêm transceiver recvonly cho audio và video',
      () async {
        final s = make(polite: true);
        await s.attachLocal(null);
        expect(port.recvOnly, [MediaKind.audio, MediaKind.video]);
        expect(port.addedTracks, isEmpty);
      },
    );

    test('chỉ có micro ⇒ thêm track audio + recvonly video', () async {
      final s = make(polite: true);
      await s.attachLocal(FakeStream(video: false));
      expect(port.addedTracks, [MediaKind.audio]);
      expect(port.recvOnly, [MediaKind.video]);
    });
  });

  group('đàm phán', () {
    test(
      'negotiationneeded ⇒ gửi offer đúng định dạng {description}',
      () async {
        final s = make(polite: false);
        port.onNegotiationNeeded!();
        await pumpEventQueue();
        expect(sent.single.type, SignalType.offer);
        expect(sent.single.payload, desc('offer', 'offer-sdp'));
        expect(s.isClosed, isFalse);
      },
    );

    test('nhận offer ⇒ đặt remote rồi gửi answer', () async {
      final s = make(polite: true);
      await s.handleSignal(SignalType.offer, desc('offer'));
      expect(port.log, ['remote:offer', 'local:answer']);
      expect(sent.single.type, SignalType.answer);
      expect(sent.single.payload, desc('answer', 'answer-sdp'));
    });

    test('va chạm offer: bên impolite (gia sư) bỏ offer đến', () async {
      final s = make(polite: false);
      port.signalingState = SignalingKind.haveLocalOffer;
      await s.handleSignal(SignalType.offer, desc('offer'));
      expect(port.log, isEmpty);
      expect(sent, isEmpty);
    });

    test('va chạm offer: bên polite (học viên) nhường và trả answer', () async {
      final s = make(polite: true);
      port.signalingState = SignalingKind.haveLocalOffer;
      await s.handleSignal(SignalType.offer, desc('offer'));
      expect(port.log, ['remote:offer', 'local:answer']);
      expect(sent.single.type, SignalType.answer);
    });

    test('đang tạo offer (makingOffer) cũng tính là va chạm', () async {
      final s = make(polite: false);
      port.onNegotiationNeeded!();
      // Chưa kịp pump: makingOffer vẫn true.
      await s.handleSignal(SignalType.offer, desc('offer'));
      expect(port.remoteDescriptions, isEmpty);
    });

    test('answer khi không chờ answer (stable) bị bỏ qua', () async {
      final s = make(polite: true);
      await s.handleSignal(SignalType.answer, desc('answer'));
      expect(port.log, isEmpty);
    });

    test('answer khi đang haveLocalOffer được áp dụng', () async {
      final s = make(polite: true);
      port.signalingState = SignalingKind.haveLocalOffer;
      await s.handleSignal(SignalType.answer, desc('answer'));
      expect(port.log, ['remote:answer']);
    });

    test('lỗi đặt remote answer vẫn hạ cờ pending (try/finally)', () async {
      final s = make(polite: false);
      port.signalingState = SignalingKind.haveLocalOffer;
      port.failRemote = StateError('boom');
      await expectLater(
        s.handleSignal(SignalType.answer, desc('answer')),
        throwsStateError,
      );
      port
        ..failRemote = null
        ..signalingState = SignalingKind.haveLocalOffer;
      // Nếu cờ còn kẹt true, offer này bị coi là "sẵn sàng" dù đang có offer.
      await s.handleSignal(SignalType.offer, desc('offer'));
      expect(port.remoteDescriptions, isEmpty);
    });
  });

  group('ICE', () {
    test(
      'ứng viên được thêm sau khi remote description xong (tuần tự)',
      () async {
        final s = make(polite: true);
        port.remoteGate = Completer<void>();
        final offer = s.handleSignal(SignalType.offer, desc('offer'));
        final ice = s.handleSignal(SignalType.ice, {
          'candidate': {'candidate': 'cand', 'sdpMid': '0', 'sdpMLineIndex': 0},
        });
        await pumpEventQueue();
        expect(port.log, ['remote:offer']);
        port.remoteGate!.complete();
        await Future.wait([offer, ice]);
        expect(port.log, ['remote:offer', 'local:answer', 'ice']);
        expect(port.ice.single.candidate, 'cand');
        expect(port.ice.single.sdpMLineIndex, 0);
      },
    );

    test('ứng viên rỗng (hết ứng viên) hoặc sai định dạng bị bỏ', () async {
      final s = make(polite: true);
      await s.handleSignal(SignalType.ice, {
        'candidate': {'candidate': ''},
      });
      await s.handleSignal(SignalType.ice, {'candidate': null});
      await s.handleSignal(SignalType.ice, null);
      expect(port.ice, isEmpty);
    });

    test('lỗi addIceCandidate ném ra nếu không bỏ qua offer', () async {
      final s = make(polite: true);
      port.failIce = true;
      await expectLater(
        s.handleSignal(SignalType.ice, {
          'candidate': {'candidate': 'c'},
        }),
        throwsStateError,
      );
      // Lỗi một tín hiệu không chặn tín hiệu sau.
      port.failIce = false;
      await s.handleSignal(SignalType.ice, {
        'candidate': {'candidate': 'c2'},
      });
      expect(port.ice.single.candidate, 'c2');
    });

    test('ứng viên cục bộ ⇒ gửi {candidate:{...}}', () async {
      make(polite: true);
      port.onIceCandidate!((candidate: 'c1', sdpMid: '0', sdpMLineIndex: 1));
      expect(sent.single.type, SignalType.ice);
      expect(sent.single.payload, {
        'candidate': {'candidate': 'c1', 'sdpMid': '0', 'sdpMLineIndex': 1},
      });
    });

    test(
      'Đợt 10: disconnected quá lâu ⇒ restartIce; tự hồi trước đó thì không',
      () {
        fakeAsync((async) {
          make(polite: true);
          port.onConnectionState!(PeerState.disconnected);
          async.elapse(const Duration(seconds: 3));
          port.onConnectionState!(PeerState.connected);
          async.elapse(const Duration(seconds: 10));
          expect(port.log, isNot(contains('restartIce')));

          port.onConnectionState!(PeerState.disconnected);
          async.elapse(const Duration(seconds: 4));
          expect(port.log.where((l) => l == 'restartIce'), hasLength(1));
        });
      },
    );

    test('đóng phiên khi đang chờ ⇒ không restartIce', () {
      fakeAsync((async) {
        final s = make(polite: true);
        port.onConnectionState!(PeerState.disconnected);
        unawaited(s.hangup());
        async.elapse(const Duration(seconds: 10));
        expect(port.log, isNot(contains('restartIce')));
      });
    });

    test('kết nối failed ⇒ restartIce', () async {
      make(polite: true);
      port.onConnectionState!(PeerState.failed);
      await pumpEventQueue();
      expect(port.log, contains('restartIce'));
      expect(
        states,
        containsAllInOrder([PeerState.connecting, PeerState.failed]),
      );
    });
  });

  group('kết thúc', () {
    test('hangup gửi tín hiệu, đóng kết nối, báo stream null', () async {
      final s = make(polite: true);
      await s.hangup();
      expect(sent.single.type, SignalType.hangup);
      expect(port.closed, isTrue);
      expect(remotes.last, isNull);
      expect(states.last, PeerState.closed);
      expect(s.isClosed, isTrue);
    });

    test('hangup(notify: false) không gửi gì', () async {
      final s = make(polite: true);
      await s.hangup(notify: false);
      expect(sent, isEmpty);
      expect(port.closed, isTrue);
    });

    test('tín hiệu sau khi đóng bị bỏ qua', () async {
      final s = make(polite: true);
      await s.hangup(notify: false);
      await s.handleSignal(SignalType.offer, desc('offer'));
      await s.handleSignal(SignalType.ice, {
        'candidate': {'candidate': 'c'},
      });
      expect(port.remoteDescriptions, isEmpty);
      expect(port.ice, isEmpty);
    });

    test('nhận hangup của đối phương ⇒ đóng phiên', () async {
      final s = make(polite: true);
      await s.handleSignal(SignalType.hangup, null);
      expect(s.isClosed, isTrue);
      expect(sent, isEmpty);
    });

    test('stream từ xa chuyển lên UI, không sau khi đóng', () async {
      final s = make(polite: true);
      final stream = FakeStream(id: 'remote');
      port.onRemoteStream!(stream);
      expect(remotes.last, stream);
      await s.hangup(notify: false);
      expect(port.onRemoteStream, isNull);
    });
  });

  group('replaceTrack theo kind', () {
    test('thay được ⇒ không addTrack', () async {
      final s = make(polite: true);
      final stream = FakeStream();
      await s.replaceTrack(MediaKind.video, stream.tracks[1], stream);
      expect(port.replaced.single.$1, MediaKind.video);
      expect(port.addedTracks, isEmpty);
    });

    test('không có transceiver ⇒ addTrack', () async {
      final s = make(polite: true);
      port.replaceResult = false;
      final stream = FakeStream();
      await s.replaceTrack(MediaKind.audio, stream.tracks[0], stream);
      expect(port.addedTracks, [MediaKind.audio]);
    });
  });
}
