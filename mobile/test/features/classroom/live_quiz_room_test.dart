import 'dart:async';

import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/live_quiz_widgets.dart';

import '../../support/classroom_harness.dart';
import '../../support/fake_http.dart';
import '../../support/live_quiz_fixtures.dart';
import '../../support/pump_app.dart';

void main() {
  testApp('gia sư bấm Kiểm tra nhanh ⇒ đang soạn ⇒ thấy câu hỏi kèm đáp án', (
    tester,
  ) async {
    final h = await enterRoom(tester, role: 'Tutor');
    final reply = Completer<void>();
    h.backend.on('POST /api/classroom/sessions/s-1/live-quiz', (_) async {
      await reply.future;
      return jsonBody(
        liveQuizJson(startIn: const Duration(seconds: -2), answers: true),
      );
    });
    await openClassTool(tester, 'Kiểm tra nhanh');
    expect(find.text('Trợ giảng đang soạn 3 câu hỏi…'), findsOneWidget);

    reply.complete();
    await pumpFrames(tester);
    expect(find.text('Câu 1/3'), findsOneWidget);
    expect(find.text('0/1 bạn đã trả lời'), findsOneWidget);
    expect(find.byIcon(AppIcons.checkCircle), findsOneWidget);

    h.hub.emit('LiveQuizScoresChanged', [
      {
        'sessionId': 's-1',
        'quizId': 'quiz-1',
        'leaderboard': [leader('peer-1', 'Nguyễn Thị Hoa', 140, 1, 1)],
        'answeredCounts': [1, 0, 0],
      },
    ]);
    await pumpFrames(tester, 2);
    expect(find.text('1/1 bạn đã trả lời'), findsOneWidget);

    h.hub.onInvoke = (method, args) => null;
    await tester.tap(find.text('Dừng'));
    await pumpFrames(tester, 2);
    expect(h.hub.invocations.map((i) => i.method), contains('StopLiveQuiz'));
  });

  testApp('lỗi soạn câu (chưa có nguồn) ⇒ báo lỗi tiếng Việt, đóng được', (
    tester,
  ) async {
    final h = await enterRoom(tester, role: 'Tutor');
    h.backend.on(
      'POST /api/classroom/sessions/s-1/live-quiz',
      (_) => jsonBody({
        'status': 400,
        'code': 'classroom.live_quiz_no_source',
        'detail': 'x',
      }, status: 400),
    );
    await openClassTool(tester, 'Kiểm tra nhanh');
    await pumpFrames(tester);
    expect(find.text('Chưa soạn được câu hỏi'), findsOneWidget);
    expect(find.textContaining('Chưa có lời giảng 10 phút'), findsOneWidget);
    await tester.tap(find.text('Quay lại lớp'));
    await pumpFrames(tester);
    expect(find.byType(LiveQuizOverlay), findsNothing);
  });

  testApp('học viên nhận câu hỏi, chọn đáp án qua hub, rung, chờ đáp án', (
    tester,
  ) async {
    final h = await enterRoom(tester);
    h.hub.onInvoke = (method, args) => method == 'AnswerLiveQuiz'
        ? {'correct': true, 'points': 137, 'totalScore': 137}
        : null;
    h.hub.emit('LiveQuizStarted', [
      liveQuizJson(startIn: const Duration(seconds: -3)),
    ]);
    await pumpFrames(tester, 2);
    expect(find.text('Câu 1/3'), findsOneWidget);
    // Học viên không thấy đáp án khi câu còn mở.
    expect(find.byIcon(AppIcons.checkCircle), findsNothing);
    final before = h.haptics;

    await tester.tap(find.bySemanticsLabel(RegExp('^Đáp án B')));
    await pumpFrames(tester, 2);
    final call = h.hub.invocations.lastWhere(
      (i) => i.method == 'AnswerLiveQuiz',
    );
    expect(call.args, ['s-1', 'quiz-1', 0, 1]);
    expect(h.haptics, greaterThan(before));
    expect(find.text('Đã chọn. Chờ hết giờ để xem đáp án…'), findsOneWidget);
  });

  testApp('vào muộn: nạp bài kiểm tra đang chạy bằng GetLiveQuiz', (
    tester,
  ) async {
    final h = ClassroomHarness();
    h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) =>
        method == 'GetLiveQuiz'
        ? liveQuizJson(startIn: const Duration(seconds: -30), revealed: 1)
        : null;
    await pumpApp(
      tester,
      backend: h.backend,
      location: '/phong-hoc/s-1',
      extra: h.overrides,
      settle: false,
    );
    await pumpFrames(tester);
    await tester.tap(find.text('Vào lớp'));
    await pumpFrames(tester, 10);
    expect(find.text('Câu 2/3'), findsOneWidget);
  });

  testApp('kết thúc: người đứng đầu được chúc mừng, có pháo hoa, đóng được', (
    tester,
  ) async {
    final h = await enterRoom(tester);
    h.hub.emit('LiveQuizStarted', [
      liveQuizJson(
        startIn: const Duration(seconds: -90),
        revealed: 3,
        leaderboard: [
          leader(classroomMeId, 'Nguyễn Minh Anh', 412, 3, 1),
          leader('lan', 'Trần Lan', 268, 2, 2),
        ],
      ),
    ]);
    await pumpFrames(tester, 2);
    expect(find.text('Bạn đứng đầu lớp!'), findsOneWidget);
    expect(find.byType(Fireworks), findsOneWidget);
    expect(find.text('412 điểm'), findsOneWidget);
    await tester.tap(find.text('Quay lại lớp'));
    await pumpFrames(tester, 2);
    expect(find.byType(LiveQuizOverlay), findsNothing);
  });
}
