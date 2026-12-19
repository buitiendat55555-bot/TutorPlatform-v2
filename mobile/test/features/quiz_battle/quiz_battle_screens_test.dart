import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/format/pretty_math.dart';
import 'package:tutorplatform/features/gamification/presentation/widgets/recent_xp_list.dart';
import 'package:tutorplatform/l10n/l10n.dart';

import '../../support/battle_harness.dart';
import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';

final String _matchPath = AppRoutes.quizBattleMatch(battleMatchId);

final List<Override> _clock = [nowProvider.overrideWithValue(() => battleNow)];

Map<String, Object?> _subject(String key, String name) => {
  'key': key,
  'name': name,
  'questionCount': 12,
};

BattleRig _lobbyRig({String role = 'Student'}) {
  final rig = BattleRig(role: role);
  rig.backend
    ..on(
      'GET /api/quiz-battle/subjects',
      (_) => jsonBody([_subject('toan', 'Toán'), _subject('ly', 'Vật lý')]),
    )
    ..on('GET /api/quiz-battle/matches/mine', (_) => jsonBody(pageJson([])))
    ..on('GET /api/quiz-battle/leaderboard', (_) => jsonBody(pageJson([])));
  return rig;
}

Future<void> _openMatch(
  WidgetTester tester,
  BattleRig rig, {
  Brightness brightness = Brightness.light,
}) async {
  await pumpApp(
    tester,
    backend: rig.backend,
    location: _matchPath,
    extra: _clock,
    settle: false,
    brightness: brightness,
  );
  await pumpFrames(tester);
}

Future<void> _pumpAfter(WidgetTester tester) => pumpFrames(tester, 3);

void main() {
  setUpAll(TestWidgetsFlutterBinding.ensureInitialized);

  group('sảnh', () {
    testApp('hiện môn, ghép nhanh/tạo phòng/vào bằng mã', (tester) async {
      final rig = _lobbyRig();
      await pumpApp(
        tester,
        backend: rig.backend,
        location: AppRoutes.quizBattle,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      expect(find.text('Đấu trí'), findsOneWidget);
      expect(find.text('Toán'), findsOneWidget);
      expect(find.text('Vật lý'), findsOneWidget);
      expect(find.text('Mọi môn'), findsOneWidget);
      expect(find.text('Ghép nhanh'), findsOneWidget);
      expect(find.text('Tạo phòng riêng'), findsOneWidget);
      expect(find.text('Vào phòng'), findsOneWidget);
    });

    testApp('tạo phòng theo môn đã chọn rồi vào màn trận', (tester) async {
      final rig = _lobbyRig();
      Object? body;
      rig.backend.on('POST /api/quiz-battle/matches', (o) {
        body = o.data;
        return jsonBody(ticketJson());
      });
      rig.snapshot = snapshotJson(
        players: [playerJson(testUserId, 'Nguyễn Minh Anh')],
      );
      await pumpApp(
        tester,
        backend: rig.backend,
        location: AppRoutes.quizBattle,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.tap(find.text('Toán'));
      await tester.pump();
      await tester.tap(find.text('Tạo phòng riêng'));
      await pumpFrames(tester, 10);

      expect((body! as Map)['subjectKey'], 'toan');
      expect(find.text('K7M2QX'), findsOneWidget);
      expect(find.text('Đang chờ đối thủ vào phòng…'), findsWidgets);
    });

    testApp('mã sai: báo lỗi, không rời sảnh', (tester) async {
      final rig = _lobbyRig();
      rig.backend.on(
        'POST /api/quiz-battle/matches/join',
        (_) => problemBody(404, code: 'quiz_battle.match_not_found'),
      );
      final c = await pumpApp(
        tester,
        backend: rig.backend,
        location: AppRoutes.quizBattle,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);

      // Mã ngắn: kiểm tra phía client, không gọi API.
      await tester.enterText(find.byType(TextField), 'ab2');
      await tester.tap(find.text('Vào phòng'));
      await tester.pump();
      expect(find.text('Mã phòng gồm 6 ký tự.'), findsOneWidget);

      await tester.enterText(find.byType(TextField), 'zzzzzz');
      await tester.tap(find.text('Vào phòng'));
      await pumpFrames(tester);
      expect(find.text('Không tìm thấy phòng với mã này.'), findsOneWidget);
      expect(currentLocation(c), AppRoutes.quizBattle);
    });

    testApp('mã nhập được chuẩn hoá chữ hoa, bỏ ký tự dễ nhầm', (tester) async {
      final rig = _lobbyRig();
      Object? body;
      rig.backend.on('POST /api/quiz-battle/matches/join', (o) {
        body = o.data;
        return problemBody(404, code: 'quiz_battle.match_not_found');
      });
      await pumpApp(
        tester,
        backend: rig.backend,
        location: AppRoutes.quizBattle,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.enterText(find.byType(TextField), 'k7m0q1');
      await tester.pump();
      final field = tester.widget<TextField>(find.byType(TextField));
      expect(field.controller!.text, 'K7MQ');
      await tester.enterText(find.byType(TextField), 'k7m2qx');
      await tester.tap(find.text('Vào phòng'));
      await pumpFrames(tester);
      expect((body! as Map)['code'], 'K7M2QX');
    });

    testApp('429 too_many_open_matches hiện câu tiếng Việt', (tester) async {
      final rig = _lobbyRig();
      rig.backend.on(
        'POST /api/quiz-battle/matches/quick',
        (_) => problemBody(429, code: 'quiz_battle.too_many_open_matches'),
      );
      await pumpApp(
        tester,
        backend: rig.backend,
        location: AppRoutes.quizBattle,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.tap(find.text('Ghép nhanh'));
      await pumpFrames(tester);
      expect(find.textContaining('quá nhiều phòng mở'), findsOneWidget);
    });

    testApp('lịch sử: trận thắng/thua/đang mở; bấm trận mở để vào lại', (
      tester,
    ) async {
      final rig = _lobbyRig();
      rig.backend.on(
        'GET /api/quiz-battle/matches/mine',
        (_) => jsonBody(
          pageJson([
            {
              'matchId': battleMatchId,
              'code': 'K7M2QX',
              'subjectKey': 'toan',
              'status': 'Waiting',
              'endReason': null,
              'createdAt': battleNow.toIso8601String(),
              'finishedAt': null,
              'opponent': null,
              'myScore': 0,
              'opponentScore': null,
              'outcome': null,
            },
            {
              'matchId': 'm-2',
              'code': 'AAAAAA',
              'subjectKey': 'ly',
              'status': 'Finished',
              'endReason': 'Completed',
              'createdAt': battleNow.toIso8601String(),
              'finishedAt': battleNow.toIso8601String(),
              'opponent': {'userId': battleOppId, 'displayName': 'Lan'},
              'myScore': 520,
              'opponentScore': 310,
              'outcome': 'Win',
            },
            {
              'matchId': 'm-3',
              'code': 'BBBBBB',
              'subjectKey': null,
              'status': 'Finished',
              'endReason': 'Completed',
              'createdAt': battleNow.toIso8601String(),
              'finishedAt': battleNow.toIso8601String(),
              'opponent': {'userId': battleOppId, 'displayName': 'Hùng'},
              'myScore': 200,
              'opponentScore': 400,
              'outcome': 'Loss',
            },
            {
              'matchId': 'm-4',
              'code': 'CCCCCC',
              'subjectKey': 'toan',
              'status': 'Abandoned',
              'endReason': 'Expired',
              'createdAt': battleNow.toIso8601String(),
              'finishedAt': null,
              'opponent': null,
              'myScore': 0,
              'opponentScore': null,
              'outcome': null,
            },
          ]),
        ),
      );
      await pumpApp(
        tester,
        backend: rig.backend,
        location: AppRoutes.quizBattle,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.tap(find.text('Lịch sử'));
      await pumpFrames(tester, 10);

      expect(find.text('Đang chờ đối thủ'), findsOneWidget);
      expect(find.text('Thắng'), findsOneWidget);
      expect(find.text('Thua'), findsOneWidget);
      expect(find.text('Hết hạn'), findsOneWidget);
      expect(find.text('Gặp Lan'), findsOneWidget);
      expect(find.text('520 – 310'), findsOneWidget);

      rig.snapshot = snapshotJson(
        players: [playerJson(testUserId, 'Nguyễn Minh Anh')],
      );
      await tester.tap(find.text('Vào lại'));
      await pumpFrames(tester, 10);
      expect(find.text('K7M2QX'), findsOneWidget);
    });

    testApp('lịch sử rỗng và lỗi', (tester) async {
      final rig = _lobbyRig();
      await pumpApp(
        tester,
        backend: rig.backend,
        location: AppRoutes.quizBattle,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.tap(find.text('Lịch sử'));
      await pumpFrames(tester, 10);
      expect(find.text('Chưa có trận nào'), findsOneWidget);
    });

    testApp('lịch sử lỗi có nút thử lại', (tester) async {
      final rig = _lobbyRig();
      rig.backend.on(
        'GET /api/quiz-battle/matches/mine',
        (_) => problemBody(500),
      );
      await pumpApp(
        tester,
        backend: rig.backend,
        location: AppRoutes.quizBattle,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.tap(find.text('Lịch sử'));
      await pumpFrames(tester, 10);
      expect(find.text('Thử lại'), findsOneWidget);
    });

    testApp('xếp hạng: tuần/tất cả, hàng của tôi nổi bật', (tester) async {
      final rig = _lobbyRig();
      final periods = <String>[];
      rig.backend.on('GET /api/quiz-battle/leaderboard', (o) {
        periods.add('${o.queryParameters['period']}');
        return jsonBody(
          pageJson([
            {
              'rank': 1,
              'displayName': 'Lan',
              'wins': 9,
              'matches': 10,
              'totalScore': 4200,
              'isMe': false,
            },
            {
              'rank': 4,
              'displayName': 'Nguyễn Minh Anh',
              'wins': 3,
              'matches': 8,
              'totalScore': 1500,
              'isMe': true,
            },
          ]),
        );
      });
      await pumpApp(
        tester,
        backend: rig.backend,
        location: AppRoutes.quizBattle,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.tap(find.text('Xếp hạng'));
      await pumpFrames(tester, 10);
      expect(periods, ['week']);
      expect(find.text('Nguyễn Minh Anh (Bạn)'), findsOneWidget);
      expect(find.text('4200 điểm'), findsOneWidget);
      expect(find.text('3/8 trận thắng'), findsOneWidget);
      expect(
        find.bySemanticsLabel(RegExp('Hạng 4, Nguyễn Minh Anh .Bạn.')),
        findsOneWidget,
      );

      await tester.tap(find.text('Tất cả'));
      await pumpFrames(tester, 10);
      expect(periods, contains('all'));
    });

    testApp('xếp hạng rỗng', (tester) async {
      final rig = _lobbyRig();
      await pumpApp(
        tester,
        backend: rig.backend,
        location: AppRoutes.quizBattle,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.tap(find.text('Xếp hạng'));
      await pumpFrames(tester, 10);
      expect(find.text('Chưa có ai trên bảng'), findsOneWidget);
    });
  });

  group('quyền theo vai trò', () {
    testApp('gia sư vào /dau-tri bị chuyển sang trang không có quyền', (
      tester,
    ) async {
      final rig = _lobbyRig(role: 'Tutor');
      final c = await pumpApp(
        tester,
        backend: rig.backend,
        location: AppRoutes.quizBattle,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      expect(currentLocation(c), AppRoutes.forbidden);
      expect(find.text('Ghép nhanh'), findsNothing);
    });

    testApp('gia sư vào thẳng phòng cũng bị chặn', (tester) async {
      final rig = _lobbyRig(role: 'Tutor');
      final c = await pumpApp(
        tester,
        backend: rig.backend,
        location: _matchPath,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      expect(currentLocation(c), AppRoutes.forbidden);
      expect(rig.hub, isNull);
    });

    testApp('học viên thấy nút Đấu trí ở Khám phá, gia sư thì không', (
      tester,
    ) async {
      final student = _lobbyRig();
      await pumpApp(
        tester,
        backend: student.backend,
        location: '/',
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      expect(find.byTooltip('Đấu trí 1–1'), findsOneWidget);
    });

    testApp('gia sư ở Khám phá không có nút Đấu trí', (tester) async {
      final tutor = _lobbyRig(role: 'Tutor');
      await pumpApp(
        tester,
        backend: tutor.backend,
        location: '/',
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      expect(find.byTooltip('Đấu trí 1–1'), findsNothing);
    });
  });

  group('màn trận', () {
    testApp('phòng chờ: mã, sao chép, sẵn sàng khi đủ người', (tester) async {
      final copied = <String>[];
      tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(
        SystemChannels.platform,
        (call) async {
          if (call.method == 'Clipboard.setData') {
            copied.add((call.arguments as Map)['text'] as String);
          }
          return null;
        },
      );
      addTearDown(
        () => tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(
          SystemChannels.platform,
          null,
        ),
      );
      final rig = BattleRig()
        ..snapshot = snapshotJson(
          players: [playerJson(testUserId, 'Nguyễn Minh Anh')],
        );
      await _openMatch(tester, rig);
      expect(find.text('K7M2QX'), findsOneWidget);
      expect(
        tester
            .widget<FilledButton>(find.widgetWithText(FilledButton, 'Sẵn sàng'))
            .onPressed,
        isNull,
      );

      await tester.tap(find.text('Sao chép mã'));
      await _pumpAfter(tester);
      expect(copied, ['K7M2QX']);
      expect(find.text('Đã sao chép mã K7M2QX'), findsOneWidget);

      rig.emit('OpponentJoined', {
        'matchId': battleMatchId,
        'userId': battleOppId,
        'displayName': 'Lan',
      });
      await _pumpAfter(tester);
      expect(find.text('Lan'), findsOneWidget);
      await tester.tap(find.widgetWithText(FilledButton, 'Sẵn sàng'));
      await _pumpAfter(tester);
      expect(rig.methods, contains('Ready'));
      expect(find.text('Đã sẵn sàng'), findsWidgets);
    });

    testApp('câu hỏi: ô đáp án lớn, khoá sau khi chọn, đối thủ đã trả lời', (
      tester,
    ) async {
      final rig = BattleRig();
      await _openMatch(tester, rig);
      rig.emit('QuestionStarted', questionJson());
      await _pumpAfter(tester);

      expect(find.text(prettyMath('2 + 3 bằng bao nhiêu?')), findsOneWidget);
      expect(find.text('Câu 1/5'), findsOneWidget);
      for (final label in ['4', '5', '6', '7']) {
        expect(
          tester.getSize(find.widgetWithText(InkWell, label).first).height,
          greaterThanOrEqualTo(56),
        );
      }
      await tester.tap(find.text('5'));
      await _pumpAfter(tester);
      expect(rig.methods, contains('SubmitAnswer'));
      expect(find.textContaining('Bạn đã chọn, chờ kết quả.'), findsOneWidget);

      // Đã khoá: bấm ô khác không nộp thêm.
      await tester.tap(find.text('6'));
      await _pumpAfter(tester);
      expect(rig.methods.where((m) => m == 'SubmitAnswer'), hasLength(1));

      rig.emit('OpponentAnswered', {
        'matchId': battleMatchId,
        'questionIndex': 0,
        'userId': battleOppId,
      });
      await _pumpAfter(tester);
      expect(find.textContaining('Lan đã trả lời.'), findsWidgets);
    });

    testApp('kết quả câu: đáp án đúng + giải thích + điểm', (tester) async {
      final rig = BattleRig();
      await _openMatch(tester, rig);
      rig
        ..emit('QuestionStarted', questionJson())
        ..emit('QuestionResult', resultJson());
      await _pumpAfter(tester);
      expect(find.text('Chính xác!'), findsOneWidget);
      expect(find.text('+140 điểm'), findsOneWidget);
      expect(find.text('2 + 3 = 5.'), findsOneWidget);
      expect(find.byIcon(Icons.check), findsNothing);
    });

    testApp('hết giờ và trả lời sai', (tester) async {
      final rig = BattleRig();
      await _openMatch(tester, rig);
      rig
        ..emit('QuestionStarted', questionJson())
        ..emit('QuestionResult', resultJson(myChoice: null, myScore: 0));
      await _pumpAfter(tester);
      expect(find.text('Hết giờ'), findsOneWidget);
      rig.emit('QuestionStarted', questionJson(index: 1));
      await _pumpAfter(tester);
      rig.emit('QuestionResult', resultJson(index: 1, myChoice: 0));
      await _pumpAfter(tester);
      expect(find.text('Chưa đúng'), findsOneWidget);
    });

    testApp('tổng kết thắng / thua / hoà', (tester) async {
      final rig = BattleRig();
      await _openMatch(tester, rig);
      rig.emit('MatchFinished', finishedJson());
      await _pumpAfter(tester);
      expect(find.text('Bạn thắng!'), findsOneWidget);
      expect(find.text('520 điểm'), findsOneWidget);
      expect(find.text('4/5 câu đúng'), findsOneWidget);
      expect(find.text('Đấu lại'), findsOneWidget);
    });

    testApp('tổng kết thua', (tester) async {
      final rig = BattleRig();
      await _openMatch(tester, rig);
      rig.emit(
        'MatchFinished',
        finishedJson(winner: battleOppId, myScore: 200, oppScore: 400),
      );
      await _pumpAfter(tester);
      expect(find.text('Bạn thua rồi'), findsOneWidget);
    });

    testApp('tổng kết hoà', (tester) async {
      final rig = BattleRig();
      await _openMatch(tester, rig);
      rig.emit('MatchFinished', finishedJson(winner: null, draw: true));
      await _pumpAfter(tester);
      expect(find.text('Hoà nhau'), findsOneWidget);
    });

    testApp('đối thủ ngắt kết nối: dải cảnh báo, rồi bạn thắng', (
      tester,
    ) async {
      final rig = BattleRig();
      await _openMatch(tester, rig);
      rig
        ..emit('QuestionStarted', questionJson())
        ..emit('PlayerPresenceChanged', {
          'matchId': battleMatchId,
          'userId': battleOppId,
          'connected': false,
        });
      await _pumpAfter(tester);
      expect(find.textContaining('Lan mất kết nối'), findsOneWidget);

      rig.emit(
        'MatchFinished',
        finishedJson(status: 'Abandoned', reason: 'OpponentDisconnected'),
      );
      await _pumpAfter(tester);
      expect(find.text('Bạn thắng!'), findsOneWidget);
      expect(find.text('Đối thủ rời trận nên bạn thắng.'), findsOneWidget);
    });

    testApp('rớt mạng: dải kết nối lại, nối lại thì JoinMatch lại', (
      tester,
    ) async {
      final rig = BattleRig();
      await _openMatch(tester, rig);
      rig.emit('QuestionStarted', questionJson());
      await _pumpAfter(tester);

      rig.hub!.dropToReconnecting();
      await _pumpAfter(tester);
      expect(find.textContaining('Đang kết nối lại'), findsOneWidget);

      rig.snapshot = snapshotJson(
        status: 'InProgress',
        question: questionJson(),
        answered: true,
      );
      rig.hub!.reconnectSucceeded();
      await _pumpAfter(tester);
      expect(find.textContaining('Đang kết nối lại'), findsNothing);
      expect(rig.methods.where((m) => m == 'JoinMatch'), hasLength(2));
    });

    testApp('phòng không tồn tại: màn không vào được', (tester) async {
      final rig = BattleRig()
        ..joinError = Exception('HubException: quiz_battle.match_not_found');
      await _openMatch(tester, rig);
      expect(find.text('Không vào được phòng'), findsOneWidget);
      expect(find.text('Về sảnh'), findsOneWidget);
    });

    testApp('nút đóng giữa trận hỏi xác nhận; ở lại thì không rời', (
      tester,
    ) async {
      final rig = BattleRig();
      final c = await pumpApp(
        tester,
        backend: rig.backend,
        location: _matchPath,
        extra: _clock,
        settle: false,
      );
      await pumpFrames(tester);
      rig.emit('QuestionStarted', questionJson());
      await _pumpAfter(tester);

      await tester.tap(find.byTooltip('Rời trận?'));
      await _pumpAfter(tester);
      expect(find.text('Rời trận?'), findsWidgets);
      await tester.tap(find.text('Ở lại'));
      await _pumpAfter(tester);
      expect(rig.methods, isNot(contains('LeaveMatch')));
      expect(currentLocation(c), _matchPath);

      await tester.tap(find.byTooltip('Rời trận?'));
      await _pumpAfter(tester);
      await tester.tap(find.widgetWithText(TextButton, 'Rời trận'));
      await _pumpAfter(tester);
      expect(rig.methods, contains('LeaveMatch'));
      expect(currentLocation(c), AppRoutes.quizBattle);
    });

    testApp('nút quay lại hệ thống giữa trận cũng hỏi xác nhận', (
      tester,
    ) async {
      final rig = BattleRig();
      await _openMatch(tester, rig);
      rig.emit('QuestionStarted', questionJson());
      await _pumpAfter(tester);
      await tester.binding.handlePopRoute();
      await _pumpAfter(tester);
      expect(find.text('Ở lại'), findsOneWidget);
    });

    testApp('chữ 1.3x: câu hỏi và kết quả không tràn', (tester) async {
      tester.platformDispatcher.textScaleFactorTestValue = 1.3;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      final rig = BattleRig();
      await _openMatch(tester, rig);
      rig
        ..emit(
          'QuestionStarted',
          questionJson(
            text:
                'Một vật chuyển động thẳng đều với vận tốc 36 km/h trong '
                '20 giây. Quãng đường vật đi được là bao nhiêu mét?',
          ),
        )
        ..emit('QuestionResult', resultJson());
      await _pumpAfter(tester);
      expect(tester.takeException(), isNull);
      rig.emit('MatchFinished', finishedJson());
      await _pumpAfter(tester);
      expect(tester.takeException(), isNull);
    });

    testApp('chế độ tối dựng được các giai đoạn', (tester) async {
      final rig = BattleRig();
      await _openMatch(tester, rig, brightness: Brightness.dark);
      rig.emit('QuestionStarted', questionJson());
      await _pumpAfter(tester);
      expect(tester.takeException(), isNull);
      expect(find.text(prettyMath('2 + 3 bằng bao nhiêu?')), findsOneWidget);
    });
  });

  test('nhãn XP: Quiz Battle và loại lạ không làm hỏng', () {
    // Dùng chuỗi vi trực tiếp qua AppStrings.
    final l10n = lookupAppStrings(const Locale('vi'));
    expect(xpKindLabel(l10n, 'QuizBattlePlayed'), 'Chơi một trận đấu trí');
    expect(xpKindLabel(l10n, 'QuizBattleWon'), 'Thắng một trận đấu trí');
    expect(xpKindLabel(l10n, 'SomethingNew'), l10n.gamificationKindFallback);
  });
}
