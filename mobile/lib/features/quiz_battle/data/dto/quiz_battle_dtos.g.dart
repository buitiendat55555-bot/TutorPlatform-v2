// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'quiz_battle_dtos.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_QuizBattleSubject _$QuizBattleSubjectFromJson(Map<String, dynamic> json) =>
    _QuizBattleSubject(
      key: json['key'] as String,
      name: json['name'] as String,
      questionCount: (json['questionCount'] as num).toInt(),
    );

Map<String, dynamic> _$QuizBattleSubjectToJson(_QuizBattleSubject instance) =>
    <String, dynamic>{
      'key': instance.key,
      'name': instance.name,
      'questionCount': instance.questionCount,
    };

_BattleOpponent _$BattleOpponentFromJson(Map<String, dynamic> json) =>
    _BattleOpponent(
      userId: json['userId'] as String,
      displayName: json['displayName'] as String,
    );

Map<String, dynamic> _$BattleOpponentToJson(_BattleOpponent instance) =>
    <String, dynamic>{
      'userId': instance.userId,
      'displayName': instance.displayName,
    };

_MatchTicket _$MatchTicketFromJson(Map<String, dynamic> json) => _MatchTicket(
  matchId: json['matchId'] as String,
  code: json['code'] as String,
  questionCount: (json['questionCount'] as num).toInt(),
  status: json['status'] as String,
  isHost: json['isHost'] as bool,
  createdAt: DateTime.parse(json['createdAt'] as String),
  subjectKey: json['subjectKey'] as String?,
  opponent: json['opponent'] == null
      ? null
      : BattleOpponent.fromJson(json['opponent'] as Map<String, dynamic>),
);

Map<String, dynamic> _$MatchTicketToJson(_MatchTicket instance) =>
    <String, dynamic>{
      'matchId': instance.matchId,
      'code': instance.code,
      'questionCount': instance.questionCount,
      'status': instance.status,
      'isHost': instance.isHost,
      'createdAt': instance.createdAt.toIso8601String(),
      'subjectKey': instance.subjectKey,
      'opponent': instance.opponent,
    };

_MyMatch _$MyMatchFromJson(Map<String, dynamic> json) => _MyMatch(
  matchId: json['matchId'] as String,
  code: json['code'] as String,
  status: json['status'] as String,
  createdAt: DateTime.parse(json['createdAt'] as String),
  myScore: (json['myScore'] as num).toInt(),
  subjectKey: json['subjectKey'] as String?,
  endReason: json['endReason'] as String?,
  finishedAt: json['finishedAt'] == null
      ? null
      : DateTime.parse(json['finishedAt'] as String),
  opponent: json['opponent'] == null
      ? null
      : BattleOpponent.fromJson(json['opponent'] as Map<String, dynamic>),
  opponentScore: (json['opponentScore'] as num?)?.toInt(),
  outcome: json['outcome'] as String?,
);

Map<String, dynamic> _$MyMatchToJson(_MyMatch instance) => <String, dynamic>{
  'matchId': instance.matchId,
  'code': instance.code,
  'status': instance.status,
  'createdAt': instance.createdAt.toIso8601String(),
  'myScore': instance.myScore,
  'subjectKey': instance.subjectKey,
  'endReason': instance.endReason,
  'finishedAt': instance.finishedAt?.toIso8601String(),
  'opponent': instance.opponent,
  'opponentScore': instance.opponentScore,
  'outcome': instance.outcome,
};

_LeaderboardEntry _$LeaderboardEntryFromJson(Map<String, dynamic> json) =>
    _LeaderboardEntry(
      rank: (json['rank'] as num).toInt(),
      displayName: json['displayName'] as String,
      wins: (json['wins'] as num).toInt(),
      matches: (json['matches'] as num).toInt(),
      totalScore: (json['totalScore'] as num).toInt(),
      isMe: json['isMe'] as bool? ?? false,
    );

Map<String, dynamic> _$LeaderboardEntryToJson(_LeaderboardEntry instance) =>
    <String, dynamic>{
      'rank': instance.rank,
      'displayName': instance.displayName,
      'wins': instance.wins,
      'matches': instance.matches,
      'totalScore': instance.totalScore,
      'isMe': instance.isMe,
    };
