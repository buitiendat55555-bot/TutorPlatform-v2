import 'dart:async';

import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

/// Trạng thái ký hiệu hoá của đàm phán SDP (đủ cho perfect negotiation).
enum SignalingKind { stable, haveLocalOffer, haveRemoteOffer, other, closed }

enum PeerState { idle, connecting, connected, disconnected, failed, closed }

/// Mô tả SDP trao đổi qua hub: `{type: "offer"|"answer", sdp: "..."}`.
typedef SdpDescription = ({String type, String sdp});

/// Ứng viên ICE trao đổi qua hub.
typedef IceCandidateData = ({
  String candidate,
  String? sdpMid,
  int? sdpMLineIndex,
});

/// Phần của `RTCPeerConnection` mà logic dùng, bọc sau `abstract` để test
/// bằng bản giả (không cần WebRTC thật).
abstract class PeerConnectionPort {
  SignalingKind get signalingState;

  void Function()? onNegotiationNeeded;
  void Function(IceCandidateData candidate)? onIceCandidate;
  void Function(MediaStreamHandle stream)? onRemoteStream;
  void Function(PeerState state)? onConnectionState;

  /// `setLocalDescription()` ngầm định: đang `haveRemoteOffer` thì tạo answer,
  /// ngược lại tạo offer. Trả mô tả đã đặt.
  Future<SdpDescription?> createAndSetLocal();

  /// Đặt mô tả của đối phương. Offer tới khi đang `haveLocalOffer` (bên
  /// polite nhường) phải rollback offer của mình trước.
  Future<void> setRemoteDescription(SdpDescription description);

  Future<void> addIceCandidate(IceCandidateData candidate);

  Future<void> addTrack(MediaTrackHandle track, MediaStreamHandle stream);

  /// Thêm transceiver `recvonly` (vào lớp không camera/mic vẫn nhận video).
  Future<void> addRecvOnly(MediaKind kind);

  /// Thay track của transceiver theo `kind` (không dựa vào `sender.track`
  /// vì sender của transceiver recvonly không có track). Transceiver đang
  /// recvonly + có track ⇒ chuyển sendrecv. `false` nếu không có transceiver.
  Future<bool> replaceTrack(MediaKind kind, MediaTrackHandle? track);

  Future<void> restartIce();
  Future<void> close();
}

class OutgoingSignal {
  const new(this.type, [this.payload]);

  final SignalType type;
  final Map<String, Object?>? payload;
}

/// Phiên WebRTC P2P 1-1 theo **perfect negotiation** (giống
/// `web/.../peerSession.ts`): hai bên đều có thể tạo offer; va chạm offer thì
/// bên `polite` (học viên) nhường, bên `impolite` (gia sư) bỏ offer đến. Tín
/// hiệu xử lý tuần tự theo thứ tự nhận.
class PeerSession {
  new({
    required this.polite,
    required PeerConnectionPort port,
    required this.send,
    required this.onRemoteStream,
    required this.onState,
    this.iceRestartAfter = const Duration(seconds: 4),
  }) : _port = port {
    port
      ..onNegotiationNeeded = _negotiate
      ..onIceCandidate = (c) {
        send(
          OutgoingSignal(SignalType.ice, {
            'candidate': {
              'candidate': c.candidate,
              'sdpMid': c.sdpMid,
              'sdpMLineIndex': c.sdpMLineIndex,
            },
          }),
        );
      }
      ..onRemoteStream = (stream) {
        if (!_closed) onRemoteStream(stream);
      }
      ..onConnectionState = (s) {
        if (_closed) return;
        onState(s);
        _iceTimer?.cancel();
        _iceTimer = null;
        if (s == PeerState.failed) {
          unawaited(_restartIce());
        } else if (s == PeerState.disconnected) {
          // Đợt 10: rớt mạng giữa buổi ⇒ Android cần ~30 s mới báo `failed`;
          // chưa tự hồi trong [iceRestartAfter] thì chủ động khởi động lại ICE.
          _iceTimer = Timer(iceRestartAfter, () {
            if (!_closed) unawaited(_restartIce());
          });
        }
      };
    onState(PeerState.connecting);
  }

  /// Chờ bao lâu ở `disconnected` trước khi khởi động lại ICE.
  final Duration iceRestartAfter;
  Timer? _iceTimer;

  final bool polite;
  final void Function(OutgoingSignal signal) send;
  final void Function(MediaStreamHandle? stream) onRemoteStream;
  final void Function(PeerState state) onState;
  final PeerConnectionPort _port;

  bool _makingOffer = false;
  bool _ignoreOffer = false;
  bool _settingRemoteAnswerPending = false;
  bool _closed = false;
  Future<void> _chain = Future<void>.value();

  bool get isClosed => _closed;

  Future<void> _negotiate() async {
    if (_closed) return;
    try {
      _makingOffer = true;
      final d = await _port.createAndSetLocal();
      if (d != null && !_closed) {
        send(
          OutgoingSignal(SignalType.offer, {
            'description': {'type': d.type, 'sdp': d.sdp},
          }),
        );
      }
    } on Object {
      // Trạng thái đổi giữa chừng (đối phương vừa gửi offer): vòng sau xử lý.
    } finally {
      _makingOffer = false;
    }
  }

  /// Gắn media của mình. Không có track nào vẫn thêm transceiver `recvonly`
  /// để xảy ra đàm phán và nhận được video đối phương.
  Future<void> attachLocal(MediaStreamHandle? stream) async {
    final tracks = stream?.tracks ?? const <MediaTrackHandle>[];
    for (final track in tracks) {
      await _port.addTrack(track, stream!);
    }
    final kinds = tracks.map((t) => t.kind).toSet();
    if (!kinds.contains(MediaKind.audio)) {
      await _port.addRecvOnly(MediaKind.audio);
    }
    if (!kinds.contains(MediaKind.video)) {
      await _port.addRecvOnly(MediaKind.video);
    }
  }

  /// Thay track đang gửi theo `kind` (vd. sau khi người dùng cấp quyền muộn).
  /// Không có transceiver ⇒ thêm track mới. Lỗi ném cho bên gọi.
  Future<void> replaceTrack(
    MediaKind kind,
    MediaTrackHandle? track,
    MediaStreamHandle stream,
  ) async {
    if (_closed) return;
    final replaced = await _port.replaceTrack(kind, track);
    if (!replaced && track != null) await _port.addTrack(track, stream);
  }

  /// Xử lý tín hiệu tuần tự: ứng viên ICE tới ngay sau offer phải chờ
  /// `setRemoteDescription` xong, nếu không `addIceCandidate` lỗi và mất ứng
  /// viên. Lỗi của một tín hiệu không chặn các tín hiệu sau.
  Future<void> handleSignal(SignalType type, Object? payload) {
    final run = _chain.then((_) => _process(type, payload));
    _chain = run.then((_) {}, onError: (Object _) {});
    return run;
  }

  Future<void> _process(SignalType type, Object? payload) async {
    if (_closed) return;
    switch (type) {
      case SignalType.hangup:
        await _close();
      case SignalType.ice:
        await _handleIce(payload);
      case SignalType.offer || SignalType.answer:
        await _handleDescription(type, payload);
      case SignalType.media:
        // Trạng thái camera do GroupCallController xử lý, không thuộc phiên.
        break;
    }
  }

  Future<void> _handleIce(Object? payload) async {
    final raw = payload is Map ? payload['candidate'] : null;
    if (raw is! Map) return;
    final text = raw['candidate'];
    // Chuỗi rỗng = hết ứng viên.
    if (text is! String || text.isEmpty) return;
    try {
      await _port.addIceCandidate((
        candidate: text,
        sdpMid: raw['sdpMid'] as String?,
        sdpMLineIndex: (raw['sdpMLineIndex'] as num?)?.toInt(),
      ));
    } on Object {
      // Ứng viên của offer đã bỏ qua thì lỗi là bình thường.
      if (!_ignoreOffer) rethrow;
    }
  }

  Future<void> _handleDescription(SignalType type, Object? payload) async {
    final raw = payload is Map ? payload['description'] : null;
    if (raw is! Map) return;
    final sdp = raw['sdp'];
    if (sdp is! String) return;
    final description = (type: type.name, sdp: sdp);

    final readyForOffer =
        !_makingOffer &&
        (_port.signalingState == SignalingKind.stable ||
            _settingRemoteAnswerPending);
    final collision = type == SignalType.offer && !readyForOffer;
    _ignoreOffer = !polite && collision;
    if (_ignoreOffer) return;

    // Answer tới khi mình không chờ answer (đã rollback/đóng vòng): bỏ qua.
    if (type == SignalType.answer &&
        _port.signalingState != SignalingKind.haveLocalOffer) {
      return;
    }

    _settingRemoteAnswerPending = type == SignalType.answer;
    try {
      await _port.setRemoteDescription(description);
    } finally {
      // Lỗi giữa chừng mà không hạ cờ ⇒ mọi offer sau bị coi nhầm là sẵn sàng.
      _settingRemoteAnswerPending = false;
    }
    if (_closed) return;
    if (type == SignalType.offer) {
      final local = await _port.createAndSetLocal();
      if (local != null && !_closed) {
        send(
          OutgoingSignal(SignalType.answer, {
            'description': {'type': local.type, 'sdp': local.sdp},
          }),
        );
      }
    }
  }

  Future<void> _restartIce() async {
    try {
      await _port.restartIce();
    } on Object {
      // Kết nối đã đóng giữa chừng: phiên mới sẽ thương lượng lại.
    }
  }

  /// Kết thúc phía mình (gửi `hangup` nếu [notify]).
  Future<void> hangup({bool notify = true}) async {
    if (_closed) return;
    if (notify) send(const OutgoingSignal(SignalType.hangup));
    await _close();
  }

  Future<void> _close() async {
    if (_closed) return;
    _closed = true;
    _iceTimer?.cancel();
    _iceTimer = null;
    _port
      ..onNegotiationNeeded = null
      ..onIceCandidate = null
      ..onRemoteStream = null
      ..onConnectionState = null;
    onRemoteStream(null);
    onState(PeerState.closed);
    try {
      await _port.close();
    } on Object {
      // Đã đóng.
    }
  }
}
