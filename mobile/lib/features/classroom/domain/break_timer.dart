import 'dart:async';

import 'package:flutter/foundation.dart';

/// Pha của đồng hồ giải lao.
enum BreakPhase { idle, study, rest }

/// `BreakTimerDto` từ hub (`JoinSession.breakTimer`, sự kiện
/// `BreakTimerChanged`). Mốc [startedAt] là giờ server; [clockOffset] =
/// giờ server − giờ máy lúc nhận, để mọi thiết bị đổi pha cùng lúc dù đồng
/// hồ máy lệch nhau.
@immutable
class BreakTimerConfig {
  const new({
    required this.running,
    required this.studyMinutes,
    required this.breakMinutes,
    this.startedAt,
    this.clockOffset = Duration.zero,
    this.revision = 0,
  });

  /// Đọc DTO; [receivedAt] là giờ máy lúc nhận. Dữ liệu hỏng ⇒ `null`.
  static BreakTimerConfig? tryParse(
    Object? raw, {
    required DateTime receivedAt,
  }) {
    if (raw is! Map) return null;
    final running = raw['running'];
    final study = raw['studyMinutes'];
    final rest = raw['breakMinutes'];
    if (running is! bool || study is! num || rest is! num) return null;
    final started = DateTime.tryParse('${raw['startedAt']}')?.toUtc();
    final serverNow = DateTime.tryParse('${raw['serverNow']}')?.toUtc();
    if (running && (started == null || study <= 0 || rest <= 0)) return null;
    return BreakTimerConfig(
      running: running,
      studyMinutes: study.toInt(),
      breakMinutes: rest.toInt(),
      startedAt: running ? started : null,
      clockOffset: serverNow == null
          ? Duration.zero
          : serverNow.difference(receivedAt.toUtc()),
      revision: (raw['revision'] as num?)?.toInt() ?? 0,
    );
  }

  static const BreakTimerConfig stopped = BreakTimerConfig(
    running: false,
    studyMinutes: 25,
    breakMinutes: 5,
  );

  final bool running;
  final int studyMinutes;
  final int breakMinutes;
  final DateTime? startedAt;
  final Duration clockOffset;

  /// Số hiệu lần đặt/dừng trên server (tăng dần); gói tới trễ có số nhỏ hơn bị bỏ.
  final int revision;

  Duration get study => Duration(minutes: studyMinutes);
  Duration get rest => Duration(minutes: breakMinutes);
  Duration get cycle => study + rest;

  /// Trạng thái ở thời điểm [localNow] (giờ máy).
  BreakStatus statusAt(DateTime localNow) {
    final start = startedAt;
    if (!running || start == null) {
      return const BreakStatus(BreakPhase.idle, Duration.zero, 0);
    }
    final serverNow = localNow.toUtc().add(clockOffset);
    var elapsed = serverNow.difference(start);
    // Đồng hồ máy chậm hơn mốc bắt đầu một chút: coi như vừa bắt đầu.
    if (elapsed.isNegative) elapsed = Duration.zero;
    final cycleMs = cycle.inMilliseconds;
    final index = elapsed.inMilliseconds ~/ cycleMs;
    final pos = Duration(milliseconds: elapsed.inMilliseconds % cycleMs);
    return pos < study
        ? BreakStatus(BreakPhase.study, study - pos, index)
        : BreakStatus(BreakPhase.rest, cycle - pos, index);
  }

  /// [count] mốc đổi pha kế tiếp sau [localNow] (giờ máy), để hẹn thông báo
  /// cục bộ khi app ở nền.
  List<BreakBoundary> upcoming(DateTime localNow, {int count = 8}) {
    final status = statusAt(localNow);
    if (status.phase == BreakPhase.idle) return const [];
    final out = <BreakBoundary>[];
    var at = localNow.add(status.remaining);
    var next = status.phase == BreakPhase.study
        ? BreakPhase.rest
        : BreakPhase.study;
    for (var i = 0; i < count; i++) {
      out.add(BreakBoundary(at, next));
      at = at.add(next == BreakPhase.rest ? rest : study);
      next = next == BreakPhase.rest ? BreakPhase.study : BreakPhase.rest;
    }
    return out;
  }

  @override
  bool operator ==(Object other) =>
      other is BreakTimerConfig &&
      other.running == running &&
      other.studyMinutes == studyMinutes &&
      other.breakMinutes == breakMinutes &&
      other.startedAt == startedAt;

  @override
  int get hashCode =>
      Object.hash(running, studyMinutes, breakMinutes, startedAt);
}

@immutable
class BreakStatus {
  const new(this.phase, this.remaining, this.cycleIndex);

  final BreakPhase phase;

  /// Thời gian còn lại của pha hiện tại.
  final Duration remaining;

  /// Chu kỳ thứ mấy (từ 0).
  final int cycleIndex;

  @override
  bool operator ==(Object other) =>
      other is BreakStatus &&
      other.phase == phase &&
      other.remaining == remaining &&
      other.cycleIndex == cycleIndex;

  @override
  int get hashCode => Object.hash(phase, remaining, cycleIndex);
}

/// Mốc đổi sang pha [next] lúc [at] (giờ máy).
@immutable
class BreakBoundary {
  const new(this.at, this.next);

  final DateTime at;
  final BreakPhase next;

  @override
  bool operator ==(Object other) =>
      other is BreakBoundary && other.at == at && other.next == next;

  @override
  int get hashCode => Object.hash(at, next);
}

/// Báo hiệu đổi pha: thông báo cục bộ (có chuông), rung, hẹn giờ khi ở nền.
/// Test thay bằng bản giả.
/// Điều khiến chuông hết giờ có thể không reo khi app ở nền (Đợt 10).
enum BreakAlertIssue {
  /// Chưa cho phép thông báo (Android 13+ phải xin).
  notifications,

  /// Chưa cho phép báo thức chính xác (Android 12+): máy ngủ sâu có thể reo
  /// trễ vài phút.
  exactAlarm,

  /// Chưa cho phép hiện toàn màn hình (Android 14+): tắt màn hình chỉ có
  /// chuông, không bật màn nghỉ.
  fullScreen,
}

abstract class BreakAlerts {
  /// Các quyền còn thiếu để chuông reo khi app ở nền / tắt màn hình.
  Future<Set<BreakAlertIssue>> issues();

  /// Xin quyền / mở cài đặt cho [issue].
  Future<void> fix(BreakAlertIssue issue);

  /// Reo + rung ngay (app đang mở).
  Future<void> ringNow(BreakPhase next);

  /// Hẹn thông báo cho các mốc [boundaries] (thay toàn bộ lịch cũ).
  Future<void> schedule(List<BreakBoundary> boundaries);

  /// Huỷ mọi thông báo đã hẹn.
  Future<void> cancelAll();
}

/// Rung phản hồi (HapticFeedback); test thay bằng bản giả.
typedef HapticPulse = Future<void> Function();

/// Đồng hồ giải lao của một phòng: tick mỗi giây, phát hiện đổi pha (reo,
/// rung, bật màn nghỉ), hẹn thông báo khi app xuống nền và huỷ khi quay lại
/// (đang mở thì tự reo, không để thông báo hẹn reo trùng).
class BreakTimerController extends ChangeNotifier {
  new({
    required this._alerts,
    required this._haptic,
    DateTime Function()? now,
    this.tick = const Duration(seconds: 1),
    this.notifyUntil,
  }) : _now = now ?? DateTime.now;

  final BreakAlerts _alerts;
  final HapticPulse _haptic;
  final DateTime Function() _now;
  final Duration tick;

  /// Không hẹn thông báo sau mốc này (hết cửa sổ vào lớp): gia sư dừng đồng
  /// hồ khi app học viên ở nền và mất hub thì máy cũng không reo mãi.
  final DateTime? notifyUntil;

  BreakTimerConfig _config = BreakTimerConfig.stopped;
  BreakStatus _status = const BreakStatus(BreakPhase.idle, Duration.zero, 0);
  Timer? _timer;
  bool _foreground = true;
  bool _breakScreen = false;

  /// Đã từng có đồng hồ chạy ⇒ mới đụng tới thông báo (không xin quyền thông
  /// báo giữa buổi khi lớp không dùng đồng hồ).
  bool _used = false;
  bool _disposed = false;

  BreakTimerConfig get config => _config;
  BreakStatus get status => _status;
  bool get running => _config.running;

  /// Đang hiện màn nghỉ (bài tập mắt). Người dùng có thể đóng sớm.
  bool get showBreakScreen => _breakScreen;

  /// Vừa đổi pha: lớp phủ nhấp nháy vài giây để thấy ngay cả khi tắt tiếng.
  bool get flashing => _flashing;
  bool _flashing = false;
  Timer? _flashTimer;

  /// Thời gian nhấp nháy sau mỗi lần đổi pha.
  static const flashDuration = Duration(seconds: 6);

  /// Quyền còn thiếu để chuông reo khi app ở nền (hiện hướng dẫn).
  Set<BreakAlertIssue> get alertIssues => _issues;
  Set<BreakAlertIssue> _issues = const {};

  Future<void> _checkIssues() async {
    if (!_used || _disposed) return;
    try {
      final issues = await _alerts.issues();
      if (_disposed) return;
      if (!setEquals(issues, _issues)) {
        _issues = issues;
        _notify();
      }
    } on Object {
      // Không đọc được quyền: không hiện hướng dẫn.
    }
  }

  /// Người dùng bấm "Cho phép" ở hướng dẫn.
  Future<void> fixAlertIssue(BreakAlertIssue issue) async {
    try {
      await _alerts.fix(issue);
    } on Object {
      // Máy không có màn cài đặt tương ứng.
    }
    await _checkIssues();
  }

  void _flash() {
    _flashTimer?.cancel();
    _flashing = true;
    _flashTimer = Timer(flashDuration, () {
      _flashing = false;
      _notify();
    });
  }

  void _notify() {
    if (!_disposed) notifyListeners();
  }

  /// Nhận trạng thái mới từ hub.
  void apply(BreakTimerConfig config) {
    if (_disposed) return;
    // Gói tới trễ (hai lệnh đặt/dừng sát nhau) ⇒ bỏ.
    if (config.revision > 0 && config.revision < _config.revision) return;
    if (config.running && !_used) {
      _used = true;
      unawaited(_checkIssues());
    }
    final changed = config != _config;
    _config = config;
    _timer?.cancel();
    _timer = null;
    _status = config.statusAt(_now());
    if (config.running) {
      _timer = Timer.periodic(tick, (_) => _onTick());
      // Vào lớp giữa giờ nghỉ ⇒ hiện màn nghỉ; nhận lại đúng cấu hình cũ (nối
      // lại hub) thì giữ nguyên màn hình người dùng đang xem.
      if (changed) _breakScreen = _status.phase == BreakPhase.rest;
    } else {
      _breakScreen = false;
      _flashTimer?.cancel();
      _flashing = false;
    }
    if (changed) unawaited(_reschedule());
    _notify();
  }

  void _onTick() {
    if (_disposed) return;
    final prev = _status;
    final next = _config.statusAt(_now());
    _status = next;
    final flipped =
        prev.phase != BreakPhase.idle &&
        (next.phase != prev.phase || next.cycleIndex != prev.cycleIndex);
    if (flipped) {
      _breakScreen = next.phase == BreakPhase.rest;
      if (_foreground) {
        unawaited(_alerts.ringNow(next.phase));
        unawaited(_haptic());
        _flash();
      }
    }
    _notify();
  }

  /// App lên/xuống nền: xuống nền ⇒ hẹn thông báo các mốc tới; lên ⇒ huỷ hẹn
  /// (đang mở thì controller tự reo) và tính lại pha ngay.
  void setForeground({required bool foreground}) {
    if (_disposed || foreground == _foreground) return;
    _foreground = foreground;
    if (foreground) {
      final prevPhase = _status.phase;
      _status = _config.statusAt(_now());
      if (prevPhase != _status.phase) {
        _breakScreen = _status.phase == BreakPhase.rest;
        // Đổi pha lúc ở nền (chuông thông báo đã reo) ⇒ nhấp nháy khi mở lại.
        if (_config.running) _flash();
      }
      // Có thể vừa quay về từ màn cài đặt quyền.
      unawaited(_checkIssues());
      _notify();
    }
    unawaited(_reschedule());
  }

  Future<void> _reschedule() async {
    if (!_used) return;
    try {
      await _alerts.cancelAll();
      if (!_foreground && _config.running) {
        final until = notifyUntil;
        await _alerts.schedule([
          for (final b in _config.upcoming(_now()))
            if (until == null || b.at.isBefore(until)) b,
        ]);
      }
    } on Object {
      // Thiết bị không cho hẹn thông báo: vẫn còn reo khi app đang mở.
    }
  }

  /// Đóng màn nghỉ sớm (đồng hồ vẫn chạy).
  void dismissBreakScreen() {
    if (!_breakScreen) return;
    _breakScreen = false;
    _notify();
  }

  @override
  void dispose() {
    _disposed = true;
    _timer?.cancel();
    _flashTimer?.cancel();
    if (_used) unawaited(_alerts.cancelAll().catchError((Object _) {}));
    super.dispose();
  }
}
