import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:tutorplatform/features/classroom/domain/attendance.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

/// Tìm khuôn mặt trong hình camera, chạy trên máy. Tách thành cổng để logic
/// test được không cần thiết bị.
abstract class FacePresenceDetector {
  /// `null` = không kiểm được lần này (không lấy được khung hình, thiếu thư
  /// viện…), khác với `false` = kiểm được và không thấy ai.
  Future<bool?> faceVisible(MediaTrackHandle camera);

  Future<void> dispose();
}

/// Lời nhắc hiện cho học viên trước khi (và trong khi) gia sư được báo.
enum AttendancePrompt { none, idle, cameraAway, cameraOff }

/// Theo dõi treo máy trên máy HỌC VIÊN (ADR 0030): đếm thời gian không thấy
/// khuôn mặt và không chạm màn hình, nhắc học viên trước, quá ngưỡng thì báo
/// kết quả lên phòng. Không ảnh nào rời khỏi máy.
class AttendanceMonitor extends ChangeNotifier {
  new({
    required this._now,
    required this._detector,
    required this._camera,
    required this._paused,
    required this._send,
  });

  final DateTime Function() _now;
  final FacePresenceDetector _detector;

  /// Track camera đang phát tới lớp; `null` khi camera tắt/không có.
  final MediaTrackHandle? Function() _camera;

  /// Đang giải lao (hoặc máy này không phải máy đang học): không đếm.
  final bool Function() _paused;

  /// Gửi báo cáo; `false` nếu chưa tới server (thử lại ở nhịp sau).
  final Future<bool> Function(AttendanceReport report) _send;

  static const Duration tickEvery = Duration(seconds: 5);
  static const Duration sampleEvery = Duration(seconds: 10);
  static const Duration heartbeatEvery = Duration(seconds: 60);

  /// Kiểm hỏng liên tiếp chừng này lần ⇒ báo "không theo dõi được".
  static const int maxFailures = 3;

  AttendanceWatch _watch = AttendanceWatch.off;
  Timer? _timer;
  bool _foreground = true;
  bool _disposed = false;

  late DateTime _lastSeen = _now();
  late DateTime _lastTouch = _now();

  /// Lúc app ra nền; `null` khi app đang mở.
  DateTime? _leftAt;
  DateTime? _lastSample;
  bool _sampling = false;
  int _failures = 0;

  AttendanceReport? _sent;
  DateTime? _sentAt;
  bool _sending = false;

  AttendancePrompt _prompt = AttendancePrompt.none;
  AttendancePrompt get prompt => _prompt;
  AttendanceWatch get watch => _watch;

  bool get _unavailable => _failures >= maxFailures;

  /// Ngưỡng mới từ gia sư ⇒ đếm lại từ đầu. Gọi lại với cùng ngưỡng thì bỏ
  /// qua.
  void apply(AttendanceWatch watch) {
    if (_disposed || watch == _watch) return;
    _watch = watch;
    _timer?.cancel();
    _timer = null;
    _sent = null;
    _sentAt = null;
    _failures = 0;
    _lastSample = null;
    _restartCounting();
    if (watch.enabled) {
      _timer = Timer.periodic(tickEvery, (_) => tick());
      tick();
    } else {
      _setPrompt(AttendancePrompt.none);
    }
  }

  /// Học viên vừa chạm màn hình.
  void activity() {
    _lastTouch = _now();
    if (_prompt == AttendancePrompt.idle || (_sent?.idle ?? false)) {
      _evaluate();
    }
  }

  /// App ra nền: không lấy được hình nên không kiểm, thời gian vẫn chạy. Mở
  /// lại app là một thao tác.
  void setForeground({required bool foreground}) {
    if (_foreground == foreground) return;
    _foreground = foreground;
    if (!foreground) {
      // Báo ngay: hệ điều hành có thể dừng app ở nền bất cứ lúc nào.
      _leftAt = _now();
      _evaluate();
      return;
    }
    _leftAt = null;
    _lastSample = null;
    activity();
    if (_watch.enabled) tick();
  }

  /// Vào lại phòng (nối lại mạng): server có thể đã quên ⇒ báo lại ngay.
  void resend() {
    _sent = null;
    if (_watch.enabled) _evaluate();
  }

  void _restartCounting() {
    _lastSeen = _now();
    _lastTouch = _lastSeen;
    if (!_foreground) _leftAt = _lastSeen;
  }

  @visibleForTesting
  void tick() {
    if (_disposed || !_watch.enabled) return;
    if (_paused()) {
      _restartCounting();
    } else {
      _maybeSample();
    }
    _evaluate();
  }

  void _maybeSample() {
    if (_watch.cameraMinutes == null || _sampling || !_foreground) return;
    final camera = _camera();
    if (camera == null) return;
    final now = _now();
    final last = _lastSample;
    if (last != null && now.difference(last) < sampleEvery) return;
    _lastSample = now;
    unawaited(_sample(camera));
  }

  Future<void> _sample(MediaTrackHandle camera) async {
    _sampling = true;
    bool? seen;
    try {
      seen = await _detector.faceVisible(camera);
    } on Object {
      seen = null;
    } finally {
      _sampling = false;
    }
    if (_disposed || !_watch.enabled) return;
    // Trong lúc kiểm mà camera tắt/app ra nền thì lần hỏng không tính.
    if (seen == null) {
      if (!_foreground || _camera() == null) return;
      _failures++;
    } else {
      // Vừa kiểm lại được sau khi hỏng: khoảng hỏng không tính là vắng mặt.
      if (seen || _unavailable) _lastSeen = _now();
      _failures = 0;
    }
    _evaluate();
  }

  static Duration _grace(Duration limit) =>
      Duration(seconds: math.min(60, limit.inSeconds ~/ 2));

  void _evaluate() {
    if (_disposed || !_watch.enabled) return;
    final now = _now();
    var camera = AttendanceCamera.ok;
    var cameraFor = Duration.zero;
    var idle = false;
    var idleFor = Duration.zero;
    var prompt = AttendancePrompt.none;

    if (_watch.idleMinutes case final minutes?) {
      final limit = Duration(minutes: minutes);
      idleFor = _elapsed(now, _lastTouch);
      idle = idleFor >= limit;
      if (idleFor >= limit - _grace(limit)) prompt = AttendancePrompt.idle;
    }
    if (_watch.cameraMinutes case final minutes?) {
      final cameraOn = _camera() != null;
      if (cameraOn && _unavailable) {
        camera = AttendanceCamera.unavailable;
        _lastSeen = now;
      } else {
        final limit = Duration(minutes: minutes);
        cameraFor = _elapsed(now, _lastSeen);
        if (cameraFor >= limit) {
          camera = cameraOn ? AttendanceCamera.away : AttendanceCamera.off;
        }
        // Nhắc về camera nói rõ việc cần làm nên ưu tiên hơn nhắc thao tác.
        if (cameraFor >= limit - _grace(limit)) {
          prompt = cameraOn
              ? AttendancePrompt.cameraAway
              : AttendancePrompt.cameraOff;
        }
      }
    }
    final leftAt = _leftAt;
    final leftFor = _watch.appExit && leftAt != null && !_paused()
        ? _elapsed(now, leftAt)
        : null;
    _setPrompt(prompt);
    _report(
      AttendanceReport(
        camera: camera,
        cameraSeconds: cameraFor.inSeconds,
        idle: idle,
        idleSeconds: idleFor.inSeconds,
        leftApp: leftFor != null,
        leftSeconds: leftFor?.inSeconds ?? 0,
      ),
      now,
    );
  }

  /// Đồng hồ máy bị chỉnh lùi ⇒ coi như chưa trôi.
  static Duration _elapsed(DateTime now, DateTime since) {
    final d = now.difference(since);
    return d.isNegative ? Duration.zero : d;
  }

  void _report(AttendanceReport report, DateTime now) {
    final at = _sentAt;
    final due = at == null || _elapsed(now, at) >= heartbeatEvery;
    if (_sending || (report.sameState(_sent) && !due)) return;
    unawaited(_deliver(report, now));
  }

  Future<void> _deliver(AttendanceReport report, DateTime now) async {
    final watch = _watch;
    _sending = true;
    var ok = false;
    try {
      ok = await _send(report);
    } finally {
      _sending = false;
    }
    // Ngưỡng đổi trong lúc gửi: báo cáo cũ không còn giá trị.
    if (_disposed || watch != _watch) return;
    _sent = ok ? report : null;
    _sentAt = ok ? now : null;
    // Trạng thái có thể đã đổi trong lúc gửi (vd. vừa rời app): báo tiếp ngay.
    if (ok) _evaluate();
  }

  void _setPrompt(AttendancePrompt value) {
    if (_prompt == value || _disposed) return;
    _prompt = value;
    notifyListeners();
  }

  @override
  void dispose() {
    _disposed = true;
    _timer?.cancel();
    unawaited(_detector.dispose());
    super.dispose();
  }
}
