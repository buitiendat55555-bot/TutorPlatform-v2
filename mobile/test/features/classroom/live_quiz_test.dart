import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/live_quiz.dart';

final _t0 = DateTime.utc(2030, 1, 7, 12);

/// `LiveQuizDto` giả: đếm ngược 5 s từ `_t0`, câu 20 s + 6 s đáp án.
Map<String, Object?> quizJson({
  String id = 'q-1',
  DateTime? serverNow,
  bool answers = false,
  int revealed = 0,
  List<Map<String, Object?>> leaderboard = const [],
  List<Map<String, Object?>> myAnswers = const [],
  DateTime? endsAt,
  bool stopped = false,
}) {
  final starts = _t0.add(const Duration(seconds: 5));
  return {
    'quizId': id,
    'sessionId': 's-1',
    'source': 'lecture',
    'startsAt': starts.toIso8601String(),
    'endsAt': (endsAt ?? starts.add(const Duration(seconds: 78)))
        .toIso8601String(),
    'serverNow': (serverNow ?? _t0).toIso8601String(),
    'stopped': stopped,
    'questions': [
      for (var i = 0; i < 3; i++)
        {
          'index': i,
          'question': 'Câu $i?',
          'options': ['A', 'B', 'C', 'D'],
          'opensAt': starts.add(Duration(seconds: 26 * i)).toIso8601String(),
          'closesAt': starts
              .add(Duration(seconds: 26 * i + 20))
              .toIso8601String(),
          'correctIndex': answers || i < revealed ? 1 : null,
          'explanation': answers || i < revealed ? 'Vì thế.' : null,
        },
    ],
    'leaderboard': leaderboard,
    'answeredCounts': [0, 0, 0],
    'myAnswers': myAnswers,
  };
}

class _Port implements LiveQuizPort {
  Object? startResult;
  Object? fetchResult;
  Object? answerResult = {'correct': true, 'points': 140, 'totalScore': 140};
  Exception? answerError;
  final answers = <(String, int, int)>[];
  int stops = 0;
  int fetches = 0;

  @override
  Future<Object?> start() async => startResult;

  @override
  Future<Object?> answer(String quizId, int questionIndex, int choice) async {
    answers.add((quizId, questionIndex, choice));
    if (answerError case final e?) throw e;
    return answerResult;
  }

  @override
  Future<Object?> fetch() async {
    fetches++;
    return fetchResult;
  }

  @override
  Future<void> stop() async => stops++;
}

void main() {
  late DateTime now;
  late _Port port;
  late List<LiveQuizHaptic> haptics;

  LiveQuizController make({bool tutor = false}) => LiveQuizController(
    port: port,
    asTutor: tutor,
    myId: 'me',
    now: () => now,
    haptic: (k) async => haptics.add(k),
    tick: const Duration(hours: 1),
  );

  setUp(() {
    now = _t0;
    port = _Port();
    haptics = [];
  });

  test('phaseAt: đếm ngược → câu → đáp án → kết thúc, bù lệch đồng hồ', () {
    // Máy chậm hơn server 3 giây.
    final quiz = LiveQuiz.tryParse(
      quizJson(),
      receivedAt: _t0.subtract(const Duration(seconds: 3)),
    )!;
    LiveQuizPhase at(int s) => quiz.phaseAt(_t0.add(Duration(seconds: s - 3)));
    expect(at(1).stage, LiveQuizStage.countdown);
    expect(at(1).remaining, const Duration(seconds: 4));
    expect(at(6).stage, LiveQuizStage.question);
    expect(at(6).questionIndex, 0);
    expect(at(26).stage, LiveQuizStage.reveal);
    expect(at(31).questionIndex, 1);
    expect(at(31).stage, LiveQuizStage.question);
    expect(at(80).stage, LiveQuizStage.reveal);
    expect(at(80).questionIndex, 2);
    expect(at(83).stage, LiveQuizStage.finished);
  });

  test('học viên: nhận sự kiện, trả lời một lần, rung, ghi điểm', () async {
    final c = make()..applyStarted(quizJson());
    expect(c.visible, isTrue);
    expect(c.phase.stage, LiveQuizStage.countdown);
    await c.answer(0); // chưa mở
    expect(port.answers, isEmpty);

    now = _t0.add(const Duration(seconds: 7));
    await c.answer(1);
    await c.answer(2); // đã trả lời ⇒ bỏ qua
    expect(port.answers, [('q-1', 0, 1)]);
    expect(c.myAnswer(0)!.points, 140);
    expect(haptics, contains(LiveQuizHaptic.select));
    c.dispose();
  });

  test('lỗi trả lời (hết giờ) được giữ để UI báo, không ghi đáp án', () async {
    port.answerError = Exception('classroom.live_quiz_not_open');
    final c = make()..applyStarted(quizJson());
    now = _t0.add(const Duration(seconds: 7));
    await c.answer(3);
    expect(c.myAnswer(0), isNull);
    expect(c.error, isNotNull);
    expect(c.pendingChoice, isNull);
    c.dispose();
  });

  test('gia sư: bản REST kèm đáp án không bị sự kiện (không đáp án) đè, '
      'dù sự kiện tới trước hay sau', () async {
    port.startResult = quizJson(answers: true);
    // Sự kiện hub tới trong lúc chờ REST.
    final c = make(tutor: true);
    final pending = c.start();
    c.applyStarted(quizJson());
    expect(c.quiz!.questions.first.correctIndex, isNull);
    expect(await pending, isTrue);
    expect(c.quiz!.questions.first.correctIndex, 1);
    expect(await c.start(), isFalse); // đang chạy ⇒ không gửi lại
    c.dispose();

    final d = make(tutor: true);
    final started = d.start();
    expect(d.generating, isTrue);
    expect(d.visible, isTrue);
    await started;
    d.applyStarted(quizJson());
    expect(d.quiz!.questions.first.correctIndex, 1);
    d.dispose();
  });

  test('gia sư: lỗi soạn câu ⇒ giữ lỗi, đóng được', () async {
    final c = LiveQuizController(
      port: _ThrowingPort(),
      asTutor: true,
      myId: 't',
      now: () => now,
    );
    expect(await c.start(), isFalse);
    expect(c.error, isNotNull);
    expect(c.visible, isTrue); // lớp phủ ở lại để gia sư đọc lỗi
    c.dismiss();
    expect(c.error, isNull);
    expect(c.visible, isFalse);
    c.dispose();
  });

  test('đổi sang pha đáp án ⇒ lấy đáp án từ server, rung đúng/sai', () async {
    port.fetchResult = quizJson(
      revealed: 1,
      serverNow: _t0.add(const Duration(seconds: 26)),
      myAnswers: [
        {'questionIndex': 0, 'choice': 1, 'correct': true, 'points': 140},
      ],
      leaderboard: [
        {
          'userId': 'me',
          'name': 'An',
          'score': 140,
          'correctCount': 1,
          'rank': 1,
        },
      ],
    );
    final d = LiveQuizController(
      port: port,
      asTutor: false,
      myId: 'me',
      now: () => now,
      haptic: (k) async => haptics.add(k),
      tick: const Duration(milliseconds: 10),
    )..applyStarted(quizJson());
    now = _t0.add(const Duration(seconds: 7));
    await d.answer(1);
    await Future<void>.delayed(const Duration(milliseconds: 30));
    now = _t0.add(const Duration(seconds: 26));
    await Future<void>.delayed(const Duration(milliseconds: 50));
    expect(port.fetches, greaterThan(0));
    expect(d.quiz!.questions.first.correctIndex, 1);
    expect(haptics, contains(LiveQuizHaptic.correct));
    expect(d.quiz!.leaderboard.single.score, 140);
    d.dispose();
  });

  test('bảng điểm + kết thúc sớm + người thắng', () {
    final c = make()
      ..applyStarted(quizJson())
      ..applyScores({
        'quizId': 'q-1',
        'leaderboard': [
          {
            'userId': 'me',
            'name': 'An',
            'score': 150,
            'correctCount': 1,
            'rank': 1,
          },
          {
            'userId': 'x',
            'name': 'Bình',
            'score': 0,
            'correctCount': 0,
            'rank': 2,
          },
        ],
        'answeredCounts': [2, 0, 0],
      })
      ..applyScores({'quizId': 'khac', 'leaderboard': <Object?>[]});
    expect(c.quiz!.answeredCounts, [2, 0, 0]);
    expect(c.winner, isNull); // chưa kết thúc

    c.applyEnded({
      'quizId': 'q-1',
      'endedAt': _t0.add(const Duration(seconds: 1)).toIso8601String(),
    });
    now = _t0.add(const Duration(seconds: 2));
    expect(c.phase.stage, LiveQuizStage.finished);
    expect(c.quiz!.stopped, isTrue);
    expect(c.winner!.name, 'An');
    expect(c.iWon, isTrue);
    c.dismiss();
    expect(c.visible, isFalse);
    c.dispose();
  });

  // Đợt 16: ảnh chụp lấy TRƯỚC lúc dừng về SAU sự kiện dừng ⇒ vẫn dừng.
  test(
    'ảnh chụp cũ về sau LiveQuizEnded không làm kiểm tra chạy lại',
    () async {
      final c = make()..applyStarted(quizJson());
      port.fetchResult = quizJson(); // server chụp lúc chưa dừng
      c.applyEnded({
        'quizId': 'q-1',
        'endedAt': _t0.add(const Duration(seconds: 1)).toIso8601String(),
      });
      await Future<void>.delayed(Duration.zero);
      expect(port.fetches, greaterThan(0));
      now = _t0.add(const Duration(seconds: 2));
      expect(c.quiz!.stopped, isTrue);
      expect(c.phase.stage, LiveQuizStage.finished);
      c.dispose();
    },
  );

  // Đợt 16: hạng 2–3 (điểm > 0) cũng được pháo giấy;
  // 0 điểm hay hạng 4 thì không.
  for (final (rank, score, top3) in [
    (2, 120, true),
    (3, 60, true),
    (4, 40, false),
    (2, 0, false),
  ]) {
    test('top 3: hạng $rank, $score điểm ⇒ $top3', () {
      final c = make()
        ..applyStarted(quizJson())
        ..applyScores({
          'quizId': 'q-1',
          'leaderboard': [
            {
              'userId': 'a',
              'name': 'An',
              'score': 200,
              'correctCount': 2,
              'rank': 1,
            },
            {
              'userId': 'me',
              'name': 'Tôi',
              'score': score,
              'correctCount': 1,
              'rank': rank,
            },
          ],
          'answeredCounts': [2, 0, 0],
        });
      expect(c.iAmTop3, isFalse, reason: 'chưa kết thúc');
      c.applyEnded({
        'quizId': 'q-1',
        'endedAt': _t0.add(const Duration(seconds: 1)).toIso8601String(),
      });
      now = _t0.add(const Duration(seconds: 2));
      expect(c.iAmTop3, top3);
      expect(c.iWon, isFalse);
      c.dispose();
    });
  }

  test('vào muộn: refresh chỉ bật lớp phủ khi bài còn chạy', () async {
    final c = make();
    port.fetchResult = quizJson(serverNow: _t0.add(const Duration(minutes: 5)));
    await c.refresh();
    expect(c.quiz, isNull);
    port.fetchResult = quizJson();
    await c.refresh();
    expect(c.visible, isTrue);
    c.dispose();
  });

  test('dữ liệu hỏng bị bỏ qua', () {
    final c = make()
      ..applyStarted({'quizId': 1})
      ..applyStarted('x');
    expect(c.quiz, isNull);
    expect(
      LiveQuiz.tryParse({
        ...quizJson(),
        'questions': <Object?>[],
      }, receivedAt: _t0),
      isNull,
    );
    c.dispose();
  });
}

class _ThrowingPort extends _Port {
  @override
  Future<Object?> start() => Future.error(StateError('ai.unavailable'));
}
