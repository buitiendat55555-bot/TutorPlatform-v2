import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/quiz_battle/data/dto/quiz_battle_dtos.dart';
import 'package:tutorplatform/features/quiz_battle/domain/battle_models.dart';

import '../../support/battle_harness.dart';

void main() {
  group('DTO REST', () {
    test('MatchTicket có/không đối thủ', () {
      final host = MatchTicket.fromJson(ticketJson());
      expect(host.code, 'K7M2QX');
      expect(host.isHost, isTrue);
      expect(host.opponent, isNull);
      final guest = MatchTicket.fromJson(
        ticketJson(isHost: false, withOpponent: true),
      );
      expect(guest.opponent!.displayName, 'Lan');
    });

    test('MyMatch: trận mở và trận đã kết thúc', () {
      final open = MyMatch.fromJson({
        'matchId': 'm',
        'code': 'AAAAAA',
        'status': 'Waiting',
        'createdAt': '2030-01-07T12:00:00Z',
        'myScore': 0,
      });
      expect(open.isOpen, isTrue);
      expect(open.outcome, isNull);
      final done = MyMatch.fromJson({
        'matchId': 'm',
        'code': 'AAAAAA',
        'status': 'Finished',
        'createdAt': '2030-01-07T12:00:00Z',
        'myScore': 500,
        'opponentScore': 300,
        'outcome': 'Win',
      });
      expect(done.isOpen, isFalse);
      expect(done.outcome, 'Win');
    });

    test('LeaderboardEntry và môn', () {
      final e = LeaderboardEntry.fromJson({
        'rank': 2,
        'displayName': 'Lan',
        'wins': 3,
        'matches': 5,
        'totalScore': 900,
      });
      expect(e.isMe, isFalse);
      final s = QuizBattleSubject.fromJson({
        'key': 'toan',
        'name': 'Toán',
        'questionCount': 30,
      });
      expect(s.name, 'Toán');
    });
  });

  group('payload hub', () {
    test('QuestionStarted không có đáp án đúng, thiếu trường ⇒ null', () {
      final q = BattleQuestion.tryParse(questionJson())!;
      expect(q.options, ['4', '5', '6', '7']);
      expect(q.deadline.difference(q.startedAt), const Duration(seconds: 20));
      expect(BattleQuestion.tryParse({'index': 0}), isNull);
      expect(BattleQuestion.tryParse('x'), isNull);
    });

    test('QuestionResult: lựa chọn rỗng = hết giờ', () {
      final r = QuestionOutcome.tryParse(resultJson(myChoice: null))!;
      expect(r.correctIndex, 1);
      expect(r.players.firstWhere((p) => p.choice == null).points, 0);
      expect(QuestionOutcome.tryParse({'index': 1}), isNull);
    });

    test('MatchFinished và MatchState', () {
      final f = MatchOutcome.tryParse(finishedJson(winner: null, draw: true))!;
      expect(f.isDraw, isTrue);
      expect(f.players, hasLength(2));
      final snap = MatchSnapshot.tryParse(
        snapshotJson(
          status: 'InProgress',
          question: questionJson(),
          answered: true,
        ),
      )!;
      expect(snap.hasAnsweredCurrent, isTrue);
      expect(snap.currentQuestion!.index, 0);
      expect(snap.serverTime, battleNow);
      expect(MatchSnapshot.tryParse(<String, Object?>{}), isNull);
    });
  });
}
