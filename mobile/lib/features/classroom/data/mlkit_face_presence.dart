// Lớp mỏng nối `flutter_webrtc` + ML Kit vào cổng [FacePresenceDetector]. Chỉ
// chạy được trên thiết bị thật/emulator nên không có unit test; logic đếm giờ
// nằm ở domain/attendance_monitor.dart (test bằng bản giả).

import 'dart:async';
import 'dart:io';

import 'package:google_mlkit_face_detection/google_mlkit_face_detection.dart';
import 'package:path_provider/path_provider.dart';
import 'package:tutorplatform/features/classroom/data/webrtc_adapters.dart';
import 'package:tutorplatform/features/classroom/domain/attendance_monitor.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

/// Chụp một khung hình từ track camera đang gọi, tìm khuôn mặt bằng ML Kit
/// ngay trên máy rồi xoá khung hình. Ảnh không rời khỏi máy.
class MlKitFacePresenceDetector implements FacePresenceDetector {
  new();

  static const Duration _timeout = Duration(seconds: 8);

  FaceDetector? _detector;

  /// Lần chụp đang chạy. `captureFrame` chờ khung hình kế tiếp, không huỷ được
  /// và luôn ghi cùng một tệp ⇒ không bao giờ chụp chồng.
  Future<bool?>? _pending;
  bool _disposed = false;

  @override
  Future<bool?> faceVisible(MediaTrackHandle camera) async {
    if (_disposed || _pending != null || camera is! WebRtcTrack) return null;
    final run = _run(camera);
    _pending = run;
    unawaited(run.whenComplete(() => _pending = null));
    return await run.timeout(_timeout, onTimeout: () => null);
  }

  Future<bool?> _run(WebRtcTrack camera) async {
    File? frame;
    try {
      // `captureFrame` ghi khung hình vào đúng tệp này và không tự xoá.
      final dir = await getTemporaryDirectory();
      frame = File('${dir.path}/captureFrame.png');
      await camera.track.captureFrame();
      if (_disposed) return null;
      final detector = _detector ??= FaceDetector(
        options: FaceDetectorOptions(),
      );
      final faces = await detector.processImage(
        InputImage.fromFilePath(frame.path),
      );
      return faces.isNotEmpty;
    } on Object {
      return null;
    } finally {
      try {
        if (frame != null && frame.existsSync()) frame.deleteSync();
      } on Object {
        // Không xoá được: lần chụp sau ghi đè.
      }
    }
  }

  @override
  Future<void> dispose() async {
    _disposed = true;
    try {
      await _pending?.timeout(_timeout, onTimeout: () => null);
      await _detector?.close();
    } on Object {
      // Đã đóng.
    }
  }
}
