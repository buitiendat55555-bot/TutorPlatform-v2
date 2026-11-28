import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/domain/peer_session.dart';

/// Mất kết nối P2P quá lâu ⇒ gợi ý link phòng dự phòng.
const Duration videoLostAfter = Duration(seconds: 20);

/// Dựng kết nối WebRTC (bất đồng bộ vì `createPeerConnection` là Future).
typedef PeerPortFactory = Future<PeerConnectionPort> Function(
  List<IceServer> iceServers,
);

/// Định tuyến âm thanh (loa ngoài / tai nghe).
abstract class AudioRouter {
  Future<void> setSpeakerOn({required bool on});
}

/// Cuộc gọi video 1-1: giữ một [PeerSession] khi đối phương có mặt, nhận tín
/// hiệu, mic/cam cục bộ, mất video quá lâu. Mọi thay đổi trạng thái phiên đi
/// qua một hàng đợi tuần tự nên không có hai thao tác chồng nhau (tạo phiên là
/// bất đồng bộ).
class VideoCallController extends ChangeNotifier {
  new({
    required this.polite,
    required this.iceServers,
    required this._portFactory,
    required void Function(OutgoingSignal signal) sendSignal,
    MediaStreamHandle? localMedia,
    this._audio,
    this.lostAfter = videoLostAfter,
  }) : _send = sendSignal,
       _local = localMedia;

  final bool polite;
  final List<IceServer> iceServers;
  final PeerPortFactory _portFactory;
  final void Function(OutgoingSignal signal) _send;
  final AudioRouter? _audio;
  final Duration lostAfter;

  MediaStreamHandle? _local;
  MediaStreamHandle? _remote;
  PeerSession? _session;
  PeerState _state = PeerState.idle;
  bool _peerPresent = false;
  bool _hungUp = false;
  bool _videoLost = false;
  bool _unsupported = false;
  bool _displaced = false;
  bool _speakerOn = true;
  bool _disposed = false;
  Timer? _lostTimer;
  Future<void> _queue = Future<void>.value();

  MediaStreamHandle? get localStream => _local;
  MediaStreamHandle? get remoteStream => _remote;
  PeerState get state => _state;
  bool get hungUp => _hungUp;
  bool get videoLost => _videoLost;
  bool get speakerOn => _speakerOn;

  /// Video của mình đang mở ở thiết bị khác (server chuyển video sang máy vào
  /// sau); máy này chỉ còn bảng trắng tới khi video quay về.
  bool get displaced => _displaced;

  /// Không dựng được WebRTC (thiết bị không hỗ trợ): chỉ còn bảng trắng.
  bool get unsupported => _unsupported;
  bool get hasSession => _session != null && !_session!.isClosed;
  bool get micOn => _local?.firstTrack(MediaKind.audio)?.enabled ?? false;
  bool get camOn => _local?.firstTrack(MediaKind.video)?.enabled ?? false;
  bool get hasLocalAudio => _local?.hasAudio ?? false;
  bool get hasLocalVideo => _local?.hasVideo ?? false;

  /// Đang kết nối (đối phương có mặt, chưa lên hình).
  bool get connecting =>
      _peerPresent &&
      !_hungUp &&
      !_unsupported &&
      (_state == PeerState.connecting || _state == PeerState.idle);

  void _notify() {
    if (!_disposed) notifyListeners();
  }

  Future<void> _enqueue(Future<void> Function() step) {
    final run = _queue.then((_) => step());
    _queue = run.then((_) {}, onError: (Object _) {});
    return run;
  }

  /// Đối phương vào/rời phòng. Vào ⇒ lập phiên; rời ⇒ đóng (không hangup).
  Future<void> setPeerPresent({required bool present}) => _enqueue(() async {
    _peerPresent = present;
    if (present) {
      if (!_hungUp) await _ensure();
    } else {
      await _closeSession(notify: false);
    }
    _notify();
  });

  Future<PeerSession?> _ensure() async {
    final live = _session;
    if (live != null && !live.isClosed) return live;
    if (_disposed) return null;
    final PeerConnectionPort port;
    try {
      port = await _portFactory(iceServers);
    } on Object {
      // Chỉ khi chính việc dựng kết nối thất bại mới coi là không hỗ trợ.
      _unsupported = true;
      _session = null;
      _notify();
      return null;
    }
    if (_disposed) {
      // Bị huỷ trong lúc chờ: đóng cổng vừa dựng, không để rò PeerConnection.
      unawaited(_closePort(port));
      return null;
    }
    final session = PeerSession(
      polite: polite,
      port: port,
      send: _send,
      onRemoteStream: _onRemote,
      onState: _onState,
    );
    _session = session;
    try {
      await session.attachLocal(_local);
    } on Object {
      if (identical(_session, session)) _session = null;
      await session.hangup(notify: false);
      _notify();
      return null;
    }
    _unsupported = false;
    return session;
  }

  Future<void> _closePort(PeerConnectionPort port) async {
    try {
      await port.close();
    } on Object {
      // Đã đóng.
    }
  }

  void _onRemote(MediaStreamHandle? stream) {
    _remote = stream;
    _notify();
  }

  void _onState(PeerState s) {
    _state = s;
    _lostTimer?.cancel();
    _lostTimer = null;
    if (s == PeerState.disconnected || s == PeerState.failed) {
      _lostTimer = Timer(lostAfter, () {
        _videoLost = true;
        _notify();
      });
    } else if (_videoLost) {
      _videoLost = false;
    }
    _notify();
  }

  /// Tín hiệu từ đối phương. Chỉ `offer` mới mở phiên: ICE/answer đến muộn sau
  /// khi gác máy hoặc đối phương rời bị bỏ qua (không dựng "phiên ma").
  Future<void> handleSignal(SignalMessage message) => _enqueue(() async {
    if (message.type == SignalType.hangup) {
      final payload = message.payload;
      if (payload is Map && payload['reason'] == 'displaced') {
        _displaced = true;
      }
      await _closeSession(notify: false);
      _notify();
      return;
    }
    final live = hasLiveSession ? _session : null;
    if (live == null && message.type != SignalType.offer) return;
    if (message.type == SignalType.offer && _displaced) _displaced = false;
    if (message.type == SignalType.offer) {
      if (_hungUp) {
        _hungUp = false;
        _notify();
      }
    }
    try {
      await (live ?? await _ensure())?.handleSignal(
        message.type,
        message.payload,
      );
    } on Object {
      // Ứng viên ICE lỗi (đã bỏ qua offer): không ảnh hưởng phiên.
    }
  });

  bool get hasLiveSession => _session != null && !_session!.isClosed;

  Future<void> _closeSession({required bool notify}) async {
    final s = _session;
    _session = null;
    _lostTimer?.cancel();
    _lostTimer = null;
    _videoLost = false;
    if (s != null && !s.isClosed) await s.hangup(notify: notify);
    _remote = null;
    _state = PeerState.idle;
  }

  /// Gác máy: gửi `hangup`, ngừng nhận video (bảng trắng vẫn dùng được).
  Future<void> hangup() => _enqueue(() async {
    _hungUp = true;
    await _closeSession(notify: true);
    _notify();
  });

  /// Gọi lại sau khi đã gác máy.
  Future<void> callAgain() => _enqueue(() async {
    _hungUp = false;
    if (_peerPresent) await _ensure();
    _notify();
  });

  // ---- Media cục bộ ----

  void toggleMic() {
    final t = _local?.firstTrack(MediaKind.audio);
    if (t == null) return;
    t.enabled = !t.enabled;
    _notify();
  }

  void toggleCamera() {
    final t = _local?.firstTrack(MediaKind.video);
    if (t == null) return;
    t.enabled = !t.enabled;
    _notify();
  }

  Future<bool> switchCamera() async =>
      await _local?.firstTrack(MediaKind.video)?.switchCamera() ?? false;

  Future<void> toggleSpeaker() async {
    _speakerOn = !_speakerOn;
    _notify();
    await _audio?.setSpeakerOn(on: _speakerOn);
  }

  /// Nhận media cấp muộn (vào lớp không media, sau đó cấp quyền). Thay track
  /// theo `kind` trong phiên đang chạy (gây đàm phán lại, perfect negotiation
  /// lo). Lỗi ném cho bên gọi để báo.
  Future<void> adoptLocalMedia(MediaStreamHandle stream) => _enqueue(() async {
    final old = _local;
    _local = stream;
    final session = hasLiveSession ? _session : null;
    if (session != null) {
      for (final kind in MediaKind.values) {
        final track = stream.firstTrack(kind);
        if (track != null) await session.replaceTrack(kind, track, stream);
      }
    }
    if (old != null && old != stream) unawaited(old.stop());
    _notify();
  });

  /// Rời lớp: gửi hangup (nếu còn phiên), tắt mọi track, bỏ phiên.
  Future<void> close() => _enqueue(() async {
    await _closeSession(notify: true);
    final s = _local;
    _local = null;
    if (s != null) await s.stop();
  });

  @override
  void dispose() {
    _disposed = true;
    _lostTimer?.cancel();
    final s = _session;
    _session = null;
    if (s != null && !s.isClosed) unawaited(s.hangup(notify: false));
    final l = _local;
    _local = null;
    if (l != null) unawaited(l.stop());
    super.dispose();
  }
}
