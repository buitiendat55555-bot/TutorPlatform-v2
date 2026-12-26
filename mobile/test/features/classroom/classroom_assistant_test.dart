import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/router.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/classroom_assistant_sheet.dart';

import '../../support/classroom_harness.dart';
import '../../support/fake_ai.dart';
import '../../support/fake_http.dart';
import '../../support/pump_app.dart';

const _cite = AiCitation(
  index: 1,
  documentId: 'd-1',
  chunkId: 'k-1',
  title: 'dao-ham-co-ban.pdf',
  page: 3,
  snippet: 'Đạo hàm của hàm số f tại x0…',
);

/// Đăng ký các route AI lên backend giả của phòng học (bookingId = `b-1`).
void _aiRoutes(
  ClassroomHarness h, {
  List<Map<String, Object?>>? conversations,
  Map<String, Object?>? status,
  List<Map<String, Object?>> history = const [],
  List<Map<String, Object?>>? documents,
}) {
  h.backend
    ..on('GET /api/ai/status', (_) => jsonBody(status ?? aiStatusJson()))
    ..on(
      'GET /api/ai/conversations',
      (_) => jsonBody(pageJson(conversations ?? const [])),
    )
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
    ..on(
      'GET /api/ai/conversations/c-9/messages',
      (_) => jsonBody({'items': history, 'nextBefore': null}),
    )
    ..on(
      'GET /api/ai/documents',
      (_) => jsonBody(pageJson(documents ?? const [])),
    )
    ..on('GET /api/ai/documents/d-1', (_) => jsonBody(aiDocumentJson()))
    ..on(
      'GET /api/ai/documents/d-1/chunks/k-1',
      (_) => jsonBody({
        'id': 'k-1',
        'documentId': 'd-1',
        'documentTitle': 'dao-ham-co-ban.pdf',
        'ordinal': 0,
        'page': 3,
        'content': 'Đạo hàm của hàm số f tại x0 là giới hạn của tỉ số.',
      }),
    );
}

Map<String, Object?> _bookingConversation() =>
    aiConversationJson(id: 'c-9', title: 'Buổi Toán', bookingId: 'b-1');

final Finder _panelField = find.descendant(
  of: find.byType(ClassroomAssistantPanel),
  matching: find.byType(TextField),
);

Future<ProviderContainer> _enterRoom(
  WidgetTester tester,
  ClassroomHarness h,
  FakeAiChat chat,
) async {
  final container = await pumpApp(
    tester,
    backend: h.backend,
    location: '/phong-hoc/s-1',
    extra: [...h.overrides, aiChatRepositoryProvider.overrideWithValue(chat)],
    settle: false,
  );
  await pumpFrames(tester);
  await tester.tap(find.text('Vào lớp'));
  await pumpFrames(tester, 10);
  return container;
}

Future<void> _openPanel(WidgetTester tester) async {
  await tester.tap(find.byTooltip('Mở trợ giảng của buổi này'));
  await pumpFrames(tester, 10);
}

Future<void> _ask(WidgetTester tester, String text) async {
  await tester.enterText(_panelField, text);
  await tester.pump();
  await tester.tap(find.text('Gửi'));
  await pumpFrames(tester, 8);
}

Future<void> _closePanel(WidgetTester tester) async {
  await tester.tap(find.byTooltip('Đóng trợ giảng'));
  await pumpFrames(tester, 10);
}

void main() {
  group('Ngăn trợ giảng trong phòng học', () {
    testApp('mở và đóng ngăn không làm mất cuộc gọi', (tester) async {
      final h = ClassroomHarness();
      _aiRoutes(h);
      final chat = FakeAiChat();
      await _enterRoom(tester, h, chat);
      expect(find.text('Trợ giảng · Buổi này'), findsNothing);

      await _openPanel(tester);
      expect(find.text('Trợ giảng · Buổi này'), findsOneWidget);
      expect(
        find.textContaining('Chỉ bạn thấy. Câu hỏi không chia sẻ'),
        findsOneWidget,
      );
      expect(find.text('Hỏi nhanh về bài đang học'), findsOneWidget);
      expect(
        find.text('Trợ giảng AI · tự động lọc nội dung không phù hợp'),
        findsOneWidget,
      );

      await _closePanel(tester);
      expect(find.text('Trợ giảng · Buổi này'), findsNothing);
      // Phòng vẫn nguyên: chưa rời hub, chưa gác máy, màn hình vẫn sáng.
      expect(h.hub.invocations.any((i) => i.method == 'LeaveSession'), isFalse);
      expect(h.port.closed, isFalse);
      expect(h.source.opened.single.stopped, isFalse);
      expect(h.wakelockOff, 0);
      expect(find.text('Video'), findsOneWidget);
    });

    testApp('từ chối quyền camera/micro: vẫn mở và hỏi được', (tester) async {
      final h = ClassroomHarness(
        camera: PermissionResult.permanentlyDenied,
        microphone: PermissionResult.permanentlyDenied,
      );
      _aiRoutes(h);
      final chat = FakeAiChat();
      await _enterRoom(tester, h, chat);
      await _openPanel(tester);
      await _ask(tester, 'Giải thích giới hạn');
      expect(chat.calls.single.question, 'Giải thích giới hạn');
      expect(find.text('Trợ giảng · Buổi này'), findsOneWidget);
    });

    testApp(
      'học viên: tạo hội thoại gắn bookingId, chế độ Gợi ý, stream từng phần',
      (tester) async {
        final h = ClassroomHarness();
        _aiRoutes(h);
        final chat = FakeAiChat();
        await _enterRoom(tester, h, chat);
        await _openPanel(tester);
        await _ask(tester, 'Đạo hàm của x^2?');

        final create = h.backend.api.requests.singleWhere(
          (r) => r.method == 'POST' && r.path == '/api/ai/conversations',
        );
        expect((create.data as Map)['bookingId'], 'b-1');
        final call = chat.calls.single;
        expect(call.conversationId, 'c-new');
        expect(call.mode, AiMode.hint);
        expect(call.documentIds, isEmpty);
        // Câu hỏi đi qua REST/SSE, không đi qua hub phòng học (chỉ có các lệnh
        // lúc vào lớp: tham gia + đồng bộ bài kiểm tra nhanh đang chạy + hỏi
        // đáp ẩn danh, bình chọn của Đợt 17 và ngưỡng nhắc treo máy).
        expect(
          h.hub.invocations.map((i) => i.method).toSet().difference({
            'JoinSession',
            'GetLiveQuiz',
            'GetQna',
            'GetPoll',
            'GetAttendance',
          }),
          isEmpty,
        );

        expect(find.text('Dừng'), findsOneWidget);
        chat.emitAll(
          ['Thử từ ', 'định nghĩa [1]'],
          citations: const [_cite],
          done: false,
        );
        await pumpFrames(tester, 3);
        expect(find.textContaining('Thử từ định nghĩa'), findsOneWidget);
        expect(find.text('Dừng'), findsOneWidget);

        chat.emit(const AiDoneChunk(citationsUsed: [1]));
        await chat.close();
        await pumpFrames(tester, 4);
        expect(find.text('Gửi'), findsOneWidget);
        expect(find.textContaining('dao-ham-co-ban.pdf'), findsOneWidget);
      },
    );

    testApp('dùng lại hội thoại gần nhất của buổi và hiện lịch sử', (
      tester,
    ) async {
      final h = ClassroomHarness();
      _aiRoutes(
        h,
        conversations: [
          aiConversationJson(id: 'c-other'),
          _bookingConversation(),
        ],
        history: [
          aiMessageJson(id: 'm1', role: 'User', content: 'Câu hỏi cũ'),
          aiMessageJson(
            id: 'm2',
            role: 'Assistant',
            content: 'Trả lời cũ của trợ giảng',
          ),
        ],
      );
      final chat = FakeAiChat();
      await _enterRoom(tester, h, chat);
      await _openPanel(tester);
      expect(find.text('Câu hỏi cũ'), findsOneWidget);
      expect(find.textContaining('Trả lời cũ'), findsOneWidget);
      await _ask(tester, 'Hỏi tiếp');
      expect(chat.calls.single.conversationId, 'c-9');
      expect(
        h.backend.api.requests.where(
          (r) => r.method == 'POST' && r.path == '/api/ai/conversations',
        ),
        isEmpty,
      );
    });

    testApp('gia sư: cũng dùng được, chế độ mặc định Giải thích', (
      tester,
    ) async {
      final h = ClassroomHarness(role: 'Tutor');
      _aiRoutes(h);
      final chat = FakeAiChat();
      await _enterRoom(tester, h, chat);
      await _openPanel(tester);
      await _ask(tester, 'Gợi ý cách giảng quy tắc chuỗi');
      expect(chat.calls.single.mode, AiMode.explain);
      expect(chat.calls.single.conversationId, 'c-new');
    });

    testApp('chọn chế độ Trả lời nhanh và giới hạn theo tài liệu của buổi', (
      tester,
    ) async {
      final h = ClassroomHarness();
      _aiRoutes(h, documents: [aiDocumentJson()]);
      final chat = FakeAiChat();
      await _enterRoom(tester, h, chat);
      await _openPanel(tester);
      await tester.ensureVisible(find.text('Trả lời nhanh'));
      await tester.tap(find.text('Trả lời nhanh'));
      await tester.ensureVisible(find.text('dao-ham-co-ban.pdf'));
      await tester.tap(find.text('dao-ham-co-ban.pdf'));
      await tester.pump();
      await _ask(tester, 'Đáp án?');
      expect(chat.calls.single.mode, AiMode.answer);
      expect(chat.calls.single.documentIds, ['d-1']);
      final docs = h.backend.api.requests.firstWhere(
        (r) => r.method == 'GET' && r.path == '/api/ai/documents',
      );
      expect(docs.queryParameters['bookingId'], 'b-1');
    });

    testApp('chạm trích dẫn [1] mở trình xem tài liệu; quay lại vẫn ở ngăn', (
      tester,
    ) async {
      final h = ClassroomHarness();
      _aiRoutes(h);
      final chat = FakeAiChat();
      await _enterRoom(tester, h, chat);
      await _openPanel(tester);
      await _ask(tester, 'Hỏi');
      chat.emitAll(['Theo tài liệu [1]'], citations: const [_cite]);
      await chat.close();
      await pumpFrames(tester, 4);

      await tester.tap(find.text('[1]').first);
      await pumpFrames(tester, 10);
      expect(find.text('Đoạn được trích dẫn'), findsOneWidget);
      expect(find.textContaining('là giới hạn của tỉ số'), findsOneWidget);

      await tester.tap(find.byTooltip('Quay lại'));
      await pumpFrames(tester, 10);
      expect(find.text('Trợ giảng · Buổi này'), findsOneWidget);
      expect(h.hub.invocations.any((i) => i.method == 'LeaveSession'), isFalse);
    });

    testApp(
      'AI ngoại tuyến (ai.unavailable): banner, ô nhập khoá, cuộc gọi vẫn chạy',
      (tester) async {
        final h = ClassroomHarness();
        _aiRoutes(h, status: aiStatusJson(available: false));
        final chat = FakeAiChat();
        await _enterRoom(tester, h, chat);
        await _openPanel(tester);
        expect(find.text('Trợ giảng đang tạm nghỉ'), findsWidgets);
        expect(tester.widget<TextField>(_panelField).enabled, isFalse);
        await _closePanel(tester);
        // Chức năng khác vẫn chạy: tắt mic trong phòng.
        await tester.tap(find.byTooltip('Tắt micro'));
        await pumpFrames(tester);
        expect(find.byTooltip('Bật micro'), findsOneWidget);
      },
    );

    testApp('AI bị tắt (ai.disabled): thông báo đúng lý do', (tester) async {
      final h = ClassroomHarness();
      _aiRoutes(h, status: aiStatusJson(available: false, enabled: false));
      await _enterRoom(tester, h, FakeAiChat());
      await _openPanel(tester);
      expect(find.text('Trợ giảng đang bị tắt trên hệ thống.'), findsOneWidget);
      expect(tester.widget<TextField>(_panelField).enabled, isFalse);
    });

    testApp('hết hạn mức ngày: ô nhập khoá kèm giờ đặt lại', (tester) async {
      final h = ClassroomHarness();
      _aiRoutes(h, status: aiStatusJson(chatRemaining: 0));
      await _enterRoom(tester, h, FakeAiChat());
      await _openPanel(tester);
      expect(
        find.text('Bạn đã dùng hết lượt hôm nay, lượt mới lúc 00:00.'),
        findsOneWidget,
      );
    });

    testApp('429 khi hỏi: khối lỗi tiếng Việt và Thử lại hỏi lại được', (
      tester,
    ) async {
      final h = ClassroomHarness();
      _aiRoutes(h);
      final chat = FakeAiChat()
        ..failuresOnce.add(
          const AppException(status: 429, code: 'ai.rate_limited'),
        );
      await _enterRoom(tester, h, chat);
      await _openPanel(tester);
      await _ask(tester, 'Hỏi nhanh');
      await pumpFrames(tester);
      expect(
        find.text('Bạn hỏi hơi nhanh. Chờ một lát rồi thử lại.'),
        findsOneWidget,
      );
      await tester.tap(find.text('Thử lại').first);
      await pumpFrames(tester);
      expect(chat.calls.length, 2);
      expect(chat.calls.last.question, 'Hỏi nhanh');
    });

    testApp('tạo hội thoại lỗi (429): báo lỗi và Thử lại gửi lại câu hỏi', (
      tester,
    ) async {
      final h = ClassroomHarness();
      _aiRoutes(h);
      var fail = true;
      h.backend.on('POST /api/ai/conversations', (_) {
        if (fail) return problemBody(429, code: 'ai.rate_limited');
        return jsonBody(
          aiConversationJson(id: 'c-new', bookingId: 'b-1'),
          status: 201,
        );
      });
      final chat = FakeAiChat();
      await _enterRoom(tester, h, chat);
      await _openPanel(tester);
      await _ask(tester, 'Câu đầu');
      expect(
        find.text('Bạn hỏi hơi nhanh. Chờ một lát rồi thử lại.'),
        findsOneWidget,
      );
      expect(chat.calls, isEmpty);
      fail = false;
      await tester.tap(find.text('Thử lại'));
      await pumpFrames(tester, 8);
      expect(chat.calls.single.question, 'Câu đầu');
    });

    testApp('đóng ngăn khi đang stream ⇒ huỷ yêu cầu, không rò luồng', (
      tester,
    ) async {
      final h = ClassroomHarness();
      _aiRoutes(h);
      final chat = FakeAiChat();
      await _enterRoom(tester, h, chat);
      await _openPanel(tester);
      await _ask(tester, 'Hỏi');
      chat.emitAll(['Đang trả lời…'], done: false);
      await pumpFrames(tester, 3);
      expect(chat.cancelled, isFalse);
      await _closePanel(tester);
      expect(chat.cancelled, isTrue);
      expect(h.port.closed, isFalse);
    });

    testApp('buổi học kết thúc khi ngăn đang mở ⇒ huỷ luồng, ngăn đóng', (
      tester,
    ) async {
      final h = ClassroomHarness();
      _aiRoutes(h);
      final chat = FakeAiChat();
      await _enterRoom(tester, h, chat);
      await _openPanel(tester);
      await _ask(tester, 'Hỏi');
      chat.emitAll(['Đang trả lời…'], done: false);
      await pumpFrames(tester, 3);
      h.hub
        ..onInvoke = (m, a) {
          if (m == 'JoinSession') {
            throw Exception('HubException: classroom.outside_window');
          }
          return null;
        }
        ..dropToReconnecting()
        ..reconnectSucceeded();
      await pumpFrames(tester, 12);
      expect(find.text('Buổi học đã kết thúc'), findsOneWidget);
      expect(find.text('Trợ giảng · Buổi này'), findsNothing);
      expect(chat.cancelled, isTrue);
    });

    testApp('rời trang phòng học khi ngăn đang mở ⇒ huỷ luồng', (tester) async {
      final h = ClassroomHarness();
      _aiRoutes(h);
      final chat = FakeAiChat();
      final container = await _enterRoom(tester, h, chat);
      await _openPanel(tester);
      await _ask(tester, 'Hỏi');
      chat.emitAll(['Đang trả lời…'], done: false);
      await pumpFrames(tester, 3);
      container.read(routerProvider).go('/');
      await pumpFrames(tester, 12);
      expect(find.text('Trợ giảng · Buổi này'), findsNothing);
      expect(chat.cancelled, isTrue);
    });

    testApp('chữ 1.3x và vùng chạm: không tràn, nút ≥ 48dp', (tester) async {
      tester.platformDispatcher.textScaleFactorTestValue = 1.3;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      final h = ClassroomHarness();
      _aiRoutes(h, documents: [aiDocumentJson()]);
      await _enterRoom(tester, h, FakeAiChat());
      await _openPanel(tester);
      expect(tester.takeException(), isNull);
      for (final tip in ['Đóng trợ giảng']) {
        final size = tester.getSize(find.byTooltip(tip));
        expect(size.width, greaterThanOrEqualTo(48));
        expect(size.height, greaterThanOrEqualTo(48));
      }
    });
  });
}
