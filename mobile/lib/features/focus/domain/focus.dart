import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:tutorplatform/core/network/api_exception.dart';

/// Chế độ tập trung (Đợt 4 B4): 25 phút, cây lớn dần, rời app thì héo.
enum FocusStatus { running, completed, wilted }

FocusStatus _status(Object? v) => switch (v) {
  'Completed' => FocusStatus.completed,
  'Wilted' => FocusStatus.wilted,
  _ => FocusStatus.running,
};

class FocusSession {
  const new({
    required this.id,
    required this.status,
    required this.startedAt,
    required this.durationSeconds,
    this.xpAwarded = 0,
  });

  factory fromJson(Map<String, Object?> j) => FocusSession(
    id: j['id']! as String,
    status: _status(j['status']),
    startedAt: DateTime.parse(j['startedAt']! as String),
    durationSeconds: (j['durationSeconds'] as num?)?.toInt() ?? 1500,
    xpAwarded: (j['xpAwarded'] as num?)?.toInt() ?? 0,
  );

  final String id;
  final FocusStatus status;
  final DateTime startedAt;
  final int durationSeconds;
  final int xpAwarded;

  Duration get duration => Duration(seconds: durationSeconds);
}

class FocusTree {
  const new({required this.status, required this.startedAt});

  final FocusStatus status;
  final DateTime startedAt;
}

class FocusSummary {
  const new({
    this.completedToday = 0,
    this.xpSessionsLeftToday = 4,
    this.totalCompleted = 0,
    this.totalMinutes = 0,
    this.totalXp = 0,
    this.running,
    this.garden = const [],
    this.sessionSeconds = 1500,
    this.xpToday = 0,
    this.streakDays = 0,
  });

  factory fromJson(Map<String, Object?> j) => FocusSummary(
    completedToday: (j['completedToday'] as num?)?.toInt() ?? 0,
    xpSessionsLeftToday: (j['xpSessionsLeftToday'] as num?)?.toInt() ?? 0,
    totalCompleted: (j['totalCompleted'] as num?)?.toInt() ?? 0,
    totalMinutes: (j['totalMinutes'] as num?)?.toInt() ?? 0,
    totalXp: (j['totalXp'] as num?)?.toInt() ?? 0,
    running: switch (j['running']) {
      final Map<Object?, Object?> m => FocusSession.fromJson(
        m.cast<String, Object?>(),
      ),
      _ => null,
    },
    garden: [
      for (final t in (j['garden'] as List?) ?? const [])
        if (t case final Map<Object?, Object?> m)
          FocusTree(
            status: _status(m['status']),
            startedAt: DateTime.parse(m['startedAt']! as String),
          ),
    ],
    sessionSeconds: (j['sessionSeconds'] as num?)?.toInt() ?? 1500,
    xpToday: (j['xpToday'] as num?)?.toInt() ?? 0,
    streakDays: (j['streakDays'] as num?)?.toInt() ?? 0,
  );

  final int completedToday;
  final int xpSessionsLeftToday;
  final int totalCompleted;
  final int totalMinutes;
  final int totalXp;
  final FocusSession? running;
  final List<FocusTree> garden;

  /// Điểm XP từ các phiên hoàn thành hôm nay (giờ VN, Đợt 12).
  final int xpToday;

  /// Số ngày liên tiếp có phiên hoàn thành (hôm nay chưa học thì tính từ hôm
  /// qua). Máy chủ cũ không gửi ⇒ 0.
  final int streakDays;

  /// Độ dài một phiên mới theo máy chủ: 1500 giây; 60 khi stack local bật cờ
  /// demo (`demo-local.sh --short-focus`).
  final int sessionSeconds;

  /// Số phút ghi trên nhãn ("Bắt đầu 25 phút"), làm tròn lên, ít nhất 1.
  int get sessionMinutes =>
      sessionSeconds <= 60 ? 1 : (sessionSeconds + 59) ~/ 60;
}

class FocusCompletion {
  const new({
    required this.xpAwarded,
    required this.dailyCapReached,
    required this.completedToday,
  });

  factory fromJson(Map<String, Object?> j) => FocusCompletion(
    xpAwarded: (j['xpAwarded'] as num?)?.toInt() ?? 0,
    dailyCapReached: j['dailyCapReached'] == true,
    completedToday: (j['completedToday'] as num?)?.toInt() ?? 0,
  );

  final int xpAwarded;
  final bool dailyCapReached;
  final int completedToday;
}

abstract class FocusRepository {
  Future<FocusSummary> me();

  Future<FocusSession> start();

  Future<FocusCompletion> complete(String id);

  Future<void> wilt(String id);
}

enum FocusStage { loading, idle, growing, wilted, done, failed }

/// Vì sao cây héo.
enum WiltReason { leftApp, gaveUp, interrupted }

enum FocusHaptic { start, wilt, done }

class FocusState {
  const new({
    this.stage = FocusStage.loading,
    this.summary = const FocusSummary(),
    this.session,
    this.remaining = Duration.zero,
    this.total = const Duration(minutes: 25),
    this.wiltReason,
    this.awaySeconds = 0,
    this.completion,
    this.error,
    this.busy = false,
    this.streakBefore = 0,
  });

  final FocusStage stage;
  final FocusSummary summary;
  final FocusSession? session;
  final Duration remaining;
  final Duration total;
  final WiltReason? wiltReason;

  /// Đã rời app bao lâu (khi héo vì rời app).
  final int awaySeconds;
  final FocusCompletion? completion;
  final Object? error;

  /// Đang gọi máy chủ (bắt đầu / xác nhận).
  final bool busy;

  /// Chuỗi ngày học trước phiên vừa xong (Đợt 17): để màn kết quả biết chuỗi
  /// vừa tăng và chạy hiệu ứng "mở khoá" ngày mới.
  final int streakBefore;

  /// Phiên vừa xong làm chuỗi ngày học tăng (ngày đầu tiên trong ngày).
  bool get streakGrew =>
      stage == FocusStage.done && summary.streakDays > streakBefore;

  /// Tiến độ 0..1 của cây.
  double get progress => total.inMilliseconds == 0
      ? 0
      : (1 - remaining.inMilliseconds / total.inMilliseconds).clamp(0, 1);

  FocusState copyWith({
    FocusStage? stage,
    FocusSummary? summary,
    FocusSession? Function()? session,
    Duration? remaining,
    Duration? total,
    WiltReason? Function()? wiltReason,
    int? awaySeconds,
    FocusCompletion? Function()? completion,
    Object? Function()? error,
    bool? busy,
    int? streakBefore,
  }) => FocusState(
    stage: stage ?? this.stage,
    summary: summary ?? this.summary,
    session: session == null ? this.session : session(),
    remaining: remaining ?? this.remaining,
    total: total ?? this.total,
    wiltReason: wiltReason == null ? this.wiltReason : wiltReason(),
    awaySeconds: awaySeconds ?? this.awaySeconds,
    completion: completion == null ? this.completion : completion(),
    error: error == null ? this.error : error(),
    busy: busy ?? this.busy,
    streakBefore: streakBefore ?? this.streakBefore,
  );
}

/// Đồng hồ 25 phút + vòng đời app. Máy chủ giữ giờ bắt đầu và chỉ cộng XP
/// khi đủ giờ; app đếm theo đồng hồ của máy từ lúc nhận phản hồi bắt đầu
/// (không lệch đồng hồ giữa hai bên).
class FocusController extends ChangeNotifier {
  new({
    required this._repository,
    Future<void> Function(FocusHaptic kind)? haptic,
    Future<void> Function({required bool on})? keepScreenOn,
    DateTime Function()? now,
  }) : _haptic = haptic ?? ((_) async {}),
       _keepScreenOn = keepScreenOn ?? (({required on}) async {}),
       _now = now ?? DateTime.now;

  /// Rời app lâu hơn thế này thì cây héo (kéo thanh thông báo, nhận cuộc gọi
  /// nhỡ vài giây vẫn được).
  static const Duration leaveGrace = Duration(seconds: 10);

  /// Xác nhận sớm bị từ chối (lệch đồng hồ): thử lại sau chừng này.
  static const Duration retryDelay = Duration(seconds: 3);

  final FocusRepository _repository;
  final Future<void> Function(FocusHaptic kind) _haptic;
  final Future<void> Function({required bool on}) _keepScreenOn;
  final DateTime Function() _now;

  var _state = const FocusState();
  FocusState get state => _state;

  DateTime? _endsAt;
  DateTime? _leftAt;
  Timer? _ticker;
  var _completing = false;
  var _disposed = false;

  void _set(FocusState s) {
    if (_disposed) return;
    _state = s;
    notifyListeners();
  }

  /// Mở màn: tải tổng quan. Phiên còn chạy từ lần trước (app bị tắt giữa
  /// chừng) coi như đã rời app ⇒ héo.
  Future<void> load() async {
    _set(_state.copyWith(stage: FocusStage.loading, error: () => null));
    try {
      var summary = await _repository.me();
      if (summary.running case final stale?) {
        await _repository.wilt(stale.id);
        summary = await _repository.me();
      }
      _set(_state.copyWith(stage: FocusStage.idle, summary: summary));
    } on Object catch (e) {
      _set(_state.copyWith(stage: FocusStage.failed, error: () => e));
    }
  }

  Future<void> start() async {
    if (_state.busy || _state.stage == FocusStage.growing) return;
    _set(_state.copyWith(busy: true, error: () => null));
    FocusSession session;
    try {
      session = await _repository.start();
    } on Object catch (e) {
      _set(_state.copyWith(busy: false, error: () => e));
      return;
    }
    if (_disposed) return;
    _endsAt = _now().add(session.duration);
    _leftAt = null;
    _completing = false;
    unawaited(_haptic(FocusHaptic.start));
    unawaited(_keepScreenOn(on: true));
    _set(
      _state.copyWith(
        stage: FocusStage.growing,
        session: () => session,
        total: session.duration,
        remaining: session.duration,
        busy: false,
        wiltReason: () => null,
        completion: () => null,
      ),
    );
    _ticker?.cancel();
    _ticker = Timer.periodic(const Duration(seconds: 1), (_) => tick());
  }

  /// Một nhịp đồng hồ (public cho test).
  void tick() {
    if (_state.stage != FocusStage.growing || _endsAt == null) return;
    // Đang ở ngoài app: chờ quay lại mới xét.
    if (_leftAt != null) return;
    final left = _endsAt!.difference(_now());
    if (left <= Duration.zero) {
      _set(_state.copyWith(remaining: Duration.zero));
      unawaited(_complete());
    } else {
      _set(_state.copyWith(remaining: left));
    }
  }

  Future<void> _complete() async {
    if (_completing) return;
    _completing = true;
    final session = _state.session!;
    final streakBefore = _state.summary.streakDays;
    try {
      final c = await _repository.complete(session.id);
      if (_disposed) return;
      _stopTimer();
      unawaited(_haptic(FocusHaptic.done));
      final summary = await _safeSummary();
      _set(
        _state.copyWith(
          stage: FocusStage.done,
          completion: () => c,
          summary: summary,
          streakBefore: streakBefore,
        ),
      );
    } on AppException catch (e) {
      if (e.code == 'focus.too_early' && !_disposed) {
        // Đồng hồ máy nhanh hơn máy chủ vài giây: thử lại.
        await Future<void>.delayed(retryDelay);
        _completing = false;
        if (!_disposed) unawaited(_complete());
        return;
      }
      _finishWilted(WiltReason.interrupted, error: e);
    } on Object catch (e) {
      // Lỗi mạng: thử lại ở nhịp sau, phiên vẫn còn hạn 30 phút ở máy chủ.
      _completing = false;
      _set(_state.copyWith(error: () => e));
    }
  }

  /// App xuống nền (paused/hidden).
  void appLeft() {
    if (_state.stage != FocusStage.growing) return;
    _leftAt ??= _now();
  }

  /// App quay lại. Rời quá [leaveGrace] ⇒ cây héo.
  Future<void> appReturned() async {
    final left = _leftAt;
    _leftAt = null;
    if (_state.stage != FocusStage.growing || left == null) return;
    final away = _now().difference(left);
    if (away > leaveGrace) {
      await _wilt(WiltReason.leftApp, awaySeconds: away.inSeconds);
    } else {
      tick();
    }
  }

  /// Người dùng bấm Bỏ cuộc (hoặc rời màn khi đang trồng).
  Future<void> giveUp() => _wilt(WiltReason.gaveUp);

  Future<void> _wilt(WiltReason reason, {int awaySeconds = 0}) async {
    final session = _state.session;
    if (_state.stage != FocusStage.growing || session == null) return;
    _finishWilted(reason, awaySeconds: awaySeconds);
    try {
      await _repository.wilt(session.id);
    } on Object {
      // Máy chủ tự coi phiên quá hạn là héo; không chặn người dùng.
    }
    final summary = await _safeSummary();
    _set(_state.copyWith(summary: summary));
  }

  void _finishWilted(WiltReason reason, {int awaySeconds = 0, Object? error}) {
    _stopTimer();
    unawaited(_haptic(FocusHaptic.wilt));
    _set(
      _state.copyWith(
        stage: FocusStage.wilted,
        wiltReason: () => reason,
        awaySeconds: awaySeconds,
        error: () => error,
      ),
    );
  }

  Future<FocusSummary> _safeSummary() async {
    try {
      return await _repository.me();
    } on Object {
      return _state.summary;
    }
  }

  /// Về màn đầu để trồng cây mới.
  void again() {
    if (_state.stage == FocusStage.growing) return;
    _set(
      _state.copyWith(
        stage: FocusStage.idle,
        session: () => null,
        completion: () => null,
        wiltReason: () => null,
        error: () => null,
      ),
    );
  }

  void _stopTimer() {
    _ticker?.cancel();
    _ticker = null;
    _endsAt = null;
    unawaited(_keepScreenOn(on: false));
  }

  @override
  void dispose() {
    _disposed = true;
    _ticker?.cancel();
    unawaited(_keepScreenOn(on: false));
    super.dispose();
  }
}
