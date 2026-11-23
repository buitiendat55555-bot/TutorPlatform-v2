@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/clock/now.dart';

import '../support/battle_harness.dart';
import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';

/// Ảnh Quiz Battle (390x844, sáng + tối).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots
const _out = '../../../docs/screenshots/quiz-battle';

BattleRig _rig() {
  final rig = BattleRig();
  rig.backend
    ..on(
      'GET /api/quiz-battle/subjects',
      (_) => jsonBody([
        {'key': 'toan', 'name': 'Toán', 'questionCount': 30},
        {'key': 'ly', 'name': 'Vật lý', 'questionCount': 24},
        {'key': 'anh', 'name': 'Tiếng Anh', 'questionCount': 40},
      ]),
    )
    ..on('GET /api/quiz-battle/matches/mine', (_) => jsonBody(pageJson([])))
    ..on('GET /api/quiz-battle/leaderboard', (_) => jsonBody(pageJson([])));
  return rig;
}

Future<void> _open(
  WidgetTester tester,
  BattleRig rig,
  String location,
  Brightness brightness,
) async {
  await pumpApp(
    tester,
    backend: rig.backend,
    location: location,
    brightness: brightness,
    settle: false,
    extra: [nowProvider.overrideWithValue(() => battleNow)],
  );
  await pumpFrames(tester, 8);
}

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final mode = dark ? Brightness.dark : Brightness.light;

    testApp('sảnh $suffix', (tester) async {
      await _open(tester, _rig(), AppRoutes.quizBattle, mode);
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-sanh-$suffix.png'),
      );
    });

    testApp('xếp hạng $suffix', (tester) async {
      final rig = _rig();
      rig.backend.on(
        'GET /api/quiz-battle/leaderboard',
        (_) => jsonBody(
          pageJson([
            for (final (i, n) in ['Lan', 'Hùng', 'Mai'].indexed)
              {
                'rank': i + 1,
                'displayName': n,
                'wins': 9 - i,
                'matches': 12,
                'totalScore': 4200 - i * 600,
                'isMe': false,
              },
            {
              'rank': 4,
              'displayName': 'Nguyễn Minh Anh',
              'wins': 5,
              'matches': 11,
              'totalScore': 2100,
              'isMe': true,
            },
          ]),
        ),
      );
      await _open(tester, rig, AppRoutes.quizBattle, mode);
      await tester.tap(find.text('Xếp hạng'));
      await pumpFrames(tester, 10);
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-xep-hang-$suffix.png'),
      );
    });

    testApp('phòng chờ $suffix', (tester) async {
      final rig = _rig()
        ..snapshot = snapshotJson(
          players: [playerJson(testUserId, 'Nguyễn Minh Anh')],
        );
      await _open(tester, rig, AppRoutes.quizBattleMatch(battleMatchId), mode);
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-phong-cho-$suffix.png'),
      );
    });

    testApp('câu hỏi $suffix', (tester) async {
      final rig = _rig();
      await _open(tester, rig, AppRoutes.quizBattleMatch(battleMatchId), mode);
      rig
        ..emit('QuestionStarted', questionJson(index: 1))
        ..emit('OpponentAnswered', {
          'matchId': battleMatchId,
          'questionIndex': 1,
          'userId': battleOppId,
        });
      await pumpFrames(tester, 3);
      await tester.tap(find.text('5'));
      await pumpFrames(tester, 3);
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-cau-hoi-$suffix.png'),
      );
    });

    testApp('kết quả câu $suffix', (tester) async {
      final rig = _rig();
      await _open(tester, rig, AppRoutes.quizBattleMatch(battleMatchId), mode);
      rig
        ..emit('QuestionStarted', questionJson(index: 1))
        ..emit('QuestionResult', resultJson(index: 1, oppScore: 100));
      await pumpFrames(tester, 3);
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-ket-qua-cau-$suffix.png'),
      );
    });

    testApp('tổng kết $suffix', (tester) async {
      final rig = _rig();
      await _open(tester, rig, AppRoutes.quizBattleMatch(battleMatchId), mode);
      rig.emit('MatchFinished', finishedJson());
      await pumpFrames(tester, 3);
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-tong-ket-$suffix.png'),
      );
    });
  }
}
