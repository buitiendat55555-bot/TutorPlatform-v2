import 'dart:typed_data';

import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/classroom/domain/lecture_recorder.dart';

import '../../support/classroom_harness.dart';
import '../../support/fake_ai.dart';
import '../../support/fake_http.dart';
import '../../support/pump_app.dart';

/// Đợt 2: ghi lời giảng (gia sư) và nút "Em chưa hiểu" (học viên).
Future<void> _enterRoom(
  WidgetTester tester,
  ClassroomHarness h, {
  FakeAiChat? chat,
}) async {
  await pumpApp(
    tester,
    backend: h.backend,
    location: '/phong-hoc/s-1',
    extra: [
      ...h.overrides,
      if (chat != null) aiChatRepositoryProvider.overrideWithValue(chat),
    ],
    settle: false,
  );
  await pumpFrames(tester);
  await tester.tap(find.text('Vào lớp'));
  await pumpFrames(tester, 10);
}

List<({String method, List<Object> args})> _calls(
  ClassroomHarness h,
  String method,
) => h.hub.invocations.where((i) => i.method == method).toList();

const _banner =
    'Đang ghi lời giảng — chỉ giọng gia sư, chép thành chữ trên máy chủ '
    'của lớp, không lưu âm thanh.';

void main() {
  group('Gia sư — ghi lời giảng', () {
    testApp('bật ⇒ báo phòng rồi mở micro, khúc 15 giây được tải; tắt ⇒ dừng', (
      tester,
    ) async {
      final h = ClassroomHarness(role: 'Tutor');
      await _enterRoom(tester, h);
      expect(find.byTooltip('Ghi lời giảng'), findsOneWidget);

      await tester.tap(find.byTooltip('Ghi lời giảng'));
      await pumpFrames(tester);
      expect(_calls(h, 'SetLectureRecording').single.args, ['s-1', true]);
      expect(h.mic.starts, 1);
      expect(find.text(_banner), findsOneWidget);
      expect(find.byTooltip('Dừng ghi lời giảng'), findsOneWidget);

      h.mic.push(Uint8List(15 * lectureBytesPerSecond));
      await pumpFrames(tester);
      expect(h.uploader.uploads, hasLength(1));

      await tester.tap(find.byTooltip('Dừng ghi lời giảng'));
      await pumpFrames(tester);
      expect(_calls(h, 'SetLectureRecording').last.args, ['s-1', false]);
      expect(h.mic.open, isFalse);
      expect(find.text(_banner), findsNothing);
    });

    testApp('máy không mở được micro khi đang gọi ⇒ báo và tắt ghi lại', (
      tester,
    ) async {
      final h = ClassroomHarness(role: 'Tutor');
      h.mic.failStart = true;
      await _enterRoom(tester, h);
      await tester.tap(find.byTooltip('Ghi lời giảng'));
      await pumpFrames(tester);
      expect(
        find.text(
          'Máy này không mở được micro để ghi lời giảng trong lúc gọi video.',
        ),
        findsOneWidget,
      );
      expect(_calls(h, 'SetLectureRecording').map((c) => c.args[1]), [
        true,
        false,
      ]);
    });
  });

  group('Học viên', () {
    testApp('không có nút ghi; gia sư bật ghi ⇒ thấy dải "Đang ghi"', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _enterRoom(tester, h);
      expect(find.byTooltip('Ghi lời giảng'), findsNothing);
      h.hub.emit('LectureRecordingChanged', [
        {'sessionId': 's-1', 'recording': true},
      ]);
      await pumpFrames(tester);
      expect(find.text(_banner), findsOneWidget);
    });

    testApp(
      '"Em chưa hiểu" ⇒ báo Chậm lại cho gia sư, hỏi trợ giảng kèm buổi học',
      (tester) async {
        final h = ClassroomHarness();
        h.backend
          ..on('GET /api/ai/status', (_) => jsonBody(aiStatusJson()))
          ..on('GET /api/ai/conversations', (_) => jsonBody(pageJson(const [])))
          ..on(
            'POST /api/ai/conversations',
            (_) => jsonBody(
              aiConversationJson(id: 'c-new', bookingId: 'b-1'),
              status: 201,
            ),
          )
          ..on(
            'GET /api/ai/conversations/c-new/messages',
            (_) => jsonBody({'items': <Object?>[], 'nextBefore': null}),
          )
          ..on('GET /api/ai/documents', (_) => jsonBody(pageJson(const [])));
        final chat = FakeAiChat();
        await _enterRoom(tester, h, chat: chat);

        await tester.ensureVisible(
          find.text('Em chưa hiểu — nhờ trợ giảng giảng lại'),
        );
        await tester.tap(find.text('Em chưa hiểu — nhờ trợ giảng giảng lại'));
        await pumpFrames(tester, 12);

        expect(_calls(h, 'SendReaction').single.args, ['s-1', 'slow_down']);
        final ask = chat.calls.single;
        expect(ask.lectureSessionId, 's-1');
        expect(ask.mode, AiMode.explain);
        expect(ask.question, startsWith('Em chưa hiểu phần thầy/cô vừa giảng'));
        await chat.close();
        await pumpFrames(tester);
      },
    );
  });
}
