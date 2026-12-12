import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/audio/recorder.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/data/document_picker.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';

import '../../support/fake_ai.dart';
import '../../support/fake_http.dart';
import '../../support/fake_webrtc.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

const _cite = AiCitation(
  index: 1,
  documentId: 'd-1',
  chunkId: 'k-1',
  title: 'dao-ham-co-ban.pdf',
  page: 3,
  snippet: 'Đạo hàm của hàm số f tại x0 là giới hạn…',
);

TestBackend _thread({
  Map<String, Object?>? status,
  List<Map<String, Object?>> history = const [],
}) => aiBackend(status: status)
  ..on('GET /api/ai/conversations/c-1', (_) => jsonBody(aiConversationJson()))
  ..on(
    'GET /api/ai/conversations/c-1/messages',
    (_) => jsonBody({'items': history, 'nextBefore': null}),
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

Future<void> _ask(WidgetTester tester, String text) async {
  await tester.enterText(find.byType(TextField), text);
  await tester.pump();
  await tester.tap(find.text('Gửi'));
  await pumpFrames(tester, 2);
}

void main() {
  group('Danh sách hội thoại', () {
    testApp('rỗng: trạng thái rỗng kèm nút Bắt đầu hỏi', (tester) async {
      await pumpApp(
        tester,
        backend: aiBackend(conversations: const []),
        location: '/tro-giang',
      );
      expect(find.text('Chưa có cuộc trò chuyện nào'), findsOneWidget);
      expect(find.text('Bắt đầu hỏi'), findsOneWidget);
    });

    testApp('lỗi tải: hiện lỗi và nút Thử lại', (tester) async {
      final b = aiBackend()
        ..on('GET /api/ai/conversations', (_) => problemBody(500));
      await pumpApp(tester, backend: b, location: '/tro-giang');
      expect(find.text('Không tải được dữ liệu'), findsOneWidget);
      expect(find.text('Thử lại'), findsOneWidget);
    });

    testApp('AI tắt: banner "đang tạm nghỉ", vẫn thấy lịch sử', (tester) async {
      await pumpApp(
        tester,
        backend: aiBackend(status: aiStatusJson(available: false)),
        location: '/tro-giang',
      );
      expect(find.text('Trợ giảng đang tạm nghỉ'), findsOneWidget);
      expect(find.text('Kiểm tra lại'), findsOneWidget);
      // Đợt 11: lịch sử nằm dưới lưới công cụ.
      await tester.scrollUntilVisible(
        find.text('Đạo hàm cơ bản'),
        300,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Đạo hàm cơ bản'), findsOneWidget);
    });

    testApp('bấm (+) tạo hội thoại rồi mở thread', (tester) async {
      final b = _thread()
        ..on(
          'POST /api/ai/conversations',
          (_) => jsonBody(aiConversationJson()),
        );
      await pumpApp(tester, backend: b, location: '/tro-giang');
      await tester.tap(find.byTooltip('Cuộc trò chuyện mới'));
      await tester.pumpAndSettle();
      expect(
        b.api.requests.where(
          (r) => r.method == 'POST' && r.path == '/api/ai/conversations',
        ),
        hasLength(1),
      );
      expect(find.text('Hãy đặt câu hỏi đầu tiên'), findsOneWidget);
    });
  });

  group('Thread', () {
    testApp('lịch sử hiện câu hỏi (đề mục) và khối trả lời có nguồn', (
      tester,
    ) async {
      await pumpApp(
        tester,
        backend: _thread(
          history: [
            aiMessageJson(
              id: 'm2',
              role: 'Assistant',
              content: 'Thử từ định nghĩa [1]',
              citations: [
                {
                  'index': 1,
                  'documentId': 'd-1',
                  'chunkId': 'k-1',
                  'title': 'dao-ham-co-ban.pdf',
                  'page': 3,
                },
              ],
            ),
            aiMessageJson(
              id: 'm1',
              role: 'User',
              content: 'Tại sao đạo hàm x²?',
            ),
          ],
        ),
        extra: [aiChatRepositoryProvider.overrideWithValue(FakeAiChat())],
        location: '/tro-giang/c-1',
      );
      expect(find.text('Tại sao đạo hàm x²?'), findsOneWidget);
      expect(find.text('Trợ giảng · Gợi ý'), findsOneWidget);
      // Đợt 12: hội thoại ngắn nằm sát trên, không có khoảng trống lớn phía
      // trên câu hỏi (danh sách đảo chiều trước đây dồn xuống đáy).
      final screen = tester.view.physicalSize / tester.view.devicePixelRatio;
      expect(
        tester.getTopLeft(find.text('Tại sao đạo hàm x²?')).dy,
        lessThan(screen.height * 0.25),
      );
      expect(find.text('Nguồn:'), findsOneWidget);
      expect(
        find.text('Trợ giảng AI · tự động lọc nội dung không phù hợp'),
        findsOneWidget,
      );
    });

    testApp(
      'Đợt 10: 15 giây chưa có chữ ⇒ báo trợ giảng chậm, vẫn bấm Dừng được',
      (tester) async {
        final chat = FakeAiChat();
        await pumpApp(
          tester,
          backend: _thread(),
          extra: [aiChatRepositoryProvider.overrideWithValue(chat)],
          location: '/tro-giang/c-1',
        );
        await _ask(tester, 'Đạo hàm của x^2?');
        expect(find.textContaining('chậm hơn thường lệ'), findsNothing);
        await tester.pump(const Duration(seconds: 16));
        expect(find.textContaining('chậm hơn thường lệ'), findsOneWidget);
        expect(find.text('Dừng'), findsOneWidget);
        chat.emitAll(['Xong']);
        await chat.close();
        await pumpFrames(tester);
        expect(find.textContaining('chậm hơn thường lệ'), findsNothing);
      },
    );

    testApp(
      'stream: chữ đổ dần, Gửi thành Dừng, trích dẫn mở trình xem đúng đoạn',
      (tester) async {
        final chat = FakeAiChat();
        await pumpApp(
          tester,
          backend: _thread(),
          extra: [aiChatRepositoryProvider.overrideWithValue(chat)],
          location: '/tro-giang/c-1',
        );
        await _ask(tester, 'Đạo hàm của x^2?');
        expect(chat.calls.single.question, 'Đạo hàm của x^2?');
        expect(chat.calls.single.mode, AiMode.hint);
        // Chưa có token: skeleton + "Đang soạn câu trả lời…", nút Dừng.
        expect(find.text('Đang soạn câu trả lời…'), findsOneWidget);
        expect(find.text('Dừng'), findsOneWidget);
        expect(find.text('Gửi'), findsNothing);

        chat.emitAll(
          ['Thử từ ', 'định nghĩa [1]'],
          citations: const [_cite],
          done: false,
        );
        await pumpFrames(tester, 2);
        expect(find.textContaining('Thử từ định nghĩa'), findsOneWidget);
        expect(find.text('Dừng'), findsOneWidget);

        chat.emit(const AiDoneChunk(citationsUsed: [1]));
        await chat.close();
        await pumpFrames(tester);
        expect(find.text('Gửi'), findsOneWidget);

        await tester.tap(find.text('[1]'));
        await pumpFrames(tester);
        expect(find.text('Trang 3'), findsOneWidget);
        expect(find.byKey(const Key('viewer-cited')), findsOneWidget);
        expect(find.text('Đoạn được trích dẫn'), findsOneWidget);
        expect(
          find.text('Đạo hàm của hàm số f tại x0 là giới hạn của tỉ số.'),
          findsOneWidget,
        );
      },
    );

    testApp('chọn "Trả lời nhanh" ⇒ gửi mode Answer', (tester) async {
      final chat = FakeAiChat();
      await pumpApp(
        tester,
        backend: _thread(),
        extra: [aiChatRepositoryProvider.overrideWithValue(chat)],
        location: '/tro-giang/c-1',
      );
      await tester.ensureVisible(find.text('Trả lời nhanh'));
      await tester.tap(find.text('Trả lời nhanh'));
      await tester.pump();
      expect(
        find.text('Mình sẽ đưa câu trả lời gọn, kèm lý do ngắn.'),
        findsOneWidget,
      );
      await _ask(tester, 'Đáp án?');
      expect(chat.calls.single.mode, AiMode.answer);
    });

    testApp(
      'bấm Dừng ⇒ huỷ yêu cầu, giữ chữ đã có, "Đã dừng." và Tiếp tục hỏi',
      (tester) async {
        final chat = FakeAiChat();
        await pumpApp(
          tester,
          backend: _thread(),
          extra: [aiChatRepositoryProvider.overrideWithValue(chat)],
          location: '/tro-giang/c-1',
        );
        await _ask(tester, 'Câu hỏi dài');
        chat.emit(const AiTextChunk('Một phần câu trả lời'));
        await pumpFrames(tester, 2);

        await tester.tap(find.text('Dừng'));
        await pumpFrames(tester, 2);

        expect(chat.cancelled, isTrue);
        expect(find.textContaining('Một phần câu trả lời'), findsOneWidget);
        expect(find.text('Đã dừng.'), findsOneWidget);
        expect(find.text('Tiếp tục hỏi'), findsOneWidget);
        expect(find.text('Gửi'), findsOneWidget);

        await tester.tap(find.text('Tiếp tục hỏi'));
        await pumpFrames(tester, 2);
        expect(chat.calls, hasLength(2));
        expect(chat.calls.last.question, 'Câu hỏi dài');
      },
    );

    testApp('app paused khi đang stream ⇒ huỷ và "Đã dừng."', (tester) async {
      final chat = FakeAiChat();
      await pumpApp(
        tester,
        backend: _thread(),
        extra: [aiChatRepositoryProvider.overrideWithValue(chat)],
        location: '/tro-giang/c-1',
      );
      await _ask(tester, 'Hỏi');
      chat.emit(const AiTextChunk('Đang trả lời'));
      await pumpFrames(tester, 2);
      tester.binding
        ..handleAppLifecycleStateChanged(AppLifecycleState.inactive)
        ..handleAppLifecycleStateChanged(AppLifecycleState.hidden)
        ..handleAppLifecycleStateChanged(AppLifecycleState.paused)
        // Khi paused Flutter không dựng khung; quay lại app mới thấy kết quả.
        ..handleAppLifecycleStateChanged(AppLifecycleState.hidden)
        ..handleAppLifecycleStateChanged(AppLifecycleState.inactive)
        ..handleAppLifecycleStateChanged(AppLifecycleState.resumed);
      await pumpFrames(tester, 2);

      expect(chat.cancelled, isTrue);
      expect(find.text('Đã dừng.'), findsOneWidget);
    });

    testApp('rời màn khi đang stream ⇒ huỷ yêu cầu', (tester) async {
      final chat = FakeAiChat();
      await pumpApp(
        tester,
        backend: _thread(),
        extra: [aiChatRepositoryProvider.overrideWithValue(chat)],
        location: '/tro-giang/c-1',
      );
      await _ask(tester, 'Hỏi');
      expect(chat.cancelled, isFalse);

      await tester.tap(find.byTooltip('Quay lại'));
      await tester.pumpAndSettle();

      expect(chat.cancelled, isTrue);
    });

    testApp('429 hết lượt: khối lỗi có thông điệp tiếng Việt và Thử lại', (
      tester,
    ) async {
      final chat = FakeAiChat();
      await pumpApp(
        tester,
        backend: _thread(),
        extra: [aiChatRepositoryProvider.overrideWithValue(chat)],
        location: '/tro-giang/c-1',
      );
      chat.failWith = const AppException(
        status: 429,
        code: 'ai.quota_exceeded',
      );
      await _ask(tester, 'Hỏi');
      await pumpFrames(tester);
      expect(
        find.text('Bạn đã dùng hết lượt hôm nay. Lượt mới có lúc 00:00.'),
        findsOneWidget,
      );
      expect(find.text('Thử lại'), findsWidgets);
    });

    testApp('sự kiện moderated: nhãn "Nội dung đã được lọc"', (tester) async {
      final chat = FakeAiChat();
      await pumpApp(
        tester,
        backend: _thread(),
        extra: [aiChatRepositoryProvider.overrideWithValue(chat)],
        location: '/tro-giang/c-1',
      );
      await _ask(tester, 'Hỏi');
      chat
        ..emit(const AiTextChunk('xấu'))
        ..emit(const AiModeratedChunk('Mình không thể trả lời nội dung này.'));
      await chat.close();
      await pumpFrames(tester);
      expect(find.text('Nội dung đã được lọc'), findsOneWidget);
      expect(find.text('Mình không thể trả lời nội dung này.'), findsOneWidget);
    });

    testApp('AI tắt: banner, ô nhập và nút Gửi bị khoá', (tester) async {
      await pumpApp(
        tester,
        backend: _thread(status: aiStatusJson(available: false)),
        extra: [aiChatRepositoryProvider.overrideWithValue(FakeAiChat())],
        location: '/tro-giang/c-1',
      );
      expect(find.text('Trợ giảng đang tạm nghỉ'), findsWidgets);
      expect(tester.widget<TextField>(find.byType(TextField)).enabled, isFalse);
    });

    testApp('hết hạn mức ngày: ô nhập khoá kèm giờ đặt lại', (tester) async {
      await pumpApp(
        tester,
        backend: _thread(status: aiStatusJson(chatRemaining: 0)),
        extra: [aiChatRepositoryProvider.overrideWithValue(FakeAiChat())],
        location: '/tro-giang/c-1',
      );
      expect(
        find.text('Bạn đã dùng hết lượt hôm nay, lượt mới lúc 00:00.'),
        findsOneWidget,
      );
    });

    testApp('404 hội thoại của người khác ⇒ trạng thái không tìm thấy', (
      tester,
    ) async {
      final b = aiBackend()
        ..on(
          'GET /api/ai/conversations/zz/messages',
          (_) => problemBody(404, code: 'ai.conversation_not_found'),
        )
        ..on(
          'GET /api/ai/conversations/zz',
          (_) => problemBody(404, code: 'ai.conversation_not_found'),
        );
      await pumpApp(tester, backend: b, location: '/tro-giang/zz');
      expect(find.byType(TextField), findsNothing);
    });
  });

  group('Ghi âm', () {
    Future<(FakePermissionGateway, FakeVoiceRecorder)> open(
      WidgetTester tester, {
      required FakePermissionGateway gateway,
      Map<String, Object?>? status,
      TestBackend? backend,
    }) async {
      final recorder = FakeVoiceRecorder();
      await pumpApp(
        tester,
        backend: backend ?? _thread(status: status),
        extra: [
          aiChatRepositoryProvider.overrideWithValue(FakeAiChat()),
          permissionGatewayProvider.overrideWithValue(gateway),
          voiceRecorderProvider.overrideWithValue(recorder),
        ],
        location: '/tro-giang/c-1',
      );
      return (gateway, recorder);
    }

    testApp(
      'lần đầu: lý do, cho phép, ghi, Xong, chữ điền vào ô và không tự gửi',
      (tester) async {
        final b = _thread()
          ..on(
            'POST /api/ai/transcriptions',
            (_) => jsonBody({
              'text': 'Đạo hàm của x bình phương',
              'durationMs': 2100,
            }),
          );
        final chat = FakeAiChat();
        final gateway = FakePermissionGateway(
          microphoneAfterRequest: PermissionResult.granted,
        );
        await pumpApp(
          tester,
          backend: b,
          extra: [
            aiChatRepositoryProvider.overrideWithValue(chat),
            permissionGatewayProvider.overrideWithValue(gateway),
            voiceRecorderProvider.overrideWithValue(FakeVoiceRecorder()),
          ],
          location: '/tro-giang/c-1',
        );
        await tester.tap(find.byTooltip('Hỏi bằng giọng nói'));
        await pumpFrames(tester);
        expect(find.text('Cho phép dùng micro?'), findsOneWidget);
        expect(gateway.requests, 0);

        await tester.tap(find.text('Cho phép'));
        await pumpFrames(tester);
        expect(gateway.requests, 1);
        expect(find.text('Đang ghi âm'), findsOneWidget);
        expect(find.text('00:00 / 01:00'), findsOneWidget);

        await tester.tap(find.text('Xong'));
        await pumpFrames(tester, 10);

        expect(find.text('Đang ghi âm'), findsNothing);
        expect(
          tester.widget<TextField>(find.byType(TextField)).controller!.text,
          'Đạo hàm của x bình phương',
        );
        expect(chat.calls, isEmpty);
        final upload = b.api.requests.singleWhere(
          (r) => r.path == '/api/ai/transcriptions',
        );
        expect(upload.data, isA<FormData>());
      },
    );

    testApp('từ chối vĩnh viễn: hướng dẫn mở cài đặt', (tester) async {
      final (gateway, _) = await open(
        tester,
        gateway: FakePermissionGateway(
          microphone: PermissionResult.permanentlyDenied,
        ),
      );
      await tester.tap(find.byTooltip('Hỏi bằng giọng nói'));
      await pumpFrames(tester);
      expect(
        find.text('Quyền micro đã bị chặn. Mở cài đặt để bật lại.'),
        findsOneWidget,
      );
      await tester.tap(find.text('Mở cài đặt'));
      await pumpFrames(tester, 2);
      expect(gateway.settingsOpened, 1);
    });

    testApp('từ chối khi hệ thống hỏi: báo vẫn gõ được', (tester) async {
      await open(
        tester,
        gateway: FakePermissionGateway(
          microphoneAfterRequest: PermissionResult.denied,
        ),
      );
      await tester.tap(find.byTooltip('Hỏi bằng giọng nói'));
      await pumpFrames(tester);
      await tester.tap(find.text('Cho phép'));
      await pumpFrames(tester);
      expect(
        find.text('Chưa có quyền dùng micro. Bạn vẫn có thể gõ câu hỏi.'),
        findsOneWidget,
      );
    });

    testApp('Huỷ khi đang ghi ⇒ bỏ bản ghi', (tester) async {
      final (_, recorder) = await open(
        tester,
        gateway: FakePermissionGateway(microphone: PermissionResult.granted),
      );
      await tester.tap(find.byTooltip('Hỏi bằng giọng nói'));
      await pumpFrames(tester);
      expect(find.text('Đang ghi âm'), findsOneWidget);
      expect(recorder.started, isTrue);
      await tester.tap(find.text('Huỷ'));
      await pumpFrames(tester);
      expect(recorder.cancelled, isTrue);
      expect(find.text('Đang ghi âm'), findsNothing);
    });

    testApp('server chưa có Whisper: nút micro khoá kèm lý do', (tester) async {
      await open(
        tester,
        gateway: FakePermissionGateway(),
        status: aiStatusJson(speech: false),
      );
      expect(
        find.byTooltip('Chuyển giọng nói thành chữ chưa sẵn sàng'),
        findsOneWidget,
      );
    });
  });

  group('Tài liệu', () {
    TestBackend docs({List<Map<String, Object?>>? list}) => aiBackend()
      ..on(
        'GET /api/ai/documents',
        (_) => jsonBody(
          pageJson(
            list ??
                [
                  aiDocumentJson(),
                  aiDocumentJson(
                    id: 'd-2',
                    title: 'ghi-chu.docx',
                    status: 'Processing',
                  ),
                  aiDocumentJson(
                    id: 'd-3',
                    title: 'scan.pdf',
                    status: 'Failed',
                    errorCode: 'ai.document_no_text',
                  ),
                ],
          ),
        ),
      );

    testApp('hiện trạng thái sẵn sàng / đang xử lý / lỗi kèm lý do', (
      tester,
    ) async {
      await pumpApp(tester, backend: docs(), location: '/tro-giang/tai-lieu');
      expect(find.text('Sẵn sàng'), findsOneWidget);
      expect(find.text('Đang xử lý'), findsOneWidget);
      expect(find.text('Lỗi'), findsOneWidget);
      expect(find.text('6 trang · 14 đoạn'), findsOneWidget);
      expect(
        find.text('Không đọc được chữ trong tài liệu (có thể là ảnh quét).'),
        findsOneWidget,
      );
    });

    testApp('rỗng', (tester) async {
      await pumpApp(
        tester,
        backend: docs(list: const []),
        location: '/tro-giang/tai-lieu',
      );
      expect(find.text('Chưa có tài liệu'), findsOneWidget);
    });

    testApp('tải lên: chọn tệp ⇒ POST multipart ⇒ tải lại danh sách', (
      tester,
    ) async {
      final b = docs()
        ..on(
          'POST /api/ai/documents',
          (_) => jsonBody(
            aiDocumentJson(id: 'd-9', status: 'Pending'),
            status: 202,
          ),
        );
      final picker = FakeDocumentPicker(
        PickedDocument(name: 'bai.pdf', bytes: Uint8List.fromList([1, 2, 3])),
      );
      await pumpApp(
        tester,
        backend: b,
        extra: [documentPickerProvider.overrideWithValue(picker)],
        location: '/tro-giang/tai-lieu',
      );
      final before = b.api.count('/api/ai/documents');
      await tester.tap(find.text('Tải tài liệu lên'));
      await tester.pumpAndSettle();
      expect(picker.picks, 1);
      expect(
        b.api.requests.where(
          (r) => r.method == 'POST' && r.path == '/api/ai/documents',
        ),
        hasLength(1),
      );
      expect(b.api.count('/api/ai/documents'), greaterThan(before + 1));
      expect(find.text('Đã tải lên, đang xử lý.'), findsOneWidget);
    });

    testApp('người dùng huỷ trình chọn ⇒ không gọi API', (tester) async {
      final b = docs();
      await pumpApp(
        tester,
        backend: b,
        extra: [
          documentPickerProvider.overrideWithValue(FakeDocumentPicker(null)),
        ],
        location: '/tro-giang/tai-lieu',
      );
      await tester.tap(find.text('Tải tài liệu lên'));
      await tester.pumpAndSettle();
      expect(b.api.requests.any((r) => r.method == 'POST'), isFalse);
    });

    testApp('xoá tài liệu có xác nhận', (tester) async {
      final b = docs(
        list: [aiDocumentJson()],
      )..on('DELETE /api/ai/documents/d-1', (_) => jsonBody(null, status: 204));
      await pumpApp(tester, backend: b, location: '/tro-giang/tai-lieu');
      await tester.tap(find.byTooltip('Xoá'));
      await tester.pumpAndSettle();
      expect(find.text('Xoá tài liệu này?'), findsOneWidget);
      await tester.tap(find.widgetWithText(FilledButton, 'Xoá'));
      await tester.pumpAndSettle();
      expect(b.api.requests.any((r) => r.method == 'DELETE'), isTrue);
      expect(find.text('dao-ham-co-ban.pdf'), findsNothing);
    });
  });

  group('Ôn tập', () {
    TestBackend study() => aiBackend()
      ..on(
        'GET /api/ai/study-items',
        (_) => jsonBody(
          pageJson([
            {
              'id': 'q-1',
              'kind': 'Quiz',
              'title': 'Đạo hàm: 2 câu',
              'sharedWithBooking': false,
              'isMine': true,
              'itemCount': 2,
              'createdAt': '2026-11-09T10:00:00Z',
            },
            {
              'id': 'f-1',
              'kind': 'Flashcards',
              'title': 'Thẻ: Đạo hàm',
              'sharedWithBooking': false,
              'isMine': true,
              'itemCount': 2,
              'createdAt': '2026-11-09T10:00:00Z',
            },
          ]),
        ),
      )
      ..on('GET /api/ai/study-items/q-1', (_) => jsonBody(quizJson()))
      ..on('GET /api/ai/study-items/f-1', (_) => jsonBody(flashcardsJson()))
      ..on('GET /api/ai/documents', (_) => jsonBody(pageJson(const [])));

    testApp('danh sách: loại và số mục', (tester) async {
      await pumpApp(tester, backend: study(), location: '/tro-giang/on-tap');
      expect(find.text('Trắc nghiệm · 2 mục'), findsOneWidget);
      expect(find.text('Thẻ ghi nhớ · 2 mục'), findsOneWidget);
    });

    testApp('làm quiz: từng câu, nộp bài, chấm ở server, đúng/sai bằng chữ', (
      tester,
    ) async {
      final b = study()
        ..on(
          'POST /api/ai/study-items/q-1/quiz-attempts',
          (_) => jsonBody({
            'id': 'a-1',
            'studyItemId': 'q-1',
            'score': 1,
            'total': 2,
            'answers': [1, 3],
            'createdAt': '2026-11-09T10:05:00Z',
            'results': [
              {
                'chosen': 1,
                'correctIndex': 1,
                'correct': true,
                'explanation': 'Áp dụng quy tắc luỹ thừa.',
              },
              {
                'chosen': 3,
                'correctIndex': 0,
                'correct': false,
                'explanation': 'Hằng số không đổi.',
              },
            ],
          }),
        );
      await pumpApp(tester, backend: b, location: '/tro-giang/on-tap/q-1');
      expect(find.text('Câu 1/2'), findsOneWidget);
      await tester.tap(find.text('2x'));
      await tester.pump();
      await tester.tap(find.text('Câu tiếp'));
      await tester.pumpAndSettle();
      expect(find.text('Câu 2/2'), findsOneWidget);
      await tester.tap(find.text('C').last);
      await tester.pump();
      await tester.tap(find.text('Nộp bài'));
      await tester.pumpAndSettle();

      expect(
        b.api.requests
            .singleWhere((r) => r.path.endsWith('/quiz-attempts'))
            .data,
        {
          'answers': [1, 3],
        },
      );
      expect(find.text('Đúng 1/2 câu'), findsOneWidget);
      expect(find.text('Đúng'), findsOneWidget);
      expect(find.text('Sai'), findsOneWidget);
      expect(find.text('Đáp án đúng: 0'), findsOneWidget);
      expect(find.text('Làm lại'), findsOneWidget);
    });

    testApp('flashcard: chạm để lật, Đã nhớ/Chưa nhớ, tổng kết', (
      tester,
    ) async {
      await pumpApp(
        tester,
        backend: study(),
        location: '/tro-giang/on-tap/f-1',
      );
      expect(find.text('Thẻ 1/2'), findsOneWidget);
      expect(find.text('Đạo hàm là gì?'), findsOneWidget);
      await tester.tap(find.text('Đạo hàm là gì?'));
      await tester.pumpAndSettle();
      expect(find.text('Tốc độ biến thiên tức thời.'), findsOneWidget);

      await tester.tap(find.text('Đã nhớ'));
      await tester.pumpAndSettle();
      expect(find.text('Thẻ 2/2'), findsOneWidget);
      await tester.tap(find.text('Chưa nhớ'));
      await tester.pumpAndSettle();
      expect(find.text('Đã xem hết bộ thẻ: nhớ 1/2'), findsOneWidget);
    });

    testApp('tạo bài ôn tập từ chủ đề (sheet có tiến trình) ⇒ mở nội dung', (
      tester,
    ) async {
      final b = study()
        ..on('POST /api/ai/quizzes', (_) => jsonBody(quizJson(), status: 201));
      await pumpApp(tester, backend: b, location: '/tro-giang/on-tap');
      await tester.tap(find.widgetWithText(FilledButton, 'Tạo bài ôn tập'));
      await tester.pumpAndSettle();
      // Chưa nhập gì ⇒ nhắc cần nguồn.
      await tester.tap(find.widgetWithText(FilledButton, 'Tạo'));
      await tester.pump();
      expect(find.text('Chọn tài liệu hoặc nhập chủ đề.'), findsOneWidget);

      await tester.enterText(find.byType(TextField).last, 'đạo hàm hàm hợp');
      await tester.tap(find.widgetWithText(FilledButton, 'Tạo'));
      await tester.pumpAndSettle();

      final req = b.api.requests.singleWhere(
        (r) => r.path == '/api/ai/quizzes',
      );
      expect((req.data as Map)['topic'], 'đạo hàm hàm hợp');
      expect(find.text('Câu 1/2'), findsOneWidget);
    });
  });

  group('Gợi ý gia sư', () {
    Map<String, Object?> result() => {
      'filters': {
        'subject': 'Toán',
        'gradeLevel': 'THPT',
        'mode': 'Online',
        'maxHourlyRate': 200000,
      },
      'items': [
        {
          'tutor': tutorSummaryJson(),
          'matchReasons': ['Dạy Toán cấp THPT', 'Dạy được trực tuyến'],
        },
      ],
    };

    testApp('mô tả nhu cầu ⇒ bộ lọc đã áp dụng + thẻ gia sư + "Phù hợp vì"', (
      tester,
    ) async {
      final b = aiBackend()
        ..on('POST /api/ai/tutor-recommendations', (_) => jsonBody(result()));
      await pumpApp(tester, backend: b, location: '/tim-gia-su/goi-y');
      await tester.enterText(
        find.byType(TextField),
        'Cần gia sư Toán 11 online',
      );
      await tester.pump();
      await tester.tap(find.text('Tìm gia sư'));
      await tester.pumpAndSettle();

      expect(
        (b.api.requests
                .singleWhere((r) => r.path.endsWith('recommendations'))
                .data
            as Map)['need'],
        'Cần gia sư Toán 11 online',
      );
      expect(find.text('Bộ lọc đã áp dụng'), findsOneWidget);
      expect(find.widgetWithText(Chip, 'Toán'), findsOneWidget);
      expect(find.text('Nguyễn Thị Hoa'), findsOneWidget);
      expect(find.text('Phù hợp vì'), findsOneWidget);
      expect(find.text('• Dạy Toán cấp THPT'), findsOneWidget);
    });

    testApp('503: báo lỗi và đề nghị dùng bộ lọc thường', (tester) async {
      final b = aiBackend()
        ..on(
          'POST /api/ai/tutor-recommendations',
          (_) => problemBody(503, code: 'ai.unavailable'),
        );
      await pumpApp(tester, backend: b, location: '/tim-gia-su/goi-y');
      await tester.enterText(find.byType(TextField), 'Cần gia sư');
      await tester.pump();
      await tester.tap(find.text('Tìm gia sư'));
      await tester.pumpAndSettle();
      expect(find.text('Dùng bộ lọc thường'), findsOneWidget);
    });

    testApp('không có kết quả ⇒ trạng thái rỗng', (tester) async {
      final b = aiBackend()
        ..on(
          'POST /api/ai/tutor-recommendations',
          (_) =>
              jsonBody({'filters': <String, Object?>{}, 'items': <Object?>[]}),
        );
      await pumpApp(tester, backend: b, location: '/tim-gia-su/goi-y');
      await tester.enterText(find.byType(TextField), 'Cần gia sư');
      await tester.pump();
      await tester.tap(find.text('Tìm gia sư'));
      await tester.pumpAndSettle();
      expect(
        find.text(
          'Chưa có gia sư khớp mô tả. Hãy thử mô tả khác hoặc dùng bộ lọc.',
        ),
        findsOneWidget,
      );
    });
  });

  group('Chi tiết lịch', () {
    testApp(
      '"Hỏi trợ giảng về buổi này" tạo hội thoại gắn bookingId rồi mở thread',
      (tester) async {
        final b = _thread()
          ..on(
            'GET /api/bookings/b-1',
            (_) => jsonBody(bookingJson(status: 'Confirmed')),
          )
          ..on(
            'GET /api/wallet',
            (_) => jsonBody({
              'available': 0.0,
              'escrow': 0.0,
              'withdrawalHold': 0.0,
            }),
          )
          ..on(
            'POST /api/ai/conversations',
            (_) => jsonBody(aiConversationJson(bookingId: 'b-1')),
          );
        await pumpApp(
          tester,
          backend: b,
          extra: [aiChatRepositoryProvider.overrideWithValue(FakeAiChat())],
          location: '/bookings/b-1',
        );
        await tester.ensureVisible(find.text('Hỏi trợ giảng về buổi này'));
        await tester.tap(find.text('Hỏi trợ giảng về buổi này'));
        await tester.pumpAndSettle();
        final post = b.api.requests.singleWhere(
          (r) => r.method == 'POST' && r.path == '/api/ai/conversations',
        );
        expect((post.data as Map)['bookingId'], 'b-1');
        expect(find.text('Hãy đặt câu hỏi đầu tiên'), findsOneWidget);
      },
    );
  });
}
