import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import 'classroom_harness.dart';
import 'pump_app.dart';

// Fixture kiểm tra nhanh (Đợt 4) dùng chung cho test widget và ảnh chụp.

/// Giờ "hiện tại" cố định của harness.
final DateTime liveQuizNow = classroomStart.subtract(
  const Duration(minutes: 5),
);

/// `LiveQuizDto` với lịch tương đối [liveQuizNow]: bắt đầu sau [startIn]
/// (âm = đã bắt đầu).
Map<String, Object?> liveQuizJson({
  Duration startIn = const Duration(seconds: 5),
  bool answers = false,
  int revealed = 0,
  List<Map<String, Object?>> leaderboard = const [],
  List<Map<String, Object?>> myAnswers = const [],
  List<int> answeredCounts = const [0, 0, 0],
  String source = 'lecture',
}) {
  final starts = liveQuizNow.add(startIn);
  const questions = [
    (
      r'Phương trình $x^2 - 5x + 6 = 0$ có hai nghiệm là gì?',
      [
        r'$x = 1$ và $x = 6$',
        r'$x = 2$ và $x = 3$',
        r'$x = -2$ và $x = -3$',
        'Vô nghiệm',
      ],
      r'Tổng hai nghiệm bằng $5$, tích bằng $6$ nên hai nghiệm là $2$ và $3$.',
    ),
    (
      r'Biệt thức $\Delta$ của $ax^2 + bx + c = 0$ là gì?',
      [r'$b^2 - 4ac$', r'$b^2 + 4ac$', r'$4ac - b^2$', r'$b - 4ac$'],
      r'$\Delta = b^2 - 4ac$.',
    ),
    (
      r'Khi $\Delta < 0$ phương trình có mấy nghiệm thực?',
      ['Hai nghiệm phân biệt', 'Nghiệm kép', 'Vô nghiệm', 'Vô số nghiệm'],
      'Không có nghiệm thực vì căn của số âm không xác định.',
    ),
  ];
  const correct = [1, 0, 2];
  return {
    'quizId': 'quiz-1',
    'sessionId': 's-1',
    'source': source,
    'startsAt': starts.toIso8601String(),
    'endsAt': starts.add(const Duration(seconds: 78)).toIso8601String(),
    'serverNow': liveQuizNow.toIso8601String(),
    'stopped': false,
    'questions': [
      for (var i = 0; i < 3; i++)
        {
          'index': i,
          'question': questions[i].$1,
          'options': questions[i].$2,
          'opensAt': starts.add(Duration(seconds: 26 * i)).toIso8601String(),
          'closesAt': starts
              .add(Duration(seconds: 26 * i + 20))
              .toIso8601String(),
          'correctIndex': answers || i < revealed ? correct[i] : null,
          'explanation': answers || i < revealed ? questions[i].$3 : null,
        },
    ],
    'leaderboard': leaderboard,
    'answeredCounts': answeredCounts,
    'myAnswers': myAnswers,
  };
}

Map<String, Object?> leader(
  String id,
  String name,
  int score,
  int correct,
  int rank,
) => {
  'userId': id,
  'name': name,
  'score': score,
  'correctCount': correct,
  'rank': rank,
};

Future<ClassroomHarness> enterRoom(
  WidgetTester tester, {
  String role = 'Student',
  bool group = false,
  Brightness brightness = Brightness.light,
  Widget Function(BuildContext, Object?, {bool mirror})? video,
}) async {
  final h = ClassroomHarness(role: role, group: group);
  await pumpApp(
    tester,
    backend: h.backend,
    location: '/phong-hoc/s-1',
    extra: h.overrides,
    brightness: brightness,
    settle: false,
  );
  await pumpFrames(tester);
  await tester.tap(find.text('Vào lớp'));
  await pumpFrames(tester, 10);
  return h;
}
