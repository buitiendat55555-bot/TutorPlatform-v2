import 'package:flutter/foundation.dart';

/// Mô hình payload hub `/hubs/quiz-battle` (xem `docs/realtime-contract.md`
/// mục 4). Mọi `tryParse` trả `null` khi sai định dạng (không ném).

String? _str(Object? v) => v is String ? v : null;
int? _int(Object? v) => v is num ? v.toInt() : null;
bool _bool(Object? v) => v is bool && v;
DateTime? _time(Object? v) => v is String ? DateTime.tryParse(v) : null;

Map<String, Object?>? _asMap(Object? v) =>
    v is Map ? v.cast<String, Object?>() : null;

/// Người chơi trong phòng.
@immutable
class BattlePlayer {
  const new({
    required this.userId,
    required this.displayName,
    this.connected = true,
    this.ready = false,
    this.score = 0,
  });

  static BattlePlayer? tryParse(Object? json) {
    final m = _asMap(json);
    final id = _str(m?['userId']);
    if (m == null || id == null) return null;
    return BattlePlayer(
      userId: id,
      displayName: _str(m['displayName']) ?? '',
      connected: m['connected'] != false,
      ready: _bool(m['ready']),
      score: _int(m['score']) ?? 0,
    );
  }

  final String userId;
  final String displayName;
  final bool connected;
  final bool ready;
  final int score;

  BattlePlayer copyWith({
    String? displayName,
    bool? connected,
    bool? ready,
    int? score,
  }) => BattlePlayer(
    userId: userId,
    displayName: displayName ?? this.displayName,
    connected: connected ?? this.connected,
    ready: ready ?? this.ready,
    score: score ?? this.score,
  );
}

/// `QuestionStartedDto` (không có đáp án đúng).
@immutable
class BattleQuestion {
  const new({
    required this.index,
    required this.total,
    required this.text,
    required this.options,
    required this.startedAt,
    required this.deadline,
    required this.durationSeconds,
  });

  static BattleQuestion? tryParse(Object? json) {
    final m = _asMap(json);
    if (m == null) return null;
    final index = _int(m['index']);
    final total = _int(m['total']);
    final text = _str(m['text']);
    final opts = m['options'];
    final startedAt = _time(m['startedAt']);
    final deadline = _time(m['deadline']);
    if (index == null ||
        total == null ||
        text == null ||
        opts is! List ||
        opts.length < 2 ||
        startedAt == null ||
        deadline == null) {
      return null;
    }
    return BattleQuestion(
      index: index,
      total: total,
      text: text,
      options: [for (final o in opts) '$o'],
      startedAt: startedAt.toUtc(),
      deadline: deadline.toUtc(),
      durationSeconds: _int(m['durationSeconds']) ?? 20,
    );
  }

  final int index;
  final int total;
  final String text;
  final List<String> options;
  final DateTime startedAt;
  final DateTime deadline;
  final int durationSeconds;
}

/// Kết quả một người ở một câu.
@immutable
class PlayerQuestionResult {
  const new({
    required this.userId,
    required this.choice,
    required this.correct,
    required this.points,
    required this.score,
  });

  static PlayerQuestionResult? tryParse(Object? json) {
    final m = _asMap(json);
    final id = _str(m?['userId']);
    if (m == null || id == null) return null;
    return PlayerQuestionResult(
      userId: id,
      choice: _int(m['choice']),
      correct: _bool(m['correct']),
      points: _int(m['points']) ?? 0,
      score: _int(m['score']) ?? 0,
    );
  }

  final String userId;

  /// `null` = bỏ trống/hết giờ.
  final int? choice;
  final bool correct;
  final int points;
  final int score;
}

/// `QuestionResultDto`.
@immutable
class QuestionOutcome {
  const new({
    required this.index,
    required this.correctIndex,
    required this.explanation,
    required this.players,
  });

  static QuestionOutcome? tryParse(Object? json) {
    final m = _asMap(json);
    final index = _int(m?['index']);
    final correct = _int(m?['correctIndex']);
    final players = m?['players'];
    if (m == null || index == null || correct == null || players is! List) {
      return null;
    }
    return QuestionOutcome(
      index: index,
      correctIndex: correct,
      explanation: _str(m['explanation']) ?? '',
      players: [for (final p in players) ?PlayerQuestionResult.tryParse(p)],
    );
  }

  final int index;
  final int correctIndex;
  final String explanation;
  final List<PlayerQuestionResult> players;

  PlayerQuestionResult? of(String userId) =>
      players.where((p) => p.userId == userId).firstOrNull;
}

/// `PlayerFinalDto`.
@immutable
class PlayerFinal {
  const new({
    required this.userId,
    required this.displayName,
    required this.score,
    required this.correctCount,
    required this.rank,
    required this.isWinner,
  });

  static PlayerFinal? tryParse(Object? json) {
    final m = _asMap(json);
    final id = _str(m?['userId']);
    if (m == null || id == null) return null;
    return PlayerFinal(
      userId: id,
      displayName: _str(m['displayName']) ?? '',
      score: _int(m['score']) ?? 0,
      correctCount: _int(m['correctCount']) ?? 0,
      rank: _int(m['rank']) ?? 0,
      isWinner: _bool(m['isWinner']),
    );
  }

  final String userId;
  final String displayName;
  final int score;
  final int correctCount;
  final int rank;
  final bool isWinner;
}

/// `MatchFinishedDto`. [reason]: "Completed" | "OpponentDisconnected" |
/// "Expired" | "ServerError" (chuỗi lạ vẫn giữ nguyên).
@immutable
class MatchOutcome {
  const new({
    required this.status,
    required this.reason,
    required this.winnerUserId,
    required this.isDraw,
    required this.players,
  });

  static MatchOutcome? tryParse(Object? json) {
    final m = _asMap(json);
    if (m == null) return null;
    final players = m['players'];
    return MatchOutcome(
      status: _str(m['status']) ?? 'Finished',
      reason: _str(m['reason']) ?? 'Completed',
      winnerUserId: _str(m['winnerUserId']),
      isDraw: _bool(m['isDraw']),
      players: players is List
          ? [for (final p in players) ?PlayerFinal.tryParse(p)]
          : const [],
    );
  }

  final String status;
  final String reason;
  final String? winnerUserId;
  final bool isDraw;
  final List<PlayerFinal> players;

  bool get abandoned => status == 'Abandoned';

  PlayerFinal? of(String userId) =>
      players.where((p) => p.userId == userId).firstOrNull;
}

/// `MatchStateDto` (kết quả `JoinMatch`).
@immutable
class MatchSnapshot {
  const new({
    required this.matchId,
    required this.code,
    required this.subjectKey,
    required this.questionCount,
    required this.status,
    required this.players,
    required this.currentQuestion,
    required this.hasAnsweredCurrent,
    required this.serverTime,
    required this.result,
  });

  static MatchSnapshot? tryParse(Object? json) {
    final m = _asMap(json);
    final id = _str(m?['matchId']);
    if (m == null || id == null) return null;
    final players = m['players'];
    return MatchSnapshot(
      matchId: id,
      code: _str(m['code']) ?? '',
      subjectKey: _str(m['subjectKey']),
      questionCount: _int(m['questionCount']) ?? 5,
      status: _str(m['status']) ?? 'Waiting',
      players: players is List
          ? [for (final p in players) ?BattlePlayer.tryParse(p)]
          : const [],
      currentQuestion: BattleQuestion.tryParse(m['currentQuestion']),
      hasAnsweredCurrent: _bool(m['hasAnsweredCurrent']),
      serverTime: _time(m['serverTime'])?.toUtc(),
      result: MatchOutcome.tryParse(m['result']),
    );
  }

  final String matchId;
  final String code;
  final String? subjectKey;
  final int questionCount;
  final String status;
  final List<BattlePlayer> players;
  final BattleQuestion? currentQuestion;
  final bool hasAnsweredCurrent;
  final DateTime? serverTime;
  final MatchOutcome? result;
}

/// Mã lỗi hub nghĩa là phòng không còn vào được ⇒ màn "Không vào được phòng".
const Set<String> battleUnavailableCodes = {
  'quiz_battle.match_not_found',
  'quiz_battle.match_unavailable',
  'quiz_battle.not_joined',
};
