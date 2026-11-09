// Lớp mỏng nối `flutter_webrtc` vào các cổng trừu tượng của domain. Toàn bộ
// logic nằm ở domain (test bằng bản giả); file này chỉ chạy được trên thiết
// bị thật/emulator nên không có unit test.

import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_webrtc/flutter_webrtc.dart' as rtc;
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/domain/peer_session.dart';
import 'package:tutorplatform/features/classroom/domain/video_call_controller.dart';

MediaKind? _kindOf(String? kind) => switch (kind) {
  'audio' => MediaKind.audio,
  'video' => MediaKind.video,
  _ => null,
};

class WebRtcTrack implements MediaTrackHandle {
  new(this.track);

  final rtc.MediaStreamTrack track;

  @override
  MediaKind get kind => _kindOf(track.kind) ?? MediaKind.audio;

  @override
  bool get enabled => track.enabled;

  @override
  set enabled(bool value) => track.enabled = value;

  @override
  Future<void> stop() => track.stop();

  @override
  Future<bool> switchCamera() => rtc.Helper.switchCamera(track);
}

class WebRtcStream implements MediaStreamHandle {
  new(this.stream, {this.owned = true});

  final rtc.MediaStream stream;

  /// Luồng cục bộ (mình mở) thì `stop` tắt track; luồng từ xa do
  /// PeerConnection quản lý.
  final bool owned;

  @override
  String get id => stream.id;

  @override
  List<MediaTrackHandle> get tracks => [
    for (final t in stream.getTracks())
      if (_kindOf(t.kind) != null) WebRtcTrack(t),
  ];

  @override
  Future<void> stop() async {
    if (!owned) return;
    for (final t in stream.getTracks()) {
      try {
        await t.stop();
      } on Object {
        // Track đã dừng.
      }
    }
    try {
      await stream.dispose();
    } on Object {
      // Đã giải phóng.
    }
  }
}

class WebRtcLocalMediaSource implements LocalMediaSource {
  const new();

  @override
  Future<LocalMedia> open({required bool video, required bool audio}) async {
    if (!video && !audio) {
      return const LocalMedia(problem: MediaProblem.denied);
    }
    final attempts = <Map<String, Object>>[
      {
        'audio': audio,
        'video': video
            ? {
                'facingMode': 'user',
                'width': {'ideal': 1280},
                'height': {'ideal': 720},
              }
            : false,
      },
      if (video && audio) {'audio': true, 'video': false},
    ];
    for (final constraints in attempts) {
      try {
        final stream = await rtc.navigator.mediaDevices.getUserMedia(
          constraints,
        );
        return LocalMedia(stream: WebRtcStream(stream));
      } on Object {
        continue;
      }
    }
    return const LocalMedia(problem: MediaProblem.missing);
  }
}

class WebRtcAudioRouter implements AudioRouter {
  const new();

  @override
  Future<void> setSpeakerOn({required bool on}) async {
    try {
      await rtc.Helper.setSpeakerphoneOn(on);
    } on Object {
      // Nền tảng không hỗ trợ.
    }
  }
}

class WebRtcPeerConnectionPort implements PeerConnectionPort {
  new(this._pc) {
    _pc.onRenegotiationNeeded = () => onNegotiationNeeded?.call();
    _pc.onIceCandidate = (c) {
      final text = c.candidate;
      if (text == null || text.isEmpty) return;
      onIceCandidate?.call((
        candidate: text,
        sdpMid: c.sdpMid,
        sdpMLineIndex: c.sdpMLineIndex,
      ));
    };
    _pc.onTrack = (event) => unawaited(_onTrack(event));
    _pc.onConnectionState = (s) {
      onConnectionState?.call(switch (s) {
        rtc.RTCPeerConnectionState.RTCPeerConnectionStateNew ||
        rtc.RTCPeerConnectionState.RTCPeerConnectionStateConnecting =>
          PeerState.connecting,
        rtc.RTCPeerConnectionState.RTCPeerConnectionStateConnected =>
          PeerState.connected,
        rtc.RTCPeerConnectionState.RTCPeerConnectionStateDisconnected =>
          PeerState.disconnected,
        rtc.RTCPeerConnectionState.RTCPeerConnectionStateFailed =>
          PeerState.failed,
        rtc.RTCPeerConnectionState.RTCPeerConnectionStateClosed =>
          PeerState.closed,
      });
    };
  }

  rtc.MediaStream? _announced;
  rtc.MediaStream? _fallback;

  Future<void> _onTrack(rtc.RTCTrackEvent event) async {
    var stream = event.streams.isNotEmpty ? event.streams.first : null;
    if (stream == null) {
      // Đối phương không gắn stream (addTrack không kèm stream): gom các track
      // vào MỘT MediaStream dự phòng.
      try {
        stream = _fallback ??= await rtc.createLocalMediaStream('remote');
        await stream.addTrack(event.track);
      } on Object {
        return;
      }
    }
    // Cùng một stream (video rồi audio): giữ nguyên, không tạo handle mới.
    if (_announced?.id == stream.id) return;
    _announced = stream;
    onRemoteStream?.call(WebRtcStream(stream, owned: false));
  }

  static Future<WebRtcPeerConnectionPort> create(
    List<IceServer> servers,
  ) async {
    final pc = await rtc.createPeerConnection({
      'iceServers': [for (final s in servers) s.toConfig()],
      'sdpSemantics': 'unified-plan',
    });
    return WebRtcPeerConnectionPort(pc);
  }

  final rtc.RTCPeerConnection _pc;

  @override
  void Function()? onNegotiationNeeded;
  @override
  void Function(IceCandidateData candidate)? onIceCandidate;
  @override
  void Function(MediaStreamHandle stream)? onRemoteStream;
  @override
  void Function(PeerState state)? onConnectionState;

  @override
  SignalingKind get signalingState => switch (_pc.signalingState) {
    rtc.RTCSignalingState.RTCSignalingStateStable => SignalingKind.stable,
    rtc.RTCSignalingState.RTCSignalingStateHaveLocalOffer =>
      SignalingKind.haveLocalOffer,
    rtc.RTCSignalingState.RTCSignalingStateHaveRemoteOffer =>
      SignalingKind.haveRemoteOffer,
    rtc.RTCSignalingState.RTCSignalingStateClosed => SignalingKind.closed,
    _ => SignalingKind.other,
  };

  @override
  Future<SdpDescription?> createAndSetLocal() async {
    final description = signalingState == SignalingKind.haveRemoteOffer
        ? await _pc.createAnswer()
        : await _pc.createOffer();
    await _pc.setLocalDescription(description);
    final sdp = description.sdp;
    final type = description.type;
    if (sdp == null || type == null) return null;
    return (type: type, sdp: sdp);
  }

  @override
  Future<void> setRemoteDescription(SdpDescription description) async {
    if (description.type == 'offer' &&
        signalingState == SignalingKind.haveLocalOffer) {
      // Va chạm offer, bên polite nhường: rollback offer của mình.
      await _pc.setLocalDescription(rtc.RTCSessionDescription('', 'rollback'));
    }
    await _pc.setRemoteDescription(
      rtc.RTCSessionDescription(description.sdp, description.type),
    );
  }

  @override
  Future<void> addIceCandidate(IceCandidateData candidate) => _pc.addCandidate(
    rtc.RTCIceCandidate(
      candidate.candidate,
      candidate.sdpMid,
      candidate.sdpMLineIndex,
    ),
  );

  @override
  Future<void> addTrack(
    MediaTrackHandle track,
    MediaStreamHandle stream,
  ) async {
    if (track is WebRtcTrack && stream is WebRtcStream) {
      await _pc.addTrack(track.track, stream.stream);
    }
  }

  @override
  Future<void> addRecvOnly(MediaKind kind) async {
    await _pc.addTransceiver(
      kind: kind == MediaKind.audio
          ? rtc.RTCRtpMediaType.RTCRtpMediaTypeAudio
          : rtc.RTCRtpMediaType.RTCRtpMediaTypeVideo,
      init: rtc.RTCRtpTransceiverInit(
        direction: rtc.TransceiverDirection.RecvOnly,
      ),
    );
  }

  @override
  Future<bool> replaceTrack(MediaKind kind, MediaTrackHandle? track) async {
    final wanted = kind == MediaKind.audio ? 'audio' : 'video';
    final transceivers = await _pc.getTransceivers();
    for (final t in transceivers) {
      if (t.stoped || t.receiver.track?.kind != wanted) continue;
      await t.sender.replaceTrack(track is WebRtcTrack ? track.track : null);
      final direction = await t.getDirection();
      if (track != null &&
          (direction == rtc.TransceiverDirection.RecvOnly ||
              direction == rtc.TransceiverDirection.Inactive)) {
        await t.setDirection(
          direction == rtc.TransceiverDirection.RecvOnly
              ? rtc.TransceiverDirection.SendRecv
              : rtc.TransceiverDirection.SendOnly,
        );
      }
      return true;
    }
    return false;
  }

  @override
  Future<void> restartIce() => _pc.restartIce();

  @override
  Future<void> close() async {
    await _pc.close();
    await _pc.dispose();
  }
}

/// Khung hiển thị video từ [WebRtcStream]; stream null ⇒ nền rỗng.
class WebRtcVideo extends StatefulWidget {
  const new({
    required this.stream,
    this.mirror = false,
    this.cover = true,
    super.key,
  });

  final MediaStreamHandle? stream;
  final bool mirror;
  final bool cover;

  @override
  State<WebRtcVideo> createState() => _WebRtcVideoState();
}

class _WebRtcVideoState extends State<WebRtcVideo> {
  final rtc.RTCVideoRenderer _renderer = rtc.RTCVideoRenderer();
  bool _ready = false;

  @override
  void initState() {
    super.initState();
    unawaited(_init());
  }

  Future<void> _init() async {
    await _renderer.initialize();
    if (!mounted) return;
    _attach();
    setState(() => _ready = true);
  }

  void _attach() {
    final s = widget.stream;
    _renderer.srcObject = s is WebRtcStream ? s.stream : null;
  }

  @override
  void didUpdateWidget(WebRtcVideo old) {
    super.didUpdateWidget(old);
    if (_ready && old.stream != widget.stream) {
      _attach();
      setState(() {});
    }
  }

  @override
  void dispose() {
    _renderer
      ..srcObject = null
      ..dispose().ignore();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    if (!_ready || widget.stream == null) return const SizedBox.expand();
    return rtc.RTCVideoView(
      _renderer,
      mirror: widget.mirror,
      objectFit: widget.cover
          ? rtc.RTCVideoViewObjectFit.RTCVideoViewObjectFitCover
          : rtc.RTCVideoViewObjectFit.RTCVideoViewObjectFitContain,
    );
  }
}
