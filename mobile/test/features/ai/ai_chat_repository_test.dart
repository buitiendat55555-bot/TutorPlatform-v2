import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';

import '../../support/fake_http.dart';
import '../../support/test_backend.dart';

ResponseBody _sse(String body, {int status = 200}) => ResponseBody(
  Stream.value(Uint8List.fromList(utf8.encode(body))),
  status,
  headers: {
    Headers.contentTypeHeader: ['text/event-stream; charset=utf-8'],
  },
);

ProviderContainer _container(TestBackend b) {
  final c = ProviderContainer(retry: (_, _) => null, overrides: b.overrides);
  addTearDown(c.dispose);
  return c;
}

TestBackend _backend() =>
    TestBackend(refreshToken: 'rt')
      ..refreshHandler = ((o) => jsonBody(authJson()));

void main() {
  test(
    'POST dạng stream: gắn Bearer qua AuthInterceptor, parse đủ chuỗi sự kiện',
    () async {
      final b = _backend()
        ..on(
          'POST /api/ai/conversations/c-1/messages',
          (_) => _sse(
            ': ping\n\n'
            'id: 1\nevent: meta\ndata: {"mode":"Hint","grounded":true}\n\n'
            'id: 2\nevent: citations\ndata: {"items":[]}\n\n'
            'id: 3\nevent: delta\ndata: {"text":"Thử"}\n\n'
            'id: 4\nevent: delta\ndata: {"text":" từ định nghĩa"}\n\n'
            'id: 5\nevent: done\n'
            'data: {"finishReason":"stop","citationsUsed":[]}\n\n',
          ),
        );
      final repo = _container(b).read(aiChatRepositoryProvider);

      final chunks = await repo
          .ask(
            conversationId: 'c-1',
            question: 'Đạo hàm x^2?',
            mode: AiMode.hint,
            documentIds: const ['d-1'],
          )
          .toList();

      expect(chunks.map((c) => c.runtimeType), [
        AiMetaChunk,
        AiCitationChunk,
        AiTextChunk,
        AiTextChunk,
        AiDoneChunk,
      ]);
      final req = b.api.requests.single;
      expect(req.responseType, ResponseType.stream);
      expect(req.headers['Authorization'], startsWith('Bearer '));
      expect(req.data, {
        'content': 'Đạo hàm x^2?',
        'mode': 'Hint',
        'documentIds': ['d-1'],
      });
      await pumpEventQueue();
    },
  );

  test(
    '429 trước khi mở luồng ⇒ AppException có code và Retry-After',
    () async {
      final b = _backend()
        ..on(
          'POST /api/ai/conversations/c-1/messages',
          (_) => ResponseBody.fromString(
            jsonEncode({'status': 429, 'code': 'ai.quota_exceeded'}),
            429,
            headers: {
              Headers.contentTypeHeader: ['application/problem+json'],
              'retry-after': ['3600'],
            },
          ),
        );
      final repo = _container(b).read(aiChatRepositoryProvider);
      await expectLater(
        repo
            .ask(conversationId: 'c-1', question: 'x', mode: AiMode.hint)
            .toList(),
        throwsA(
          isA<AppException>()
              .having((e) => e.status, 'status', 429)
              .having((e) => e.code, 'code', 'ai.quota_exceeded')
              .having(
                (e) => e.retryAfter,
                'retryAfter',
                const Duration(hours: 1),
              ),
        ),
      );
      await pumpEventQueue();
    },
  );

  test('CancelToken.cancel ⇒ luồng kết thúc bằng lỗi huỷ', () async {
    final hang = Completer<ResponseBody>();
    final b = _backend()
      ..on('POST /api/ai/conversations/c-1/messages', (_) => hang.future);
    final repo = _container(b).read(aiChatRepositoryProvider);
    final token = CancelToken();
    final future = repo
        .ask(
          conversationId: 'c-1',
          question: 'x',
          mode: AiMode.hint,
          cancelToken: token,
        )
        .toList();
    await Future<void>.delayed(const Duration(milliseconds: 20));
    token.cancel('left');
    await expectLater(
      future,
      throwsA(
        isA<AppException>().having((e) => e.status, 'status', anyOf(0, -1)),
      ),
    );
  });
}
