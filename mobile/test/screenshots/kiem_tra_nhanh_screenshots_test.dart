@Tags(['screenshots'])
library;

import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/classroom_harness.dart';
import '../support/fake_http.dart';
import '../support/fonts.dart';
import '../support/live_quiz_fixtures.dart';
import '../support/pump_app.dart';

/// Ảnh Đợt 4 — kiểm tra nhanh trong lớp (390x844, sáng + tối): gia sư chờ AI
/// soạn câu, gia sư thấy đáp án + số bạn đã trả lời (lớp nhóm), học viên chọn
/// đáp án, học viên xem đáp án + giải thích + bảng xếp hạng, kết quả cuối có
/// pháo hoa cho người đứng đầu.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/kiem_tra_nhanh_screenshots_test.dart
const _out = '../../../docs/screenshots/dot-4-kiem-tra-nhanh';

void main() {
  setUpAll(loadAppFonts);

  final board = [
    leader(classroomMeId, 'Nguyễn Minh Anh', 412, 3, 1),
    leader('lan', 'Trần Lan', 268, 2, 2),
    leader('minh', 'Lê Minh', 131, 1, 3),
  ];

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    testApp('gia-su-dang-soan $suffix', (tester) async {
      final h = await enterRoom(
        tester,
        role: 'Tutor',
        group: true,
        brightness: brightness,
      );
      final reply = Completer<void>();
      h.backend.on('POST /api/classroom/sessions/s-1/live-quiz', (_) async {
        await reply.future;
        return jsonBody(liveQuizJson(answers: true));
      });
      await openClassTool(tester, 'Kiểm tra nhanh');
      await pumpFrames(tester, 3);
      await shot('gia-su-dang-soan');
      reply.complete();
      await pumpFrames(tester);
    });

    testApp('gia-su-cau-hoi $suffix', (tester) async {
      final h = await enterRoom(
        tester,
        role: 'Tutor',
        group: true,
        brightness: brightness,
      );
      h.backend.on(
        'POST /api/classroom/sessions/s-1/live-quiz',
        (_) => jsonBody(
          liveQuizJson(
            startIn: const Duration(seconds: -6),
            answers: true,
            answeredCounts: [2, 0, 0],
          ),
        ),
      );
      await openClassTool(tester, 'Kiểm tra nhanh');
      await pumpFrames(tester, 3);
      await shot('gia-su-cau-hoi');
    });

    testApp('hoc-vien-chon-dap-an $suffix', (tester) async {
      final h = await enterRoom(tester, group: true, brightness: brightness);
      h.hub.onInvoke = (method, args) => method == 'AnswerLiveQuiz'
          ? {'correct': true, 'points': 137, 'totalScore': 137}
          : null;
      h.hub.emit('LiveQuizStarted', [
        liveQuizJson(startIn: const Duration(seconds: -6)),
      ]);
      await pumpFrames(tester, 2);
      await tester.tap(find.bySemanticsLabel(RegExp('^Đáp án B')));
      await pumpFrames(tester, 3);
      await shot('hoc-vien-chon-dap-an');
    });

    testApp('hoc-vien-xem-dap-an $suffix', (tester) async {
      final h = await enterRoom(tester, group: true, brightness: brightness);
      h.hub.emit('LiveQuizStarted', [
        liveQuizJson(
          startIn: const Duration(seconds: -23),
          revealed: 1,
          myAnswers: [
            {'questionIndex': 0, 'choice': 1, 'correct': true, 'points': 137},
          ],
          leaderboard: [
            leader(classroomMeId, 'Nguyễn Minh Anh', 137, 1, 1),
            leader('lan', 'Trần Lan', 112, 1, 2),
            leader('minh', 'Lê Minh', 0, 0, 3),
          ],
        ),
      ]);
      await pumpFrames(tester, 3);
      await shot('hoc-vien-xem-dap-an');
    });

    testApp('ket-qua-phao-hoa $suffix', (tester) async {
      final h = await enterRoom(tester, group: true, brightness: brightness);
      h.hub.emit('LiveQuizStarted', [
        liveQuizJson(
          startIn: const Duration(seconds: -90),
          revealed: 3,
          leaderboard: board,
        ),
      ]);
      await tester.pump();
      await tester.pump(const Duration(milliseconds: 900));
      await shot('ket-qua-phao-hoa');
      await pumpFrames(tester, 40);
    });
  }
}
