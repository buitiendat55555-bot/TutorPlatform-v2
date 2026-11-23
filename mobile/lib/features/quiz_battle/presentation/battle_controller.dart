// Provider family: kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'dart:async';

import 'package:flutter/foundation.dart' show immutable;
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_providers.dart';
import 'package:tutorplatform/core/realtime/realtime_errors.dart';
import 'package:tutorplatform/features/quiz_battle/domain/battle_models.dart';

/// Giai đoạn của một trận (phía người chơi).
enum BattlePhase {
  /// Đang vào phòng (`JoinMatch`).
  joining,

  /// Phòng chờ: đủ người và bấm sẵn sàng.
  waiting,

  /// Đã bắt đầu, đếm ngược tới câu đầu / chờ câu kế.
  countdown,

  /// Câu hỏi đang mở.
  question,

  /// Hiện đáp án đúng của câu vừa đóng.
  reveal,

  /// Trận đã kết thúc (thắng/thua/hoà/bỏ dở).
  finished,

  /// Không vào được phòng (không tồn tại / không phải người chơi).
  unavailable,
}

/// Thông báo thoáng qua (snackbar). [id] tăng dần để cùng một câu vẫn hiện lại.
@immutable
class BattleNotice {
  const new(this.id, this.message);

  final int id;
  final String message;
}

@immutable
class BattleState {
  const new({
    this.phase = BattlePhase.joining,
    this.code = '',
    this.subjectKey,
    this.questionCount = 5,
    this.players = const [],
    this.question,
    this.myChoice,
    this.answered = false,
    this.opponentAnswered = false,
    this.outcome,
    this.result,
    this.firstQuestionAt,
    this.clockOffset = Duration.zero,
    this.error,
    this.notice,
    this.hubStatus = HubStatus.connecting,
  });

  final BattlePhase phase;
  final String code;
  final String? subjectKey;
  final int questionCount;
  final List<BattlePlayer> players;
  final BattleQuestion? question;

  /// Lựa chọn của tôi ở câu hiện tại (`null` khi chưa chọn hoặc vào lại).
  final int? myChoice;

  /// Đã nộp (hoặc server báo đã nộp) cho câu hiện tại.
  final bool answered;
  final bool opponentAnswered;
  final QuestionOutcome? outcome;
  final MatchOutcome? result;
  final DateTime? firstQuestionAt;

  /// Giờ máy trừ giờ server (hiệu chỉnh đếm ngược).
  final Duration clockOffset;

  /// Lỗi vào phòng không nghiêm trọng (hiện nút thử lại).
  final Object? error;
  final BattleNotice? notice;
  final HubStatus hubStatus;

  BattlePlayer? player(String userId) =>
      players.where((p) => p.userId == userId).firstOrNull;

  BattlePlayer? opponentOf(String myId) =>
      players.where((p) => p.userId != myId).firstOrNull;

  /// Thời gian còn lại của câu hiện tại theo ĐỒNG HỒ SERVER (đã hiệu chỉnh).
  Duration remaining(DateTime nowUtc) {
    final q = question;
    if (q == null) return Duration.zero;
    final serverNow = nowUtc.subtract(clockOffset);
    final left = q.deadline.difference(serverNow);
    final max = Duration(seconds: q.durationSeconds);
    if (left.isNegative) return Duration.zero;
    return left > max ? max : left;
  }

  /// Thời gian còn tới câu đầu tiên (đếm ngược 3 giây).
  Duration startsIn(DateTime nowUtc) {
    final at = firstQuestionAt;
    if (at == null) return Duration.zero;
    final left = at.difference(nowUtc.subtract(clockOffset));
    return left.isNegative ? Duration.zero : left;
  }

  BattleState copyWith({
    BattlePhase? phase,
    String? code,
    String? subjectKey,
    int? questionCount,
    List<BattlePlayer>? players,
    BattleQuestion? question,
    int? myChoice,
    bool? answered,
    bool? opponentAnswered,
    QuestionOutcome? outcome,
    MatchOutcome? result,
    DateTime? firstQuestionAt,
    Duration? clockOffset,
    Object? error,
    BattleNotice? notice,
    HubStatus? hubStatus,
    bool clearChoice = false,
    bool clearOutcome = false,
    bool clearError = false,
    bool clearNotice = false,
    bool clearQuestion = false,
  }) => BattleState(
    phase: phase ?? this.phase,
    code: code ?? this.code,
    subjectKey: subjectKey ?? this.subjectKey,
    questionCount: questionCount ?? this.questionCount,
    players: players ?? this.players,
    question: clearQuestion ? null : (question ?? this.question),
    myChoice: clearChoice ? null : (myChoice ?? this.myChoice),
    answered: answered ?? this.answered,
    opponentAnswered: opponentAnswered ?? this.opponentAnswered,
    outcome: clearOutcome ? null : (outcome ?? this.outcome),
    result: result ?? this.result,
    firstQuestionAt: firstQuestionAt ?? this.firstQuestionAt,
    clockOffset: clockOffset ?? this.clockOffset,
    error: clearError ? null : (error ?? this.error),
    notice: clearNotice ? null : (notice ?? this.notice),
    hubStatus: hubStatus ?? this.hubStatus,
  );
}

/// Một trận Quiz Battle trên `/hubs/quiz-battle`: `JoinMatch` mỗi khi hub (lại)
/// kết nối (vào lại giữa trận chơi tiếp được), sự kiện server đẩy ⇒ state,
/// nộp đáp án, sẵn sàng, rời trận. Server là nguồn thời gian duy nhất; client
/// chỉ hiệu chỉnh độ lệch đồng hồ theo thời điểm nhận sự kiện.
class BattleController extends Notifier<BattleState> {
  new(this.matchId);

  final String matchId;

  bool _disposed = false;
  bool _joining = false;
  int _noticeSeq = 0;

  String get myId => ref.read(currentUserIdProvider) ?? '';
  DateTime _now() => ref.read(nowProvider)().toUtc();

  @override
  BattleState build() {
    final hub = ref.read(hubManagerProvider);
    final cleanups = <void Function()>[hub.acquire(HubName.quizBattle)];

    void on(String event, void Function(Map<Object?, Object?> e) handler) {
      cleanups.add(
        hub.on(HubName.quizBattle, event, (args) {
          final e = args?.firstOrNull;
          if (_disposed || e is! Map) return;
          final id = e['matchId'];
          if (id != null && '$id'.toLowerCase() != matchId.toLowerCase()) {
            return;
          }
          handler(e);
        }),
      );
    }

    on('OpponentJoined', _onOpponentJoined);
    on('PlayerPresenceChanged', _onPresence);
    on('PlayerReady', _onReady);
    on('MatchStarted', _onMatchStarted);
    on('QuestionStarted', _onQuestionStarted);
    on('OpponentAnswered', _onOpponentAnswered);
    on('QuestionResult', _onQuestionResult);
    on('MatchFinished', _onMatchFinished);

    final sub = hub.statusChanges.listen((change) {
      if (change.$1 != HubName.quizBattle || _disposed) return;
      state = state.copyWith(hubStatus: change.$2);
      if (change.$2 == HubStatus.connected) unawaited(_join());
    });
    cleanups.add(() => unawaited(sub.cancel()));

    ref.onDispose(() {
      _disposed = true;
      for (final c in cleanups) {
        c();
      }
    });

    if (hub.isConnected(HubName.quizBattle)) {
      scheduleMicrotask(() => unawaited(_join()));
    }
    return BattleState(hubStatus: hub.statusOf(HubName.quizBattle));
  }

  // ---- Vào phòng ----------------------------------------------------------

  Future<void> _join() async {
    if (_joining || _disposed) return;
    _joining = true;
    try {
      final res = await ref.read(hubManagerProvider).invoke(
        HubName.quizBattle,
        'JoinMatch',
        [matchId],
      );
      if (_disposed) return;
      final snap = MatchSnapshot.tryParse(res);
      if (snap == null) {
        state = state.copyWith(
          phase: BattlePhase.unavailable,
          error: const FormatException('JoinMatch'),
        );
        return;
      }
      _applySnapshot(snap);
    } on Object catch (e) {
      if (_disposed) return;
      final code = realtimeErrorCode(e);
      if (code != null && battleUnavailableCodes.contains(code)) {
        state = state.copyWith(phase: BattlePhase.unavailable, error: e);
      } else if (state.phase == BattlePhase.joining) {
        state = state.copyWith(error: e);
      } else {
        _notify(realtimeErrorMessage(e));
      }
    } finally {
      _joining = false;
    }
  }

  void _applySnapshot(MatchSnapshot snap) {
    var next = state.copyWith(
      code: snap.code,
      subjectKey: snap.subjectKey,
      questionCount: snap.questionCount,
      players: snap.players,
      clearError: true,
    );
    final serverTime = snap.serverTime;
    if (serverTime != null) {
      next = next.copyWith(clockOffset: _now().difference(serverTime));
    }
    switch (snap.status) {
      case 'Finished' || 'Abandoned':
        next = next.copyWith(
          phase: BattlePhase.finished,
          result: snap.result,
          clearQuestion: true,
        );
      case 'InProgress':
        final q = snap.currentQuestion;
        next = q == null
            ? next.copyWith(phase: BattlePhase.countdown)
            : next.copyWith(
                phase: BattlePhase.question,
                question: q,
                answered: snap.hasAnsweredCurrent,
                opponentAnswered: false,
                clearChoice: true,
                clearOutcome: true,
              );
      default:
        next = next.copyWith(phase: BattlePhase.waiting);
    }
    state = next;
  }

  /// Thử vào lại sau lỗi.
  void retry() {
    final hub = ref.read(hubManagerProvider);
    state = state.copyWith(clearError: true);
    if (hub.isConnected(HubName.quizBattle)) {
      unawaited(_join());
    } else {
      hub.retry(HubName.quizBattle);
    }
  }

  // ---- Sự kiện server đẩy -------------------------------------------------

  void _onOpponentJoined(Map<Object?, Object?> e) {
    final id = e['userId'];
    if (id is! String || id == myId) return;
    final others = state.players.where((p) => p.userId != id);
    state = state.copyWith(
      players: [
        ...others,
        BattlePlayer(
          userId: id,
          displayName: (e['displayName'] as String?) ?? '',
        ),
      ],
    );
  }

  void _onPresence(Map<Object?, Object?> e) {
    final id = e['userId'];
    if (id is! String) return;
    final connected = e['connected'] == true;
    state = state.copyWith(
      players: [
        for (final p in state.players)
          if (p.userId == id) p.copyWith(connected: connected) else p,
      ],
    );
  }

  void _onReady(Map<Object?, Object?> e) {
    final id = e['userId'];
    if (id is! String) return;
    state = state.copyWith(
      players: [
        for (final p in state.players)
          if (p.userId == id) p.copyWith(ready: true) else p,
      ],
    );
  }

  void _onMatchStarted(Map<Object?, Object?> e) {
    final startedAt = DateTime.tryParse('${e['startedAt']}');
    final first = DateTime.tryParse('${e['firstQuestionAt']}');
    state = state.copyWith(
      phase: BattlePhase.countdown,
      questionCount: (e['questionCount'] as num?)?.toInt(),
      firstQuestionAt: first?.toUtc(),
      clockOffset: startedAt == null
          ? null
          : _now().difference(startedAt.toUtc()),
      players: [for (final p in state.players) p.copyWith(score: 0)],
      clearQuestion: true,
      clearOutcome: true,
      clearChoice: true,
    );
  }

  void _onQuestionStarted(Map<Object?, Object?> e) {
    final q = BattleQuestion.tryParse(e);
    if (q == null) return;
    state = state.copyWith(
      phase: BattlePhase.question,
      question: q,
      answered: false,
      opponentAnswered: false,
      clockOffset: _now().difference(q.startedAt),
      clearChoice: true,
      clearOutcome: true,
    );
  }

  void _onOpponentAnswered(Map<Object?, Object?> e) {
    final id = e['userId'];
    if (id is! String || id == myId) return;
    final idx = (e['questionIndex'] as num?)?.toInt();
    if (idx != null && idx != state.question?.index) return;
    state = state.copyWith(opponentAnswered: true);
  }

  void _onQuestionResult(Map<Object?, Object?> e) {
    final o = QuestionOutcome.tryParse(e);
    if (o == null) return;
    state = state.copyWith(
      phase: BattlePhase.reveal,
      outcome: o,
      answered: true,
      players: [
        for (final p in state.players)
          if (o.of(p.userId) case final r?) p.copyWith(score: r.score) else p,
      ],
    );
    final mine = o.of(myId);
    if (mine != null && mine.choice != null) {
      unawaited(
        mine.correct
            ? HapticFeedback.lightImpact()
            : HapticFeedback.selectionClick(),
      );
    }
  }

  void _onMatchFinished(Map<Object?, Object?> e) {
    final r = MatchOutcome.tryParse(e);
    if (r == null) return;
    state = state.copyWith(
      phase: BattlePhase.finished,
      result: r,
      players: [
        for (final p in state.players)
          if (r.of(p.userId) case final f?) p.copyWith(score: f.score) else p,
      ],
    );
  }

  // ---- Hành động của người chơi ------------------------------------------

  void _notify(String message) {
    _noticeSeq += 1;
    state = state.copyWith(notice: BattleNotice(_noticeSeq, message));
  }

  void clearNotice() {
    if (state.notice != null) state = state.copyWith(clearNotice: true);
  }

  /// Báo sẵn sàng (cần đủ hai người).
  Future<void> ready() async {
    final me = state.player(myId);
    if (me == null || me.ready) return;
    state = state.copyWith(
      players: [
        for (final p in state.players)
          if (p.userId == myId) p.copyWith(ready: true) else p,
      ],
    );
    try {
      await ref.read(hubManagerProvider).invoke(HubName.quizBattle, 'Ready');
    } on Object catch (e) {
      if (_disposed) return;
      state = state.copyWith(
        players: [
          for (final p in state.players)
            if (p.userId == myId) p.copyWith(ready: false) else p,
        ],
      );
      _notify(realtimeErrorMessage(e));
    }
  }

  /// Chọn đáp án [choice] (0–3); khoá ngay, chỉ nộp một lần.
  Future<void> submit(int choice) async {
    final q = state.question;
    if (q == null ||
        state.phase != BattlePhase.question ||
        state.answered ||
        state.remaining(_now()) == Duration.zero) {
      return;
    }
    state = state.copyWith(myChoice: choice, answered: true);
    try {
      await ref.read(hubManagerProvider).invoke(
        HubName.quizBattle,
        'SubmitAnswer',
        [q.index, choice],
      );
    } on Object catch (e) {
      if (_disposed) return;
      final code = realtimeErrorCode(e);
      if (code == 'quiz_battle.already_answered' ||
          code == 'quiz_battle.question_closed') {
        return; // Server đã chốt; chờ QuestionResult.
      }
      // Không gửi được (mất mạng…) ⇒ mở khoá để thử lại khi còn thời gian.
      if (state.question?.index == q.index &&
          state.phase == BattlePhase.question) {
        state = state.copyWith(answered: false, clearChoice: true);
      }
      _notify(realtimeErrorMessage(e));
    }
  }

  /// Rời trận (giữa trận tính như mất kết nối ⇒ thua nếu không quay lại).
  Future<void> leave() async {
    try {
      await ref
          .read(hubManagerProvider)
          .invoke(HubName.quizBattle, 'LeaveMatch');
    } on Object {
      // Đã mất kết nối: server tự xử lý.
    }
  }
}

final battleProvider = NotifierProvider.autoDispose
    .family<BattleController, BattleState, String>(BattleController.new);
