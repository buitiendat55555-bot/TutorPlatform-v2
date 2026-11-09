// Bỏ qua lint thuần thẩm mỹ trong test (dễ đọc hơn khi viết rõ từng bước).
// ignore_for_file: join_return_with_assignment

import 'dart:async';

import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/domain/peer_session.dart';
import 'package:tutorplatform/features/classroom/domain/video_call_controller.dart';

class FakeTrack implements MediaTrackHandle {
  new(this.kind);

  @override
  final MediaKind kind;
  @override
  bool enabled = true;
  bool stopped = false;
  int switched = 0;

  @override
  Future<void> stop() async => stopped = true;

  @override
  Future<bool> switchCamera() async {
    switched++;
    return true;
  }
}

class FakeStream implements MediaStreamHandle {
  new({bool audio = true, bool video = true, this.id = 'local'})
    : tracks = [
        if (audio) FakeTrack(MediaKind.audio),
        if (video) FakeTrack(MediaKind.video),
      ];

  @override
  final String id;
  @override
  final List<MediaTrackHandle> tracks;
  bool stopped = false;

  @override
  Future<void> stop() async {
    stopped = true;
    for (final t in tracks) {
      await t.stop();
    }
  }
}

/// Cổng quyền giả có kịch bản.
class FakePermissionGateway implements PermissionGateway {
  new({
    this.camera = PermissionResult.denied,
    this.microphone = PermissionResult.denied,
    this.cameraAfterRequest,
    this.microphoneAfterRequest,
  });

  PermissionResult camera;
  PermissionResult microphone;
  PermissionResult? cameraAfterRequest;
  PermissionResult? microphoneAfterRequest;
  int requests = 0;
  int settingsOpened = 0;

  @override
  Future<PermissionResult> status(MediaPermission permission) async =>
      permission == MediaPermission.camera ? camera : microphone;

  @override
  Future<PermissionResult> request(MediaPermission permission) async {
    requests++;
    if (permission == MediaPermission.camera) {
      camera = cameraAfterRequest ?? camera;
      return camera;
    }
    microphone = microphoneAfterRequest ?? microphone;
    return microphone;
  }

  @override
  Future<bool> openSettings() async {
    settingsOpened++;
    return true;
  }
}

class FakeMediaSource implements LocalMediaSource {
  final List<({bool video, bool audio})> calls = [];
  final List<FakeStream> opened = [];

  /// Nếu đặt: `open` chờ completer này (mô phỏng hộp xin quyền để ngỏ).
  Completer<void>? gate;
  MediaProblem? failWith;

  @override
  Future<LocalMedia> open({required bool video, required bool audio}) async {
    calls.add((video: video, audio: audio));
    if (gate != null) await gate!.future;
    if (failWith != null) return LocalMedia(problem: failWith);
    final s = FakeStream(video: video, audio: audio);
    opened.add(s);
    return LocalMedia(stream: s);
  }
}

/// Kết nối WebRTC giả: mô phỏng máy trạng thái signaling tối thiểu.
class FakePeerPort implements PeerConnectionPort {
  @override
  SignalingKind signalingState = SignalingKind.stable;

  @override
  void Function()? onNegotiationNeeded;
  @override
  void Function(IceCandidateData candidate)? onIceCandidate;
  @override
  void Function(MediaStreamHandle stream)? onRemoteStream;
  @override
  void Function(PeerState state)? onConnectionState;

  final List<String> log = [];
  final List<SdpDescription> remoteDescriptions = [];
  final List<IceCandidateData> ice = [];
  final List<MediaKind> recvOnly = [];
  final List<MediaKind> addedTracks = [];
  final List<(MediaKind, MediaTrackHandle?)> replaced = [];
  bool closed = false;
  bool replaceResult = true;
  bool failIce = false;
  bool failAddTrack = false;

  /// Làm `setRemoteDescription` chờ (để kiểm tuần tự hoá).
  Completer<void>? remoteGate;
  Object? failRemote;

  @override
  Future<SdpDescription?> createAndSetLocal() async {
    if (signalingState == SignalingKind.haveRemoteOffer) {
      signalingState = SignalingKind.stable;
      log.add('local:answer');
      return (type: 'answer', sdp: 'answer-sdp');
    }
    signalingState = SignalingKind.haveLocalOffer;
    log.add('local:offer');
    return (type: 'offer', sdp: 'offer-sdp');
  }

  @override
  Future<void> setRemoteDescription(SdpDescription description) async {
    log.add('remote:${description.type}');
    if (remoteGate != null) await remoteGate!.future;
    if (failRemote != null) {
      // Test chủ động ném đối tượng bất kỳ.
      // ignore: only_throw_errors
      throw failRemote!;
    }
    remoteDescriptions.add(description);
    if (description.type == 'offer') {
      signalingState = SignalingKind.haveRemoteOffer;
    } else {
      signalingState = SignalingKind.stable;
    }
  }

  @override
  Future<void> addIceCandidate(IceCandidateData candidate) async {
    log.add('ice');
    if (failIce) throw StateError('ice');
    ice.add(candidate);
  }

  @override
  Future<void> addTrack(
    MediaTrackHandle track,
    MediaStreamHandle stream,
  ) async {
    if (failAddTrack) throw StateError('addTrack');
    addedTracks.add(track.kind);
  }

  @override
  Future<void> addRecvOnly(MediaKind kind) async => recvOnly.add(kind);

  @override
  Future<bool> replaceTrack(MediaKind kind, MediaTrackHandle? track) async {
    replaced.add((kind, track));
    return replaceResult;
  }

  @override
  Future<void> restartIce() async => log.add('restartIce');

  @override
  Future<void> close() async {
    closed = true;
    signalingState = SignalingKind.closed;
  }
}

class FakeAudioRouter implements AudioRouter {
  final List<bool> calls = [];

  @override
  Future<void> setSpeakerOn({required bool on}) async => calls.add(on);
}
