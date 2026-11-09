@Tags(['contract'])
library;

import 'dart:io';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/config/env.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_conversation.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/auth/data/dto/auth_response.dart';

/// Contract test trợ giảng AI với **backend thật chạy `AI__Provider=Fake`**
/// (không cần Ollama):
///
///   AI__Provider=Fake dotnet run --project backend/src/TutorPlatform.Api
///   DEMO_PASSWORD=... flutter test --run-skipped --tags contract \
///     --dart-define=API_BASE_URL=http://localhost:5080 test/contract/ai_contract_test.dart
final String _studentEmail =
    Platform.environment['DEMO_STUDENT'] ??
    'minhanh.nguyen@demo.tutorplatform.local';

void main() {
  setUpAll(() => HttpOverrides.global = null);

  late Dio dio;
  late AiApi api;
  late DioAiChatRepository chat;

  setUp(() async {
    dio = Dio(BaseOptions(baseUrl: apiBaseUrl));
    final password = Platform.environment['DEMO_PASSWORD'];
    expect(password, isNotNull, reason: 'Đặt biến môi trường DEMO_PASSWORD');
    final response = await dio.post<Object?>(
      '/api/auth/login',
      data: {'email': _studentEmail, 'password': password},
    );
    final auth = AuthResponse.fromJson(
      (response.data! as Map).cast<String, Object?>(),
    );
    dio.options.headers['Authorization'] = 'Bearer ${auth.accessToken}';
    api = AiApi(dio);
    chat = DioAiChatRepository(dio);
  });

  test('status parse đúng: local, hạn mức', () async {
    final s = await api.status();
    expect(s.local, isTrue);
    expect(s.quota.chatLimit, greaterThan(0));
    expect(s.quota.resetsAt, isNotNull);
  });

  test(
    'tạo hội thoại -> SSE parse được (meta, delta, done) -> lịch sử -> xoá',
    () async {
      final status = await api.status();
      if (!status.available) {
        markTestSkipped(
          'AI không sẵn sàng (cần AI__Provider=Fake hoặc Ollama)',
        );
        return;
      }
      final conversation = await api.createConversation(title: 'Contract test');
      addTearDown(() => api.deleteConversation(conversation.id));

      final chunks = await chat
          .ask(
            conversationId: conversation.id,
            question: 'Đạo hàm của x^2 là gì?',
            mode: AiMode.hint,
          )
          .toList();

      expect(chunks.first, isA<AiMetaChunk>());
      expect(chunks.whereType<AiTextChunk>(), isNotEmpty);
      expect(chunks.last, isA<AiDoneChunk>());
      final reply = chunks.whereType<AiTextChunk>().map((c) => c.text).join();
      expect(reply, isNotEmpty);

      final page = await api.messages(conversation.id);
      expect(page.items.map((m) => m.role), contains(AiMessageRole.assistant));
      expect(page.items.map((m) => m.role), contains(AiMessageRole.user));
      final saved = page.items.firstWhere(
        (m) => m.role == AiMessageRole.assistant,
      );
      expect(saved.status, AiMessageStatus.completed);
      expect(saved.content, reply);
    },
  );

  test(
    'câu hỏi vi phạm bộ lọc / hội thoại lạ => ProblemDetails có code',
    () async {
      await expectLater(
        chat
            .ask(
              conversationId: '00000000-0000-0000-0000-000000000000',
              question: 'xin chào',
              mode: AiMode.hint,
            )
            .toList(),
        throwsA(
          isA<AppException>()
              .having((e) => e.status, 'status', 404)
              .having((e) => e.code, 'code', 'ai.conversation_not_found'),
        ),
      );
    },
  );

  test('danh sách hội thoại và tài liệu parse đúng', () async {
    final conversations = await api.conversations(page: 1, pageSize: 5);
    expect(conversations.pageSize, 5);
    final docs = await api.documents(page: 1, pageSize: 5);
    expect(docs.pageSize, 5);
    final items = await api.studyItems(page: 1, pageSize: 5);
    expect(items.pageSize, 5);
  });

  test('chưa đăng nhập => 401', () async {
    final anonymous = DioAiChatRepository(
      Dio(BaseOptions(baseUrl: apiBaseUrl)),
    );
    await expectLater(
      anonymous
          .ask(conversationId: 'x', question: 'a', mode: AiMode.hint)
          .toList(),
      throwsA(isA<AppException>().having((e) => e.status, 'status', 401)),
    );
  });
}
