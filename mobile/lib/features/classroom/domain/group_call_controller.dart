import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/domain/peer_session.dart';
import 'package:tutorplatform/features/classroom/domain/video_call_controller.dart';

/// Mesh tối đa 5 người (1 gia sư + 4 học viên) ⇒ mỗi máy ≤ 4 phiên.
const int maxMeshPeers = 4;

/// Gửi tín hiệu tới đúng một người (`SendSignal` có `toUserId`).
typedef TargetedSignalSender = void Function(
  String toUserId,
  OutgoingSignal signal,
);

/// Bên nhường khi va chạm offer trong một cặp: gia sư không bao giờ nhường;
/// học viên nhường gia sư; giữa hai học viên, người có id lớn hơn nhường (hai
/// bên tính ra cùng kết quả mà không cần trao đổi).
bool meshPolite({
  required String myId,
  required String peerId,
  required String tutorId,
}) {
  if (myId == tutorId) return false;
  if (peerId == tutorId) return true;
  return myId.compareTo(peerId) > 0;
}

/// Cuộc gọi của lớp nhóm (ADR 0023): WebRTC **mesh**, mỗi người khác trong
/// phòng một [VideoCallController] riêng (tái dùng nguyên logic perfect
/// negotiation của buổi 1-1) cùng chia sẻ một luồng camera/micro cục bộ. Tín
/// hiệu có đích (`toUserId`) và được phân theo `fromUserId`.
class GroupCallController extends ChangeNotifier implements ClassCall {
  new({
    required this.myId,
    required this.tutorId,
    required this.iceServers,
    required this._portFactory,
    required TargetedSignalSender sendSignal,
    MediaStreamHandle? localMedia,
    this._audio,
    this.lostAfter = videoLostAfter,
  }) : _send = sendSignal,
       _local = localMedia;

  final String myId;
  final String tutorId;
  final List<IceServer> iceServers;
  final PeerPortFactory _portFactory;
  final TargetedSignalSender _send;
  final AudioRouter? _audio;
  final Duration lostAfter;

  final Map<String, VideoCallController> _peers = {};

  /// Đợt 15: camera của từng người theo tín hiệu `media` (thiếu = chưa báo).
  final Map<String, bool> _peerVideo = {};
  MediaStreamHandle? _local;
  bool _hungUp = false;
  bool _speakerOn = true;
  bool _disposed = false;

  /// Id những người đang có phiên (theo thứ tự vào).
  List<String> get peerIds => List.unmodifiable(_peers.keys);

  /// Video của [userId] (`null` nếu chưa lên hình / không có phiên).
  MediaStreamHandle? remoteOf(String userId) => _peers[userId]?.remoteStream;

  /// [userId] đã báo tắt camera (hoặc vào lớp không có camera) — ô của họ hiện
  /// ảnh đại diện + "Chưa bật camera" thay vì khung đen.
  bool cameraOffOf(String userId) => _peerVideo[userId] == false;

  /// Đang kết nối tới [userId] (có mặt, chưa lên hình).
  bool connectingTo(String userId) => _peers[userId]?.connecting ?? false;

  @override
  MediaStreamHandle? get localStream => _local;

  @override
  bool get hungUp => _hungUp;

  @override
  bool get speakerOn => _speakerOn;

  /// Mất hình với ít nhất một người quá lâu.
  @override
  bool get videoLost => _peers.values.any((c) => c.videoLost);

  @override
  bool get videoReconnecting =>
      !videoLost && _peers.values.any((c) => c.videoReconnecting);

  /// Video của mình đang mở ở thiết bị khác (server thay video sang máy kia).
  @override
  bool get displaced => _peers.values.any((c) => c.displaced);

  @override
  bool get unsupported => _peers.values.any((c) => c.unsupported);

  @override
  bool get micOn => _local?.firstTrack(MediaKind.audio)?.enabled ?? false;

  @override
  bool get camOn => _local?.firstTrack(MediaKind.video)?.enabled ?? false;

  @override
  bool get hasLocalAudio => _local?.hasAudio ?? false;

  @override
  bool get hasLocalVideo => _local?.hasVideo ?? false;

  void _notify() {
    if (!_disposed) notifyListeners();
  }

  /// Mình có đang gửi hình thật không (có camera và đang bật).
  bool get _sendingVideo => hasLocalVideo && camOn;

  /// Báo trạng thái camera của mình cho [peerId] (Đợt 15).
  void _announce(String peerId) {
    if (_disposed) return;
    _send(peerId, OutgoingSignal(SignalType.media, {'video': _sendingVideo}));
  }

  void _announceAll() => _peers.keys.toList().forEach(_announce);

  VideoCallController? _create(String peerId) {
    if (_disposed || peerId == myId) return null;
    final existing = _peers[peerId];
    if (existing != null) return existing;
    if (_peers.length >= maxMeshPeers) return null;
    final call = VideoCallController(
      polite: meshPolite(myId: myId, peerId: peerId, tutorId: tutorId),
      iceServers: iceServers,
      portFactory: _portFactory,
      sendSignal: (s) => _send(peerId, s),
      localMedia: _local,
      lostAfter: lostAfter,
      ownsLocalMedia: false,
    )..addListener(_notify);
    _peers[peerId] = call;
    return call;
  }

  /// Lần đổi danh sách trước còn đang chạy (có await) — các lần sau xếp hàng
  /// sau nó (Đợt 9: hai người rời gần như cùng lúc ⇒ hai lần gọi chồng nhau,
  /// `_peers.remove(id)!` ném lỗi và bỏ dở phiên của người khác).
  Future<void> _peersOp = Future<void>.value();

  /// Danh sách người khác trong phòng đổi: người mới ⇒ mở phiên (trừ khi đã
  /// gác máy), người rời ⇒ đóng phiên (không gửi hangup). Các lần gọi chạy
  /// tuần tự theo thứ tự gọi.
  Future<void> setPeers(Iterable<String> ids) {
    final snapshot = ids.toList();
    final next = _peersOp.then((_) => _applyPeers(snapshot));
    _peersOp = next.then<void>((_) {}, onError: (Object _) {});
    return next;
  }

  Future<void> _applyPeers(List<String> ids) async {
    if (_disposed) return;
    final wanted = ids.where((id) => id != myId).toSet();
    final gone = _peers.keys.where((id) => !wanted.contains(id)).toList();
    for (final id in gone) {
      final call = _peers.remove(id);
      _peerVideo.remove(id);
      if (call == null) continue;
      call.removeListener(_notify);
      await call.setPeerPresent(present: false);
      call.dispose();
    }
    for (final id in wanted) {
      if (_disposed) return;
      final known = _peers.containsKey(id);
      final call = _create(id);
      if (call != null && !known) {
        if (_hungUp) {
          // Đã gác máy: phiên mới cũng ở trạng thái gác, chờ "Gọi lại".
          await call.hangup();
        }
        await call.setPeerPresent(present: true);
        _announce(id);
      }
    }
    _notify();
  }

  /// Tín hiệu từ một người trong phòng. Offer từ người chưa có phiên
  /// (PeerJoined tới sau tín hiệu) ⇒ tạo phiên để không mất offer.
  Future<void> handleSignal(SignalMessage message) async {
    final from = message.fromUserId;
    if (from == null || from == myId) return;
    if (message.type == SignalType.media) {
      final payload = message.payload;
      final video = payload is Map ? payload['video'] : null;
      if (video is bool) {
        _peerVideo[from] = video;
        _notify();
      }
      return;
    }
    var call = _peers[from];
    if (call == null && message.type == SignalType.offer) {
      call = _create(from);
      if (call == null) return;
      await call.setPeerPresent(present: true);
      _announce(from);
      _notify();
    }
    if (call == null) return;
    await call.handleSignal(message);
  }

  @override
  void toggleMic() {
    final t = _local?.firstTrack(MediaKind.audio);
    if (t == null) return;
    t.enabled = !t.enabled;
    _notify();
  }

  @override
  void toggleCamera() {
    final t = _local?.firstTrack(MediaKind.video);
    if (t == null) return;
    t.enabled = !t.enabled;
    _announceAll();
    _notify();
  }

  @override
  Future<bool> switchCamera() async =>
      await _local?.firstTrack(MediaKind.video)?.switchCamera() ?? false;

  @override
  Future<void> toggleSpeaker() async {
    _speakerOn = !_speakerOn;
    _notify();
    await _audio?.setSpeakerOn(on: _speakerOn);
  }

  /// Gác máy với cả lớp (bảng trắng vẫn dùng được).
  @override
  Future<void> hangup() async {
    _hungUp = true;
    _notify();
    await Future.wait(_peers.values.map((c) => c.hangup()));
    _notify();
  }

  @override
  Future<void> callAgain() async {
    _hungUp = false;
    _notify();
    await Future.wait(_peers.values.map((c) => c.callAgain()));
    _announceAll();
    _notify();
  }

  /// Nhận media cấp muộn: thay track trong mọi phiên, tắt luồng cũ.
  @override
  Future<void> adoptLocalMedia(MediaStreamHandle stream) async {
    final old = _local;
    _local = stream;
    for (final call in _peers.values.toList()) {
      await call.adoptLocalMedia(stream);
    }
    if (old != null && old != stream) unawaited(old.stop());
    _announceAll();
    _notify();
  }

  /// Rời lớp: hangup với từng người, tắt camera/micro.
  @override
  Future<void> close() async {
    await Future.wait(_peers.values.toList().map((c) => c.close()));
    final s = _local;
    _local = null;
    if (s != null) await s.stop();
  }

  @override
  void dispose() {
    _disposed = true;
    for (final call in _peers.values) {
      call
        ..removeListener(_notify)
        ..dispose();
    }
    _peers.clear();
    final l = _local;
    _local = null;
    if (l != null) unawaited(l.stop());
    super.dispose();
  }
}
