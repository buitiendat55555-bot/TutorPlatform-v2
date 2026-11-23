import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';

import 'fake_http.dart';
import 'fake_hub.dart';
import 'fixtures.dart';
import 'test_backend.dart';

const String battleMatchId = '0194aaaa-0000-0000-0000-000000000001';
const String battleOppId = '22222222-2222-2222-2222-222222222222';

/// Mốc "giờ server" cố định của các test (máy test dùng cùng giờ).
final DateTime battleNow = DateTime.utc(2030, 1, 7, 12);

Map<String, Object?> playerJson(
  String id,
  String name, {
  bool connected = true,
  bool ready = false,
  int score = 0,
}) => {
  'userId': id,
  'displayName': name,
  'connected': connected,
  'ready': ready,
  'score': score,
};

Map<String, Object?> questionJson({
  int index = 0,
  int total = 5,
  DateTime? startedAt,
  int seconds = 20,
  String text = '2 + 3 bằng bao nhiêu?',
}) {
  final start = startedAt ?? battleNow;
  return {
    'matchId': battleMatchId,
    'index': index,
    'total': total,
    'text': text,
    'options': ['4', '5', '6', '7'],
    'startedAt': start.toIso8601String(),
    'deadline': start.add(Duration(seconds: seconds)).toIso8601String(),
    'durationSeconds': seconds,
  };
}

Map<String, Object?> resultJson({
  int index = 0,
  int correctIndex = 1,
  int? myChoice = 1,
  int? oppChoice = 2,
  int myPoints = 140,
  int myScore = 140,
  int oppScore = 0,
}) => {
  'matchId': battleMatchId,
  'index': index,
  'correctIndex': correctIndex,
  'explanation': '2 + 3 = 5.',
  'players': [
    {
      'userId': testUserId,
      'choice': myChoice,
      'correct': myChoice == correctIndex,
      'points': myChoice == correctIndex ? myPoints : 0,
      'score': myScore,
    },
    {
      'userId': battleOppId,
      'choice': oppChoice,
      'correct': oppChoice == correctIndex,
      'points': oppChoice == correctIndex ? 100 : 0,
      'score': oppScore,
    },
  ],
};

Map<String, Object?> finishedJson({
  String status = 'Finished',
  String reason = 'Completed',
  String? winner = testUserId,
  bool draw = false,
  int myScore = 520,
  int oppScore = 310,
}) => {
  'matchId': battleMatchId,
  'status': status,
  'reason': reason,
  'winnerUserId': winner,
  'isDraw': draw,
  'players': [
    {
      'userId': testUserId,
      'displayName': 'Nguyễn Minh Anh',
      'score': myScore,
      'correctCount': 4,
      'rank': draw ? 1 : (winner == testUserId ? 1 : 2),
      'isWinner': winner == testUserId,
    },
    {
      'userId': battleOppId,
      'displayName': 'Lan',
      'score': oppScore,
      'correctCount': 3,
      'rank': draw ? 1 : (winner == battleOppId ? 1 : 2),
      'isWinner': winner == battleOppId,
    },
  ],
};

Map<String, Object?> snapshotJson({
  String status = 'Waiting',
  List<Map<String, Object?>>? players,
  Map<String, Object?>? question,
  bool answered = false,
  Map<String, Object?>? result,
  DateTime? serverTime,
}) => {
  'matchId': battleMatchId,
  'code': 'K7M2QX',
  'subjectKey': 'toan',
  'questionCount': 5,
  'status': status,
  'players':
      players ??
      [
        playerJson(testUserId, 'Nguyễn Minh Anh'),
        playerJson(battleOppId, 'Lan'),
      ],
  'currentQuestion': question,
  'hasAnsweredCurrent': answered,
  'serverTime': (serverTime ?? battleNow).toIso8601String(),
  'result': result,
};

Map<String, Object?> ticketJson({
  String status = 'Waiting',
  bool isHost = true,
  bool withOpponent = false,
}) => {
  'matchId': battleMatchId,
  'code': 'K7M2QX',
  'subjectKey': 'toan',
  'questionCount': 5,
  'status': status,
  'isHost': isHost,
  'opponent': withOpponent
      ? {'userId': battleOppId, 'displayName': 'Lan'}
      : null,
  'createdAt': battleNow.toIso8601String(),
};

Map<String, Object?> pageJson(List<Map<String, Object?>> items) => {
  'items': items,
  'page': 1,
  'pageSize': 20,
  'totalCount': items.length,
  'totalPages': 1,
};

/// Backend + hub giả cho Quiz Battle: `JoinMatch` trả [snapshot] (có thể đổi
/// giữa test), mọi lời gọi hub được ghi lại ở `hub.invocations`.
class BattleRig {
  new({String role = 'Student'})
    : backend = TestBackend(refreshToken: 'rt', role: role) {
    backend
      ..refreshHandler = ((o) => jsonBody(authJson(roles: [role])))
      ..hubs.onCreate = (hub) {
        if (hub.name != HubName.quizBattle) return;
        this.hub = hub;
        hub.onInvoke = (method, args) {
          if (method == 'JoinMatch') {
            // Test chủ động ném đối tượng bất kỳ.
            // ignore: only_throw_errors
            if (joinError != null) throw joinError!;
            return snapshot;
          }
          if (method == 'SubmitAnswer') {
            // Như trên: test ném đối tượng bất kỳ.
            // ignore: only_throw_errors
            if (submitError != null) throw submitError!;
            return {
              'questionIndex': args.first,
              'receivedAt': battleNow.toIso8601String(),
            };
          }
          return null;
        };
      };
  }

  final TestBackend backend;
  FakeHub? hub;
  Map<String, Object?> snapshot = snapshotJson();
  Object? joinError;
  Object? submitError;

  List<String> get methods => [for (final i in hub!.invocations) i.method];

  /// Server đẩy sự kiện.
  void emit(String event, Map<String, Object?> payload) =>
      hub!.emit(event, [payload]);
}
