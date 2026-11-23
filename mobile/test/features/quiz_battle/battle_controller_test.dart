import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/battle_controller.dart';

import '../../support/battle_harness.dart';
import '../../support/fixtures.dart';

class _Ctx {
  new(this.rig, this.container, this.sub);

  final BattleRig rig;
  final ProviderContainer container;
  final ProviderSubscription<BattleState> sub;

  BattleState get state => sub.read();
  BattleController get ctl =>
      container.read(battleProvider(battleMatchId).notifier);
}

DateTime _clock = battleNow;

Future<_Ctx> _open(BattleRig rig) async {
  _clock = battleNow;
  final c = ProviderContainer(
    overrides: [
      ...rig.backend.overrides,
      nowProvider.overrideWithValue(() => _clock),
    ],
  );
  addTearDown(c.dispose);
  c.read(authControllerProvider);
  for (var i = 0; i < 50; i++) {
    await Future<void>.delayed(Duration.zero);
    if (c.read(authControllerProvider) is AuthAuthenticated) break;
  }
  final sub = c.listen(battleProvider(battleMatchId), (_, _) {});
  addTearDown(sub.close);
  await pumpEventQueue();
  return _Ctx(rig, c, sub);
}

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  test('vào phòng chờ: JoinMatch, mã phòng và người chơi', () async {
    final rig = BattleRig();
    final ctx = await _open(rig);
    expect(rig.methods, ['JoinMatch']);
    expect(rig.hub!.invocations.first.args, [battleMatchId]);
    expect(ctx.state.phase, BattlePhase.waiting);
    expect(ctx.state.code, 'K7M2QX');
    expect(ctx.state.players, hasLength(2));
  });

  test(
    'trận đủ 2 câu: sẵn sàng, đếm ngược, trả lời, kết quả, tổng kết',
    () async {
      final rig = BattleRig()
        ..snapshot = snapshotJson(
          players: [playerJson(testUserId, 'Nguyễn Minh Anh')],
        );
      final ctx = await _open(rig);
      expect(ctx.state.opponentOf(testUserId), isNull);

      rig.emit('OpponentJoined', {
        'matchId': battleMatchId,
        'userId': battleOppId,
        'displayName': 'Lan',
      });
      expect(ctx.state.opponentOf(testUserId)?.displayName, 'Lan');

      await ctx.ctl.ready();
      expect(rig.methods, contains('Ready'));
      expect(ctx.state.player(testUserId)!.ready, isTrue);
      rig.emit('PlayerReady', {
        'matchId': battleMatchId,
        'userId': battleOppId,
      });
      expect(ctx.state.player(battleOppId)!.ready, isTrue);

      rig.emit('MatchStarted', {
        'matchId': battleMatchId,
        'startedAt': battleNow.toIso8601String(),
        'questionCount': 5,
        'firstQuestionAt': battleNow
            .add(const Duration(seconds: 3))
            .toIso8601String(),
      });
      expect(ctx.state.phase, BattlePhase.countdown);
      expect(
        ctx.state.startsIn(battleNow.add(const Duration(seconds: 1))),
        const Duration(seconds: 2),
      );

      rig.emit('QuestionStarted', questionJson());
      expect(ctx.state.phase, BattlePhase.question);
      expect(ctx.state.question!.options, hasLength(4));

      await ctx.ctl.submit(1);
      expect(ctx.state.answered, isTrue);
      expect(ctx.state.myChoice, 1);
      final submit = rig.hub!.invocations.firstWhere(
        (i) => i.method == 'SubmitAnswer',
      );
      expect(submit.args, [0, 1]);
      // Khoá: lần chọn thứ hai bị bỏ qua.
      await ctx.ctl.submit(2);
      expect(rig.methods.where((m) => m == 'SubmitAnswer'), hasLength(1));
      expect(ctx.state.myChoice, 1);

      // OpponentAnswered của chính mình bị bỏ qua; của đối thủ thì hiện.
      rig.emit('OpponentAnswered', {
        'matchId': battleMatchId,
        'questionIndex': 0,
        'userId': testUserId,
      });
      expect(ctx.state.opponentAnswered, isFalse);
      rig.emit('OpponentAnswered', {
        'matchId': battleMatchId,
        'questionIndex': 0,
        'userId': battleOppId,
      });
      expect(ctx.state.opponentAnswered, isTrue);

      rig.emit('QuestionResult', resultJson());
      expect(ctx.state.phase, BattlePhase.reveal);
      expect(ctx.state.outcome!.correctIndex, 1);
      expect(ctx.state.player(testUserId)!.score, 140);

      // Câu kế tiếp xoá lựa chọn cũ.
      rig.emit('QuestionStarted', questionJson(index: 1));
      expect(ctx.state.phase, BattlePhase.question);
      expect(ctx.state.answered, isFalse);
      expect(ctx.state.myChoice, isNull);
      expect(ctx.state.opponentAnswered, isFalse);
      expect(ctx.state.outcome, isNull);

      rig.emit('MatchFinished', finishedJson());
      expect(ctx.state.phase, BattlePhase.finished);
      expect(ctx.state.result!.winnerUserId, testUserId);
      expect(ctx.state.player(testUserId)!.score, 520);
    },
  );

  test('hoà: isDraw và không có người thắng', () async {
    final ctx = await _open(BattleRig());
    ctx.rig.emit(
      'MatchFinished',
      finishedJson(winner: null, draw: true, myScore: 300, oppScore: 300),
    );
    expect(ctx.state.phase, BattlePhase.finished);
    expect(ctx.state.result!.isDraw, isTrue);
    expect(ctx.state.result!.winnerUserId, isNull);
  });

  test('hết giờ: QuestionResult không có lựa chọn của tôi', () async {
    final ctx = await _open(BattleRig());
    ctx.rig
      ..emit('QuestionStarted', questionJson())
      ..emit(
        'QuestionResult',
        resultJson(myChoice: null, oppChoice: 1, myScore: 0, oppScore: 100),
      );
    expect(ctx.state.phase, BattlePhase.reveal);
    expect(ctx.state.outcome!.of(testUserId)!.choice, isNull);
    expect(ctx.state.outcome!.of(testUserId)!.points, 0);
    // Sau hết giờ không nộp được nữa.
    await ctx.ctl.submit(1);
    expect(ctx.rig.methods.where((m) => m == 'SubmitAnswer'), isEmpty);
  });

  test('không nộp được khi đồng hồ server đã quá hạn', () async {
    final ctx = await _open(BattleRig());
    ctx.rig.emit('QuestionStarted', questionJson());
    _clock = battleNow.add(const Duration(seconds: 21));
    expect(ctx.state.remaining(_clock), Duration.zero);
    await ctx.ctl.submit(0);
    expect(ctx.state.answered, isFalse);
    expect(ctx.rig.methods.where((m) => m == 'SubmitAnswer'), isEmpty);
  });

  test(
    'đếm ngược hiệu chỉnh theo thời điểm nhận sự kiện, không tin giờ máy',
    () async {
      final ctx = await _open(BattleRig());
      // Máy chạy nhanh hơn server 10 giây khi nhận câu hỏi.
      _clock = battleNow.add(const Duration(seconds: 10));
      ctx.rig.emit('QuestionStarted', questionJson());
      expect(ctx.state.clockOffset, const Duration(seconds: 10));
      // Ngay sau đó còn đủ 20 giây dù giờ máy lệch.
      expect(ctx.state.remaining(_clock), const Duration(seconds: 20));
      // 5 giây sau còn 15 giây.
      expect(
        ctx.state.remaining(_clock.add(const Duration(seconds: 5))),
        const Duration(seconds: 15),
      );
    },
  );

  test('đối thủ ngắt kết nối rồi bị xử thua: bạn thắng, trận bỏ dở', () async {
    final ctx = await _open(BattleRig());
    ctx.rig
      ..emit('QuestionStarted', questionJson())
      ..emit('PlayerPresenceChanged', {
        'matchId': battleMatchId,
        'userId': battleOppId,
        'connected': false,
      });
    expect(ctx.state.player(battleOppId)!.connected, isFalse);
    ctx.rig.emit('PlayerPresenceChanged', {
      'matchId': battleMatchId,
      'userId': battleOppId,
      'connected': true,
    });
    expect(ctx.state.player(battleOppId)!.connected, isTrue);
    ctx.rig.emit(
      'MatchFinished',
      finishedJson(status: 'Abandoned', reason: 'OpponentDisconnected'),
    );
    expect(ctx.state.phase, BattlePhase.finished);
    expect(ctx.state.result!.abandoned, isTrue);
    expect(ctx.state.result!.reason, 'OpponentDisconnected');
  });

  test(
    'rớt mạng rồi nối lại: JoinMatch lại và chơi tiếp câu đang mở',
    () async {
      final rig = BattleRig();
      final ctx = await _open(rig);
      rig.emit('QuestionStarted', questionJson());
      await ctx.ctl.submit(2);

      rig.hub!.dropToReconnecting();
      await pumpEventQueue();
      expect(ctx.state.hubStatus, HubStatus.reconnecting);

      _clock = battleNow.add(const Duration(seconds: 6));
      rig.snapshot = snapshotJson(
        status: 'InProgress',
        question: questionJson(),
        answered: true,
        serverTime: _clock,
      );
      rig.hub!.reconnectSucceeded();
      await pumpEventQueue();

      expect(rig.methods.where((m) => m == 'JoinMatch'), hasLength(2));
      expect(ctx.state.phase, BattlePhase.question);
      expect(ctx.state.answered, isTrue);
      expect(ctx.state.hubStatus, HubStatus.connected);
      // Còn 14 giây theo đồng hồ server tại lúc vào lại.
      expect(ctx.state.remaining(_clock), const Duration(seconds: 14));
    },
  );

  test('vào lại khi trận đã kết thúc: hiện kết quả đã lưu', () async {
    final rig = BattleRig()
      ..snapshot = snapshotJson(status: 'Finished', result: finishedJson());
    final ctx = await _open(rig);
    expect(ctx.state.phase, BattlePhase.finished);
    expect(ctx.state.result!.isDraw, isFalse);
  });

  test('vào lại giữa hai câu: chờ câu tiếp theo', () async {
    final rig = BattleRig()..snapshot = snapshotJson(status: 'InProgress');
    final ctx = await _open(rig);
    expect(ctx.state.phase, BattlePhase.countdown);
    expect(ctx.state.firstQuestionAt, isNull);
  });

  test('mã sai / phòng không tồn tại: unavailable', () async {
    final rig = BattleRig()
      ..joinError = Exception('HubException: quiz_battle.match_not_found');
    final ctx = await _open(rig);
    expect(ctx.state.phase, BattlePhase.unavailable);
    expect(ctx.state.error, isNotNull);
  });

  test('lỗi vào phòng tạm thời: giữ joining + thử lại được', () async {
    final rig = BattleRig()..joinError = Exception('boom');
    final ctx = await _open(rig);
    expect(ctx.state.phase, BattlePhase.joining);
    expect(ctx.state.error, isNotNull);

    rig.joinError = null;
    ctx.ctl.retry();
    await pumpEventQueue();
    expect(ctx.state.phase, BattlePhase.waiting);
    expect(ctx.state.error, isNull);
  });

  test(
    'nộp đáp án lỗi mạng: mở khoá + báo lỗi; hết giờ thì giữ khoá',
    () async {
      final rig = BattleRig();
      final ctx = await _open(rig);
      rig
        ..emit('QuestionStarted', questionJson())
        ..submitError = Exception('Connection closed');
      await ctx.ctl.submit(3);
      expect(ctx.state.answered, isFalse);
      expect(ctx.state.myChoice, isNull);
      expect(ctx.state.notice, isNotNull);

      rig.submitError = Exception('HubException: quiz_battle.question_closed');
      await ctx.ctl.submit(3);
      expect(ctx.state.answered, isTrue);
    },
  );

  test('sự kiện của trận khác bị bỏ qua', () async {
    final ctx = await _open(BattleRig());
    ctx.rig.hub!.emit('QuestionStarted', [
      {...questionJson(), 'matchId': 'other'},
    ]);
    expect(ctx.state.phase, BattlePhase.waiting);
  });

  test('sẵn sàng thất bại: hoàn tác và báo lỗi', () async {
    final rig = BattleRig();
    final ctx = await _open(rig);
    rig.hub!.onInvoke = (m, a) {
      if (m == 'Ready') {
        throw Exception('HubException: quiz_battle.rate_limited');
      }
      return null;
    };
    await ctx.ctl.ready();
    expect(ctx.state.player(testUserId)!.ready, isFalse);
    expect(ctx.state.notice!.message, contains('quá nhanh'));
  });

  test('rời trận gọi LeaveMatch; đóng provider nhả hub', () async {
    final rig = BattleRig();
    final ctx = await _open(rig);
    await ctx.ctl.leave();
    expect(rig.methods, contains('LeaveMatch'));
    ctx.sub.close();
    await Future<void>.delayed(const Duration(milliseconds: 1100));
    expect(rig.hub!.stopCount, greaterThan(0));
  });
}
