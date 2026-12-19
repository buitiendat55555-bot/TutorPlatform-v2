import 'dart:async';

import 'package:flutter/foundation.dart';

/// Kiểm tra nhanh trong lớp (Đợt 4). Lịch hoàn toàn xác định từ `startsAt`
/// của server: đếm ngược → mỗi câu 20 giây trả lời + 6 giây xem
/// đáp án. Máy tự tính pha theo giờ server (bù [LiveQuiz.clockOffset]) nên mọi
/// thiết bị đổi câu cùng lúc.
@immutable
class LiveQuizQuestion {
  const new({
    required this.index,
    required this.question,
    required this.options,
    required this.opensAt,
    required this.closesAt,
    this.correctIndex,
    this.explanation,
  });

  final int index;
  final String question;
  final List<String> options;
  final DateTime opensAt;
  final DateTime closesAt;

  /// Chỉ có khi câu đã đóng (hoặc mình là gia sư).
  final int? correctIndex;
  final String? explanation;

  static LiveQuizQuestion? tryParse(Object? raw) {
    if (raw is! Map) return null;
    final index = raw['index'];
    final question = raw['question'];
    final options = raw['options'];
    final opens = DateTime.tryParse('${raw['opensAt']}')?.toUtc();
    final closes = DateTime.tryParse('${raw['closesAt']}')?.toUtc();
    if (index is! num ||
        question is! String ||
        options is! List ||
        opens == null ||
        closes == null) {
      return null;
    }
    return LiveQuizQuestion(
      index: index.toInt(),
      question: question,
      options: [for (final o in options) '$o'],
      opensAt: opens,
      closesAt: closes,
      correctIndex: (raw['correctIndex'] as num?)?.toInt(),
      explanation: raw['explanation'] as String?,
    );
  }
}

@immutable
class LiveQuizLeader {
  const new({
    required this.userId,
    required this.name,
    required this.score,
    required this.correctCount,
    required this.rank,
  });

  final String userId;
  final String name;
  final int score;
  final int correctCount;
  final int rank;

  static LiveQuizLeader? tryParse(Object? raw) {
    if (raw is! Map) return null;
    final id = raw['userId'];
    if (id is! String) return null;
    return LiveQuizLeader(
      userId: id,
      name: (raw['name'] as String?) ?? '',
      score: (raw['score'] as num?)?.toInt() ?? 0,
      correctCount: (raw['correctCount'] as num?)?.toInt() ?? 0,
      rank: (raw['rank'] as num?)?.toInt() ?? 1,
    );
  }
}

@immutable
class LiveQuizMyAnswer {
  const new({
    required this.questionIndex,
    required this.choice,
    required this.correct,
    required this.points,
  });

  final int questionIndex;
  final int choice;
  final bool correct;
  final int points;

  static LiveQuizMyAnswer? tryParse(Object? raw) {
    if (raw is! Map) return null;
    final q = raw['questionIndex'];
    final c = raw['choice'];
    if (q is! num || c is! num) return null;
    return LiveQuizMyAnswer(
      questionIndex: q.toInt(),
      choice: c.toInt(),
      correct: raw['correct'] == true,
      points: (raw['points'] as num?)?.toInt() ?? 0,
    );
  }
}

List<LiveQuizLeader> _leaders(Object? raw) => [
  if (raw is List)
    for (final e in raw) ?LiveQuizLeader.tryParse(e),
];

List<int> _counts(Object? raw) => [
  if (raw is List)
    for (final e in raw) (e as num?)?.toInt() ?? 0,
];

/// `LiveQuizDto` từ REST/hub.
@immutable
class LiveQuiz {
  const new({
    required this.quizId,
    required this.source,
    required this.startsAt,
    required this.endsAt,
    required this.stopped,
    required this.questions,
    required this.leaderboard,
    required this.answeredCounts,
    required this.myAnswers,
    this.clockOffset = Duration.zero,
  });

  final String quizId;

  /// `lecture` (lời giảng gần đây) hoặc `materials` (tài liệu, bảng trắng).
  final String source;
  final DateTime startsAt;
  final DateTime endsAt;
  final bool stopped;
  final List<LiveQuizQuestion> questions;
  final List<LiveQuizLeader> leaderboard;
  final List<int> answeredCounts;
  final Map<int, LiveQuizMyAnswer> myAnswers;
  final Duration clockOffset;

  static LiveQuiz? tryParse(Object? raw, {required DateTime receivedAt}) {
    if (raw is! Map) return null;
    final id = raw['quizId'];
    final starts = DateTime.tryParse('${raw['startsAt']}')?.toUtc();
    final ends = DateTime.tryParse('${raw['endsAt']}')?.toUtc();
    final serverNow = DateTime.tryParse('${raw['serverNow']}')?.toUtc();
    final qs = raw['questions'];
    if (id is! String || starts == null || ends == null || qs is! List) {
      return null;
    }
    final questions = [for (final q in qs) ?LiveQuizQuestion.tryParse(q)];
    if (questions.isEmpty) return null;
    final mine = <int, LiveQuizMyAnswer>{};
    if (raw['myAnswers'] case final List<Object?> list) {
      for (final a in list) {
        if (LiveQuizMyAnswer.tryParse(a) case final answer?) {
          mine[answer.questionIndex] = answer;
        }
      }
    }
    return LiveQuiz(
      quizId: id,
      source: (raw['source'] as String?) ?? 'lecture',
      startsAt: starts,
      endsAt: ends,
      stopped: raw['stopped'] == true,
      questions: questions,
      leaderboard: _leaders(raw['leaderboard']),
      answeredCounts: _counts(raw['answeredCounts']),
      myAnswers: mine,
      clockOffset: serverNow == null
          ? Duration.zero
          : serverNow.difference(receivedAt.toUtc()),
    );
  }

  LiveQuiz copyWith({
    DateTime? endsAt,
    bool? stopped,
    List<LiveQuizLeader>? leaderboard,
    List<int>? answeredCounts,
    Map<int, LiveQuizMyAnswer>? myAnswers,
  }) => LiveQuiz(
    quizId: quizId,
    source: source,
    startsAt: startsAt,
    endsAt: endsAt ?? this.endsAt,
    stopped: stopped ?? this.stopped,
    questions: questions,
    leaderboard: leaderboard ?? this.leaderboard,
    answeredCounts: answeredCounts ?? this.answeredCounts,
    myAnswers: myAnswers ?? this.myAnswers,
    clockOffset: clockOffset,
  );

  /// Pha ở giờ máy [localNow].
  LiveQuizPhase phaseAt(DateTime localNow) {
    final now = localNow.toUtc().add(clockOffset);
    if (!now.isBefore(endsAt)) {
      return const LiveQuizPhase(LiveQuizStage.finished, -1, Duration.zero);
    }
    if (now.isBefore(startsAt)) {
      return LiveQuizPhase(
        LiveQuizStage.countdown,
        -1,
        startsAt.difference(now),
      );
    }
    for (final q in questions) {
      if (now.isBefore(q.closesAt)) {
        return LiveQuizPhase(
          LiveQuizStage.question,
          q.index,
          q.closesAt.difference(now),
        );
      }
      final next = q.index + 1 < questions.length
          ? questions[q.index + 1].opensAt
          : endsAt;
      if (now.isBefore(next)) {
        return LiveQuizPhase(
          LiveQuizStage.reveal,
          q.index,
          next.difference(now),
        );
      }
    }
    return const LiveQuizPhase(LiveQuizStage.finished, -1, Duration.zero);
  }
}

enum LiveQuizStage { countdown, question, reveal, finished }

@immutable
class LiveQuizPhase {
  const new(this.stage, this.questionIndex, this.remaining);

  final LiveQuizStage stage;

  /// Câu đang mở/đang xem đáp án (-1 với đếm ngược và kết thúc).
  final int questionIndex;
  final Duration remaining;

  @override
  bool operator ==(Object other) =>
      other is LiveQuizPhase &&
      other.stage == stage &&
      other.questionIndex == questionIndex;

  @override
  int get hashCode => Object.hash(stage, questionIndex);
}

/// Kết nối tới server; app thật nối REST (bắt đầu) + hub phòng học.
abstract class LiveQuizPort {
  /// `POST .../live-quiz` (gia sư) — trả `LiveQuizDto` thô.
  Future<Object?> start();

  /// Hub `AnswerLiveQuiz` — trả `{correct, points, totalScore}`.
  Future<Object?> answer(String quizId, int questionIndex, int choice);

  /// Hub `GetLiveQuiz` — `LiveQuizDto` hoặc `null`.
  Future<Object?> fetch();

  /// Hub `StopLiveQuiz` (gia sư).
  Future<void> stop();
}

/// Lỗi tiếng Việt do UI dựng từ mã lỗi.
typedef LiveQuizErrorText = String Function(Object error);

/// Trạng thái kiểm tra nhanh của một phòng: nhận sự kiện hub, tự tick để đổi
/// câu, gọi `GetLiveQuiz` khi một câu đóng để lấy đáp án, rung khi đổi câu,
/// chọn đáp án, thắng.
class LiveQuizController extends ChangeNotifier {
  new({
    required this._port,
    required this.asTutor,
    required this.myId,
    DateTime Function()? now,
    Future<void> Function(LiveQuizHaptic kind)? haptic,
    Duration tick = const Duration(milliseconds: 250),
  }) : _now = now ?? DateTime.now,
       _haptic = haptic ?? _noHaptic,
       _tickEvery = tick;

  final LiveQuizPort _port;
  final bool asTutor;
  final String myId;
  final DateTime Function() _now;
  final Future<void> Function(LiveQuizHaptic kind) _haptic;
  final Duration _tickEvery;

  static Future<void> _noHaptic(LiveQuizHaptic _) async {}

  LiveQuiz? _quiz;
  bool _generating = false;
  bool _visible = false;
  bool _disposed = false;
  Object? _error;
  int? _pendingChoice;
  Timer? _ticker;
  LiveQuizPhase? _lastPhase;

  LiveQuiz? get quiz => _quiz;

  /// Gia sư đang chờ AI soạn câu hỏi.
  bool get generating => _generating;

  /// Lớp phủ đang hiện (ẩn được khi đã kết thúc).
  bool get visible =>
      _visible && (_quiz != null || _generating || _error != null);
  Object? get error => _error;

  /// Đáp án vừa bấm, đang chờ server.
  int? get pendingChoice => _pendingChoice;

  LiveQuizPhase get phase =>
      _quiz?.phaseAt(_now()) ??
      const LiveQuizPhase(LiveQuizStage.finished, -1, Duration.zero);

  bool get active => _quiz != null && phase.stage != LiveQuizStage.finished;

  /// Người đứng đầu khi đã kết thúc (điểm > 0); hoà thì người đầu danh sách.
  LiveQuizLeader? get winner {
    final q = _quiz;
    if (q == null || phase.stage != LiveQuizStage.finished) return null;
    final top = q.leaderboard.firstOrNull;
    return top != null && top.score > 0 && top.rank == 1 ? top : null;
  }

  bool get iWon => winner?.userId == myId;

  /// Đợt 16: mình nằm trong top 3 (điểm > 0) khi đã kết thúc ⇒ pháo giấy.
  bool get iAmTop3 {
    final q = _quiz;
    if (q == null || phase.stage != LiveQuizStage.finished) return false;
    return q.leaderboard.any(
      (l) => l.userId == myId && l.score > 0 && l.rank <= 3,
    );
  }

  LiveQuizMyAnswer? myAnswer(int questionIndex) =>
      _quiz?.myAnswers[questionIndex];

  void _notify() {
    if (!_disposed) notifyListeners();
  }

  /// Gia sư bấm "Kiểm tra nhanh".
  Future<bool> start() async {
    if (_generating || active) return false;
    _generating = true;
    _visible = true;
    _error = null;
    _notify();
    try {
      final raw = await _port.start();
      _generating = false;
      _applyQuiz(raw);
      return _quiz != null;
    } on Object catch (e) {
      _generating = false;
      _error = e;
      _notify();
      return false;
    }
  }

  /// Sự kiện `LiveQuizStarted`.
  void applyStarted(Object? raw) => _applyQuiz(raw);

  static int _revealed(LiveQuiz q) =>
      q.questions.where((x) => x.correctIndex != null).length;

  /// Gộp bản mới nhận: cùng lần kiểm tra thì giữ bản lộ nhiều đáp án hơn (sự
  /// kiện hub không kèm đáp án có thể tới trước phản hồi REST của gia sư);
  /// lần kiểm tra khác ⇒ thay hẳn và hiện lớp phủ.
  void _applyQuiz(Object? raw) {
    final parsed = LiveQuiz.tryParse(raw, receivedAt: _now());
    if (parsed == null) return;
    _merge(parsed);
    _error = null;
    _ensureTicker();
    _notify();
  }

  void _merge(LiveQuiz parsed) {
    final current = _quiz;
    if (current != null && current.quizId == parsed.quizId) {
      final merged = _revealed(parsed) >= _revealed(current)
          ? parsed
          : current.copyWith(
              endsAt: parsed.endsAt,
              stopped: parsed.stopped,
              leaderboard: parsed.leaderboard,
              answeredCounts: parsed.answeredCounts,
            );
      // Đợt 16: ảnh chụp lấy trước lúc dừng có thể về SAU sự kiện dừng ⇒ đã
      // dừng thì giữ dừng (và giữ giờ kết thúc sớm).
      _quiz = current.stopped && !merged.stopped
          ? merged.copyWith(
              stopped: true,
              endsAt: current.endsAt.isBefore(merged.endsAt)
                  ? current.endsAt
                  : merged.endsAt,
            )
          : merged;
      return;
    }
    _quiz = parsed;
    _visible = true;
    _lastPhase = null;
    _pendingChoice = null;
  }

  /// Sự kiện `LiveQuizScoresChanged`.
  void applyScores(Object? raw) {
    final q = _quiz;
    if (raw is! Map || q == null || raw['quizId'] != q.quizId) return;
    _quiz = q.copyWith(
      leaderboard: _leaders(raw['leaderboard']),
      answeredCounts: _counts(raw['answeredCounts']),
    );
    _notify();
  }

  /// Sự kiện `LiveQuizEnded` (gia sư dừng sớm).
  void applyEnded(Object? raw) {
    final q = _quiz;
    if (raw is! Map || q == null || raw['quizId'] != q.quizId) return;
    final ended = DateTime.tryParse('${raw['endedAt']}')?.toUtc();
    _quiz = q.copyWith(endsAt: ended ?? _now().toUtc(), stopped: true);
    unawaited(refresh());
    _notify();
  }

  /// Nạp lại từ server (vào muộn / nối lại / câu vừa đóng).
  Future<void> refresh() async {
    try {
      final raw = await _port.fetch();
      if (raw == null) return;
      final parsed = LiveQuiz.tryParse(raw, receivedAt: _now());
      if (parsed == null) return;
      // Vào lớp muộn: lần kiểm tra đã xong thì không bật lại lớp phủ.
      if (_quiz?.quizId != parsed.quizId &&
          parsed.phaseAt(_now()).stage == LiveQuizStage.finished) {
        return;
      }
      _merge(parsed);
      _ensureTicker();
      _notify();
    } on Object {
      // Không lấy được: giữ trạng thái cũ, lần đổi câu sau thử lại.
    }
  }

  /// Học viên chọn đáp án cho câu đang mở.
  Future<void> answer(int choice) async {
    final q = _quiz;
    final p = phase;
    if (asTutor ||
        q == null ||
        p.stage != LiveQuizStage.question ||
        q.myAnswers.containsKey(p.questionIndex) ||
        _pendingChoice != null) {
      return;
    }
    _pendingChoice = choice;
    _notify();
    unawaited(_haptic(LiveQuizHaptic.select));
    try {
      final raw = await _port.answer(q.quizId, p.questionIndex, choice);
      if (raw is Map) {
        final answer = LiveQuizMyAnswer(
          questionIndex: p.questionIndex,
          choice: choice,
          correct: raw['correct'] == true,
          points: (raw['points'] as num?)?.toInt() ?? 0,
        );
        final current = _quiz;
        if (current != null && current.quizId == q.quizId) {
          _quiz = current.copyWith(
            myAnswers: {...current.myAnswers, p.questionIndex: answer},
          );
        }
      }
    } on Object catch (e) {
      _error = e;
    } finally {
      _pendingChoice = null;
      _notify();
    }
  }

  Future<void> stop() async {
    try {
      await _port.stop();
    } on Object catch (e) {
      _error = e;
      _notify();
    }
  }

  /// Đóng lớp phủ (khi đã kết thúc, hoặc lỗi soạn câu hỏi).
  void dismiss() {
    _visible = false;
    _error = null;
    _notify();
  }

  void _ensureTicker() {
    if (_ticker != null || _quiz == null) return;
    _ticker = Timer.periodic(_tickEvery, (_) => _tick());
    _tick();
  }

  void _tick() {
    final p = phase;
    final last = _lastPhase;
    if (p != last) {
      _lastPhase = p;
      if (last != null) _onPhaseChanged(last, p);
    }
    if (p.stage == LiveQuizStage.finished) {
      _ticker?.cancel();
      _ticker = null;
    }
    _notify();
  }

  void _onPhaseChanged(LiveQuizPhase from, LiveQuizPhase to) {
    switch (to.stage) {
      case LiveQuizStage.question:
        unawaited(_haptic(LiveQuizHaptic.question));
      case LiveQuizStage.reveal:
        // Câu vừa đóng: lấy đáp án + giải thích.
        unawaited(refresh());
        final mine = myAnswer(to.questionIndex);
        if (mine != null) {
          unawaited(
            _haptic(
              mine.correct ? LiveQuizHaptic.correct : LiveQuizHaptic.wrong,
            ),
          );
        }
      case LiveQuizStage.finished:
        unawaited(
          refresh().then((_) {
            if (iWon) unawaited(_haptic(LiveQuizHaptic.win));
          }),
        );
      case LiveQuizStage.countdown:
        break;
    }
  }

  @override
  void dispose() {
    _disposed = true;
    _ticker?.cancel();
    super.dispose();
  }
}

enum LiveQuizHaptic { select, question, correct, wrong, win }
