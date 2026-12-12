import 'dart:typed_data';

import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/classroom/domain/lecture_recorder.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_providers.dart';

import '../../support/classroom_harness.dart';
import '../../support/fake_ai.dart';
import '../../support/fake_http.dart';
import '../../support/pump_app.dart';

/// Đợt 2: ghi lời giảng (gia sư) và nút "Em chưa hiểu" (học viên).
Future<void> _enterRoom(
  WidgetTester tester,
  ClassroomHarness h, {
  FakeAiChat? chat,
  List<Override> extra = const [],
}) async {
  await pumpApp(
    tester,
    backend: h.backend,
    location: '/phong-hoc/s-1',
    extra: [
      ...h.overrides,
      if (chat != null) aiChatRepositoryProvider.overrideWithValue(chat),
      ...extra,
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
      expect(find.byTooltip('Công cụ lớp'), findsOneWidget);

      await openClassTool(tester, 'Ghi lời giảng');
      await pumpFrames(tester);
      expect(_calls(h, 'SetLectureRecording').single.args, ['s-1', true]);
      expect(h.mic.starts, 1);
      expect(find.text(_banner), findsOneWidget);

      h.mic.push(voicedPcm(15 * lectureBytesPerSecond));
      await pumpFrames(tester);
      expect(h.uploader.uploads, hasLength(1));

      await openClassTool(tester, 'Dừng ghi lời giảng');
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
      await openClassTool(tester, 'Ghi lời giảng');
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
      expect(find.byTooltip('Công cụ lớp'), findsNothing);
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
        h.hub.emit('LectureSegmentAdded', [
          {'sessionId': 's-1', 'text': 'Đen ta bằng b bình phương trừ 4ac.'},
        ]);
        await pumpFrames(tester);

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

  group('Đợt 10 — chưa có lời giảng', () {
    const button = 'Em chưa hiểu — nhờ trợ giảng giảng lại';

    testApp(
      'gia sư chưa bật ghi ⇒ báo rõ lý do, vẫn gửi Chậm lại, không gọi AI',
      (tester) async {
        final h = ClassroomHarness();
        final chat = FakeAiChat();
        await _enterRoom(tester, h, chat: chat);
        await tester.ensureVisible(find.text(button));
        await tester.tap(find.text(button));
        await pumpFrames(tester, 8);
        expect(find.textContaining('chưa bật "Ghi lời giảng"'), findsOneWidget);
        expect(find.text('Tự hỏi'), findsOneWidget);
        expect(_calls(h, 'SendReaction').single.args, ['s-1', 'slow_down']);
        expect(chat.calls, isEmpty);
        await chat.close();
      },
    );

    testApp('đang ghi nhưng chưa có đoạn nào ⇒ báo đang chép, thử lại sau', (
      tester,
    ) async {
      final h = ClassroomHarness();
      h.consent.ids.add('s-1');
      final chat = FakeAiChat();
      await _enterRoom(tester, h, chat: chat);
      h.hub.emit('LectureRecordingChanged', [
        {'sessionId': 's-1', 'recording': true},
      ]);
      await pumpFrames(tester);
      await tester.ensureVisible(find.text(button));
      await tester.tap(find.text(button));
      await pumpFrames(tester, 8);
      expect(find.textContaining('Lời giảng đang được chép'), findsOneWidget);
      expect(chat.calls, isEmpty);
      await chat.close();
    });
  });

  group('Đợt 10 — micro gia sư im lặng', () {
    testApp('5 giây im lặng ⇒ dải cảnh báo hướng dẫn bật micro máy ảo', (
      tester,
    ) async {
      final h = ClassroomHarness(role: 'Tutor');
      await _enterRoom(tester, h);
      await openClassTool(tester, 'Ghi lời giảng');
      h.mic.push(Uint8List(6 * lectureBytesPerSecond));
      await pumpFrames(tester);
      expect(find.textContaining('Micro không thu được tiếng'), findsOneWidget);
      expect(h.uploader.uploads, isEmpty);
      h.mic.push(voicedPcm(lectureBytesPerSecond));
      await pumpFrames(tester);
      expect(find.textContaining('Micro không thu được tiếng'), findsNothing);
    });

    testApp('có lời giảng mẫu ⇒ nút "Dùng lời giảng mẫu" thay micro', (
      tester,
    ) async {
      final h = ClassroomHarness(role: 'Tutor');
      final wav = wavFromPcm16(voicedPcm(2 * lectureBytesPerSecond));
      await _enterRoom(
        tester,
        h,
        extra: [sampleLectureLoaderProvider.overrideWithValue(() async => wav)],
      );
      await openClassTool(tester, 'Ghi lời giảng');
      h.mic.push(Uint8List(6 * lectureBytesPerSecond));
      await pumpFrames(tester);
      await tester.ensureVisible(find.text('Dùng lời giảng mẫu'));
      await tester.tap(find.text('Dùng lời giảng mẫu'));
      await pumpFrames(tester);
      expect(h.mic.open, isFalse);
      expect(
        find.text('Đang dùng lời giảng mẫu (bản ghi sẵn) thay micro.'),
        findsOneWidget,
      );
      // Bản ghi phát theo nhịp thật: sau 15 giây có một khúc được tải.
      for (var i = 0; i < 16; i++) {
        await tester.pump(const Duration(seconds: 1));
      }
      expect(h.uploader.uploads, hasLength(1));
      await openClassTool(tester, 'Dừng ghi lời giảng');
      await pumpFrames(tester);
    });
  });

  group('Học viên — xác nhận ghi lời giảng', () {
    void recording(ClassroomHarness h) =>
        h.hub.emit('LectureRecordingChanged', [
          {'sessionId': 's-1', 'recording': true},
        ]);

    testApp('lần đầu ⇒ hộp xác nhận; đồng ý ⇒ nhớ, lần sau không hỏi', (
      tester,
    ) async {
      final h = ClassroomHarness();
      await _enterRoom(tester, h);
      recording(h);
      await pumpFrames(tester);
      expect(find.text('Gia sư đang ghi lời giảng'), findsOneWidget);
      expect(find.textContaining('giữ 30 ngày'), findsOneWidget);
      await tester.tap(find.text('Đã hiểu, vào học'));
      await pumpFrames(tester);
      expect(find.text('Gia sư đang ghi lời giảng'), findsNothing);
      expect(h.consent.ids, {'s-1'});
      expect(find.text(_banner), findsOneWidget);
    });

    testApp('đã xác nhận buổi này từ trước ⇒ không hỏi lại', (tester) async {
      final h = ClassroomHarness();
      h.consent.ids.add('s-1');
      await _enterRoom(tester, h);
      recording(h);
      await pumpFrames(tester);
      expect(find.text('Gia sư đang ghi lời giảng'), findsNothing);
      expect(find.text(_banner), findsOneWidget);
    });

    testApp(
      'Đợt 12: lời giảng trực tiếp hiện từng câu, thu gọn còn câu mới nhất',
      (tester) async {
        final h = ClassroomHarness();
        h.consent.ids.add('s-1');
        await _enterRoom(tester, h);
        recording(h);
        await pumpFrames(tester);
        expect(find.textContaining('Chờ câu đầu tiên'), findsOneWidget);

        for (final (i, text) in const [
          'Hôm nay ta học phương trình bậc hai.',
          'Tính delta bằng b bình phương trừ bốn a c.',
        ].indexed) {
          h.hub.emit('LectureSegmentAdded', [
            {
              'id': 'seg-$i',
              'sessionId': 's-1',
              'startedAt': '2030-01-07T12:00:00Z',
              'endedAt': '2030-01-07T12:00:15Z',
              'text': text,
            },
          ]);
          await pumpFrames(tester);
        }
        expect(
          find.text('Hôm nay ta học phương trình bậc hai.'),
          findsOneWidget,
        );
        expect(
          find.text('Tính delta bằng b bình phương trừ bốn a c.'),
          findsOneWidget,
        );
        expect(find.text(_banner), findsOneWidget);

        // Thu gọn: còn tiêu đề + câu mới nhất, ẩn lời nhắc và câu cũ.
        await tester.tap(find.bySemanticsLabel(RegExp('^Thu gọn lời giảng')));
        await pumpFrames(tester);
        expect(find.text(_banner), findsNothing);
        expect(find.text('Hôm nay ta học phương trình bậc hai.'), findsNothing);
        expect(
          find.text('Tính delta bằng b bình phương trừ bốn a c.'),
          findsOneWidget,
        );
        await tester.tap(
          find.bySemanticsLabel(RegExp('^Mở lời giảng trực tiếp')),
        );
        await pumpFrames(tester);
        expect(find.text(_banner), findsOneWidget);
      },
    );

    testApp('Đợt 12: đủ 40 câu, mở lại vẫn thấy câu mới nhất; trùng id bỏ qua; '
        'lần ghi mới khung trống', (tester) async {
      final h = ClassroomHarness();
      h.consent.ids.add('s-1');
      await _enterRoom(tester, h);
      recording(h);
      await pumpFrames(tester);

      void segment(int i) => h.hub.emit('LectureSegmentAdded', [
        {
          'id': 'seg-$i',
          'sessionId': 's-1',
          'startedAt': '2030-01-07T12:00:00Z',
          'endedAt': '2030-01-07T12:00:15Z',
          'text': 'Câu số $i.',
        },
      ]);
      for (var i = 1; i <= 45; i++) {
        segment(i);
      }
      await pumpFrames(tester);
      // Câu mới nhất nằm trong khung nhìn (không bị che dưới vùng cuộn).
      expect(find.text('Câu số 45.').hitTestable(), findsOneWidget);

      // Thu gọn rồi mở lại khi danh sách đã đủ 40 câu: vẫn ở câu mới nhất.
      await tester.tap(find.bySemanticsLabel(RegExp('^Thu gọn lời giảng')));
      await pumpFrames(tester);
      segment(46);
      await tester.tap(
        find.bySemanticsLabel(RegExp('^Mở lời giảng trực tiếp')),
      );
      await pumpFrames(tester);
      expect(find.text('Câu số 46.').hitTestable(), findsOneWidget);

      // Nối lại SignalR phát lại đoạn cũ: không hiện câu lặp.
      segment(46);
      await pumpFrames(tester);
      expect(find.text('Câu số 46.'), findsOneWidget);

      // Tắt rồi bật ghi lại: khung bắt đầu trống.
      h.hub.emit('LectureRecordingChanged', [
        {'sessionId': 's-1', 'recording': false},
      ]);
      await pumpFrames(tester);
      recording(h);
      await pumpFrames(tester);
      expect(find.text('Câu số 46.'), findsNothing);
      expect(find.textContaining('Chờ câu đầu tiên'), findsOneWidget);
    });

    testApp('chọn Rời lớp ⇒ rời phòng, không ghi nhớ', (tester) async {
      final h = ClassroomHarness();
      await _enterRoom(tester, h);
      recording(h);
      await pumpFrames(tester);
      await tester.tap(find.text('Rời lớp').last);
      await pumpFrames(tester, 10);
      expect(_calls(h, 'LeaveSession'), isNotEmpty);
      expect(h.consent.ids, isEmpty);
    });

    testApp('gia sư không bị hỏi', (tester) async {
      final h = ClassroomHarness(role: 'Tutor');
      await _enterRoom(tester, h);
      recording(h);
      await pumpFrames(tester);
      expect(find.text('Gia sư đang ghi lời giảng'), findsNothing);
    });
  });
}
