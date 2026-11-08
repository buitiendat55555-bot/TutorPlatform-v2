import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

/// Trạng thái sảnh chờ: quyền, xem trước camera, bật/tắt mic/cam, loa ngoài.
///
/// Không bao giờ tự hiện hộp thoại quyền: [init] chỉ kiểm tra; [requestAccess]
/// chỉ được gọi SAU khi màn hình đã giải thích lý do và người dùng đồng ý.
/// Vào lớp không cần media (chỉ bảng trắng + nghe) luôn được phép.
class LobbyController extends ChangeNotifier {
  new({
    required this._permissions,
    required this._source,
    this.mediaTimeout = const Duration(seconds: 8),
  });

  final MediaPermissionService _permissions;
  final LocalMediaSource _source;
  final Duration mediaTimeout;

  MediaAccess? _access;
  MediaStreamHandle? _stream;
  MediaProblem? _problem;
  bool _checking = true;
  bool _micOn = true;
  bool _camOn = true;
  bool _speakerOn = true;
  bool _disposed = false;
  bool _handedOff = false;
  int _round = 0;

  /// `null` khi chưa kiểm tra xong.
  MediaAccess? get access => _access;
  MediaStreamHandle? get stream => _stream;
  MediaProblem? get problem => _problem;
  bool get checking => _checking;
  bool get micOn => _micOn && (_stream?.hasAudio ?? false);
  bool get camOn => _camOn && (_stream?.hasVideo ?? false);
  bool get speakerOn => _speakerOn;
  bool get hasMedia => _stream != null;

  /// Còn thiếu quyền (hiện thẻ giải thích + nút "Cho phép").
  bool get needsPermission => _access != null && !_access!.allGranted;

  /// Phải mở cài đặt hệ thống để cấp quyền.
  bool get needsSettings => _access?.needsSettings ?? false;

  void _notify() {
    if (!_disposed) notifyListeners();
  }

  /// Kiểm tra quyền (không hỏi). Đã có quyền nào thì mở media xem trước.
  Future<void> init() async {
    _checking = true;
    _notify();
    _access = await _permissions.check();
    await _openIfPermitted();
  }

  /// Quay lại từ cài đặt hệ thống: kiểm lại và mở media nếu đã được cấp.
  Future<void> refresh() async {
    final before = _access;
    final now = await _permissions.check();
    if (before != null &&
        before.camera == now.camera &&
        before.microphone == now.microphone) {
      return;
    }
    _access = now;
    await _openIfPermitted();
  }

  /// Gọi sau khi người dùng đồng ý ở hộp giải thích.
  Future<void> requestAccess() async {
    _checking = true;
    _notify();
    _access = await _permissions.request();
    await _openIfPermitted();
  }

  Future<bool> openSettings() => _permissions.openSettings();

  Future<void> _openIfPermitted() async {
    final access = _access!;
    final round = ++_round;
    await _closeStream();
    if (_disposed) return;
    if (!access.anyGranted) {
      _problem = MediaProblem.denied;
      _checking = false;
      _notify();
      return;
    }
    final media = await openLocalMedia(
      _source,
      video: access.cameraGranted,
      audio: access.microphoneGranted,
      timeout: mediaTimeout,
      onLate: (m) => _adopt(m, round),
    );
    _adopt(media, round);
  }

  void _adopt(LocalMedia media, int round) {
    if (_disposed || _handedOff || round != _round) {
      // Kết quả của vòng cũ hoặc sảnh đã đóng: tắt luồng.
      _stopQuietly(media.stream);
      return;
    }
    if (_stream != media.stream) _stopQuietly(_stream);
    _stream = media.stream;
    _problem = media.problem;
    _checking = false;
    _applyEnabled();
    _notify();
  }

  void _applyEnabled() {
    _stream?.firstTrack(MediaKind.audio)?.enabled = _micOn;
    _stream?.firstTrack(MediaKind.video)?.enabled = _camOn;
  }

  void toggleMic() {
    _micOn = !_micOn;
    _applyEnabled();
    _notify();
  }

  void toggleCamera() {
    _camOn = !_camOn;
    _applyEnabled();
    _notify();
  }

  Future<bool> switchCamera() async =>
      await _stream?.firstTrack(MediaKind.video)?.switchCamera() ?? false;

  void toggleSpeaker() {
    _speakerOn = !_speakerOn;
    _notify();
  }

  /// Chuyển luồng xem trước cho phòng học (sảnh không tắt nó nữa).
  MediaStreamHandle? takeMedia() {
    _handedOff = true;
    final s = _stream;
    _stream = null;
    return s;
  }

  Future<void> _closeStream() async {
    final s = _stream;
    _stream = null;
    if (s != null) await s.stop();
  }

  void _stopQuietly(MediaStreamHandle? s) {
    if (s != null) unawaited(s.stop());
  }

  @override
  void dispose() {
    _disposed = true;
    if (!_handedOff) _stopQuietly(_stream);
    _stream = null;
    super.dispose();
  }
}
