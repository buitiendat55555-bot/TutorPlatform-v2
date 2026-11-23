// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'quiz_battle_dtos.freezed.dart';
part 'quiz_battle_dtos.g.dart';

/// `QuizBattleSubjectDto`: môn đủ câu hỏi để đấu.
@freezed
abstract class QuizBattleSubject with _$QuizBattleSubject {
  const factory QuizBattleSubject({
    required String key,
    required String name,
    required int questionCount,
  }) = _QuizBattleSubject;

  factory QuizBattleSubject.fromJson(Map<String, Object?> json) =>
      _$QuizBattleSubjectFromJson(json);
}

/// Đối thủ (không có email).
@freezed
abstract class BattleOpponent with _$BattleOpponent {
  const factory BattleOpponent({
    required String userId,
    required String displayName,
  }) = _BattleOpponent;

  factory BattleOpponent.fromJson(Map<String, Object?> json) =>
      _$BattleOpponentFromJson(json);
}

/// `MatchTicketDto`: vé vào phòng sau khi tạo/vào/ghép nhanh. [status] giữ
/// nguyên chuỗi của server ("Waiting", "InProgress", "Finished", "Abandoned").
@freezed
abstract class MatchTicket with _$MatchTicket {
  const factory MatchTicket({
    required String matchId,
    required String code,
    required int questionCount,
    required String status,
    required bool isHost,
    required DateTime createdAt,
    String? subjectKey,
    BattleOpponent? opponent,
  }) = _MatchTicket;

  factory MatchTicket.fromJson(Map<String, Object?> json) =>
      _$MatchTicketFromJson(json);
}

/// `MyMatchDto`: một dòng lịch sử trận. [outcome] là "Win" | "Loss" | "Draw"
/// hoặc null (chưa kết thúc / hết hạn / lỗi server).
@freezed
abstract class MyMatch with _$MyMatch {
  const factory MyMatch({
    required String matchId,
    required String code,
    required String status,
    required DateTime createdAt,
    required int myScore,
    String? subjectKey,
    String? endReason,
    DateTime? finishedAt,
    BattleOpponent? opponent,
    int? opponentScore,
    String? outcome,
  }) = _MyMatch;

  const MyMatch._();

  factory MyMatch.fromJson(Map<String, Object?> json) =>
      _$MyMatchFromJson(json);

  /// Còn chơi/vào lại được (chờ hoặc đang đấu).
  bool get isOpen => status == 'Waiting' || status == 'InProgress';
}

/// `LeaderboardEntryDto`.
@freezed
abstract class LeaderboardEntry with _$LeaderboardEntry {
  const factory LeaderboardEntry({
    required int rank,
    required String displayName,
    required int wins,
    required int matches,
    required int totalScore,
    @Default(false) bool isMe,
  }) = _LeaderboardEntry;

  factory LeaderboardEntry.fromJson(Map<String, Object?> json) =>
      _$LeaderboardEntryFromJson(json);
}
