import 'dart:async';

import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/focus/data/focus_api.dart';
import 'package:tutorplatform/features/focus/domain/focus.dart';

// Fixture "Học tập trung" (Đợt 4 B4).

/// Máy chủ giả: giữ danh sách phiên, đếm XP như backend (15 XP, 4 phiên/ngày).
class FakeFocusRepository implements FocusRepository {
  new({this.garden = const [], this.completedToday = 0, this.xpLeft = 4});

  List<FocusTree> garden;
  int completedToday;
  int xpLeft;
  int totalMinutes = 0;
  int totalXp = 0;
  int xpToday = 0;
  int streakDays = 0;

  /// Phiên xong làm chuỗi tăng 1 ngày (hôm qua đã học, hôm nay chưa).
  bool streakGrows = false;

  /// Độ dài phiên theo "máy chủ" (60 = cờ demo của stack local).
  int sessionSeconds = 1500;
  FocusSession? running;
  final wilted = <String>[];
  final completed = <String>[];
  var _seq = 0;

  /// Lỗi ném cho lần `complete` kế tiếp (rồi xoá).
  AppException? completeError;
  AppException? meError;

  /// Có ⇒ `me` chờ tới khi hoàn tất (giữ màn ở trạng thái đang tải).
  Completer<void>? meGate;
  DateTime now = DateTime.utc(2026, 12, 5, 2);

  @override
  Future<FocusSummary> me() async {
    if (meGate case final gate?) await gate.future;
    if (meError case final e?) throw e;
    return FocusSummary(
      completedToday: completedToday,
      xpSessionsLeftToday: xpLeft,
      totalCompleted: garden
          .where((t) => t.status == FocusStatus.completed)
          .length,
      totalMinutes: totalMinutes,
      totalXp: totalXp,
      running: running,
      garden: garden,
      sessionSeconds: sessionSeconds,
      xpToday: xpToday,
      streakDays: streakDays,
    );
  }

  @override
  Future<FocusSession> start() async {
    if (running case final r?) await wilt(r.id);
    return running = FocusSession(
      id: 'f-${++_seq}',
      status: FocusStatus.running,
      startedAt: now,
      durationSeconds: sessionSeconds,
    );
  }

  @override
  Future<FocusCompletion> complete(String id) async {
    if (completeError case final e?) {
      completeError = null;
      throw e;
    }
    completed.add(id);
    running = null;
    completedToday++;
    totalMinutes += 25;
    final xp = xpLeft > 0 ? 15 : 0;
    if (xp > 0) xpLeft--;
    totalXp += xp;
    xpToday += xp;
    if (streakDays == 0 || streakGrows) streakDays++;
    garden = [
      FocusTree(status: FocusStatus.completed, startedAt: now),
      ...garden,
    ];
    return FocusCompletion(
      xpAwarded: xp,
      dailyCapReached: xp == 0,
      completedToday: completedToday,
    );
  }

  @override
  Future<void> wilt(String id) async {
    wilted.add(id);
    if (running?.id == id) running = null;
    garden = [FocusTree(status: FocusStatus.wilted, startedAt: now), ...garden];
  }
}

class FocusClock {
  DateTime value = DateTime(2026, 12, 5, 9);

  DateTime call() => value;

  void advance(Duration d) => value = value.add(d);
}

class FocusRig {
  new({FakeFocusRepository? repository})
    : repository = repository ?? FakeFocusRepository();

  final FakeFocusRepository repository;
  final clock = FocusClock();
  final haptics = <FocusHaptic>[];
  final screenOn = <bool>[];

  List<Override> get overrides => [
    focusRepositoryProvider.overrideWithValue(repository),
    focusClockProvider.overrideWithValue(clock.call),
    focusHapticProvider.overrideWithValue((k) async => haptics.add(k)),
    focusKeepScreenOnProvider.overrideWithValue(
      ({required on}) async => screenOn.add(on),
    ),
  ];

  FocusController controller() => FocusController(
    repository: repository,
    haptic: (k) async => haptics.add(k),
    keepScreenOn: ({required on}) async => screenOn.add(on),
    now: clock.call,
  );
}

/// Khu vườn mẫu: 5 cây lớn, 2 cây héo.
List<FocusTree> sampleGarden() => [
  for (var i = 0; i < 7; i++)
    FocusTree(
      status: i == 2 || i == 5 ? FocusStatus.wilted : FocusStatus.completed,
      startedAt: DateTime.utc(2026, 12, 4 - i, 2),
    ),
];
