import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/ai/application/ai_thread_controller.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';

import '../../support/fake_ai.dart';
import '../../support/fake_http.dart';
import '../../support/test_backend.dart';

const _id = 'c-1';
const _wait = Duration(milliseconds: 120);

class _Env {
  new(this.container, this.chat);

  final ProviderContainer container;
  final FakeAiChat chat;

  AiThreadController get notifier =>
      container.read(aiThreadProvider(_id).notifier);

  ThreadState get state => container.read(aiThreadProvider(_id)).requireValue;

  ThreadEntry get answer =>
      state.entries.lastWhere((e) => e.kind == EntryKind.answer);

  void sendNoWait(String text, {AiMode mode = AiMode.hint}) {
    // Cố ý không chờ: lượt đang chạy do FakeAiChat điều khiển.
    // ignore: discarded_futures
    notifier.send(text, mode: mode);
  }
}

Future<_Env> _env({List<Map<String, Object?>>? history}) async {
  final backend = TestBackend()
    ..on(
      'GET /api/ai/conversations/$_id/messages',
      (_) => jsonBody({
        // Server trả mới nhất trước.
        'items': history ?? <Object?>[],
        'nextBefore': null,
      }),
    )
    ..on('GET /api/ai/status', (_) => jsonBody(aiStatusJson()));
  final chat = FakeAiChat();
  final container = ProviderContainer(
    retry: (_, _) => null,
    overrides: [
      ...backend.overrides,
      aiChatRepositoryProvider.overrideWithValue(chat),
    ],
  );
  addTearDown(container.dispose);
  container.listen(aiThreadProvider(_id), (_, _) {});
  await container.read(aiThreadProvider(_id).future);
  return _Env(container, chat);
}

void main() {
  _conflictTests();
  test(
    'tải lịch sử: đảo về thứ tự thời gian, ánh xạ trạng thái và trích dẫn',
    () async {
      final env = await _env(
        history: [
          aiMessageJson(
            id: 'm2',
            role: 'Assistant',
            content: 'Thử từ định nghĩa [1]',
            status: 'Cancelled',
            citations: [
              {
                'index': 1,
                'documentId': 'd-1',
                'chunkId': 'k-1',
                'title': 'a.pdf',
                'page': 3,
              },
            ],
          ),
          aiMessageJson(id: 'm1', role: 'User', content: 'Đạo hàm x^2?'),
        ],
      );
      final e = env.state.entries;
      expect(e.map((x) => x.kind), [EntryKind.question, EntryKind.answer]);
      expect(e.last.status, EntryStatus.stopped);
      expect(e.last.citations.single.page, 3);
    },
  );

  test(
    'delta được gộp theo khung thời gian, không cập nhật từng token',
    () async {
      final env = await _env();
      final send = env.notifier.send('Đạo hàm?', mode: AiMode.explain);
      await Future<void>.delayed(Duration.zero);
      expect(env.chat.calls.single.mode, AiMode.explain);

      env.chat.emitAll(['Thử ', 'từ ', 'định ', 'nghĩa'], done: false);
      await Future<void>.delayed(Duration.zero);
      // Chưa tới nhịp gộp: chưa có chữ nào trong state.
      expect(env.answer.text, isEmpty);
      expect(env.answer.status, EntryStatus.streaming);
      await Future<void>.delayed(_wait);
      expect(env.answer.text, 'Thử từ định nghĩa');

      env.chat.emit(const AiDoneChunk());
      await env.chat.close();
      await send;
      expect(env.answer.status, EntryStatus.done);
      expect(env.state.streaming, isFalse);
    },
  );

  test('meta/citations được giữ cùng khối trả lời', () async {
    final env = await _env();
    final send = env.notifier.send('x', mode: AiMode.hint);
    await Future<void>.delayed(Duration.zero);
    env.chat
      ..emit(const AiMetaChunk(mode: AiMode.hint, grounded: true))
      ..emit(
        const AiCitationChunk([
          AiCitation(
            index: 1,
            documentId: 'd',
            chunkId: 'k',
            title: 'a.pdf',
            page: 2,
          ),
        ]),
      )
      ..emit(const AiTextChunk('Xem [1]'))
      ..emit(const AiDoneChunk(citationsUsed: [1]));
    await env.chat.close();
    await send;
    expect(env.answer.citations.single.title, 'a.pdf');
    expect(env.answer.text, 'Xem [1]');
  });

  test(
    'Dừng => CancelToken.cancel, giữ phần đã nhận, đánh dấu đã dừng',
    () async {
      final env = await _env();
      env.sendNoWait('x');
      await Future<void>.delayed(Duration.zero);
      env.chat.emit(const AiTextChunk('Một phần'));
      await Future<void>.delayed(_wait);

      env.notifier.stop();

      expect(env.chat.cancelled, isTrue);
      expect(env.answer.status, EntryStatus.stopped);
      expect(env.answer.text, 'Một phần');
      expect(env.state.streaming, isFalse);
    },
  );

  test('rời màn (provider dispose) => huỷ yêu cầu', () async {
    final env = await _env();
    env.sendNoWait('x');
    await Future<void>.delayed(Duration.zero);
    expect(env.chat.cancelled, isFalse);

    env.container.dispose();

    expect(env.chat.cancelled, isTrue);
  });

  test('không gửi chồng khi đang có lượt chạy', () async {
    final env = await _env();
    env.sendNoWait('một');
    await Future<void>.delayed(Duration.zero);
    env.sendNoWait('hai');
    await Future<void>.delayed(Duration.zero);
    expect(env.chat.calls, hasLength(1));
  });

  test('sự kiện error giữa chừng => timedOut kèm mã', () async {
    final env = await _env();
    final send = env.notifier.send('x', mode: AiMode.hint);
    await Future<void>.delayed(Duration.zero);
    env.chat
      ..emit(const AiTextChunk('dở'))
      ..emit(const AiErrorChunk('ai.timeout'));
    await env.chat.close();
    await send;
    expect(env.answer.status, EntryStatus.timedOut);
    expect(env.answer.error, 'ai.timeout');
    expect(env.answer.text, 'dở');
  });

  test('moderated thay phần đã hiện bằng câu thay thế', () async {
    final env = await _env();
    final send = env.notifier.send('x', mode: AiMode.hint);
    await Future<void>.delayed(Duration.zero);
    env.chat
      ..emit(const AiTextChunk('nội dung xấu'))
      ..emit(const AiModeratedChunk('Mình không thể trả lời nội dung này.'));
    await env.chat.close();
    await send;
    expect(env.answer.status, EntryStatus.moderated);
    expect(env.answer.text, 'Mình không thể trả lời nội dung này.');
  });

  test('lỗi 429 trước khi mở luồng => khối failed; retry hỏi lại', () async {
    final env = await _env();
    env.chat.failWith = const AppException(
      status: 429,
      code: 'ai.quota_exceeded',
    );
    await env.notifier.send('x', mode: AiMode.hint);
    expect(env.answer.status, EntryStatus.failed);
    expect((env.answer.error! as AppException).code, 'ai.quota_exceeded');

    env.chat.failWith = null;
    final retry = env.notifier.retry();
    await Future<void>.delayed(Duration.zero);
    expect(env.chat.calls, hasLength(2));
    expect(env.chat.calls.last.question, 'x');
    env.chat.emit(const AiDoneChunk());
    await env.chat.close();
    await retry;
  });

  test(
    'luồng đóng mà không có sự kiện kết thúc => failed ai.unavailable',
    () async {
      final env = await _env();
      final send = env.notifier.send('x', mode: AiMode.hint);
      await Future<void>.delayed(Duration.zero);
      await env.chat.close();
      await send;
      expect(env.answer.status, EntryStatus.failed);
      expect(env.answer.error, 'ai.unavailable');
    },
  );
}

AppException _conflict() => const AppException(
  status: 409,
  code: 'ai.generation_in_progress',
);

void _conflictTests() {
  group('409 sau khi Dừng', () {
    test('thử lại đúng 1 lần sau ~500ms rồi chạy bình thường', () async {
      final env = await _env();
      env.chat.failuresOnce.add(_conflict());
      final send = env.notifier.send('x', mode: AiMode.hint);
      await Future<void>.delayed(Duration.zero);
      expect(env.chat.calls, hasLength(1));
      // Chưa báo lỗi trong lúc chờ thử lại.
      expect(env.answer.status, EntryStatus.streaming);

      await Future<void>.delayed(
        conflictRetryDelay + const Duration(milliseconds: 100),
      );
      expect(env.chat.calls, hasLength(2));
      env.chat.emitAll(['ok']);
      await env.chat.close();
      await send;
      expect(env.answer.status, EntryStatus.done);
      expect(env.answer.text, 'ok');
    });

    test('409 lần hai => báo lỗi, không thử thêm', () async {
      final env = await _env();
      env.chat.failuresOnce.addAll([_conflict(), _conflict()]);
      await env.notifier.send('x', mode: AiMode.hint);
      expect(env.chat.calls, hasLength(2));
      expect(env.answer.status, EntryStatus.failed);
    });
  });

  test('sau Dừng, lịch sử được tải lại từ server (id thật, đã dừng)', () async {
    final history = <Map<String, Object?>>[];
    final env = await _env(history: history);
    env.sendNoWait('Đạo hàm?');
    await Future<void>.delayed(Duration.zero);
    env.chat.emit(const AiTextChunk('Một phần'));
    await Future<void>.delayed(_wait);
    env.notifier.stop();
    expect(env.answer.key, startsWith('local-'));

    history
      ..add(
        aiMessageJson(
          id: 'm2',
          role: 'Assistant',
          content: 'Một phần',
          status: 'Cancelled',
        ),
      )
      ..add(aiMessageJson(id: 'm1', role: 'User', content: 'Đạo hàm?'));
    await Future<void>.delayed(
      stopRefetchDelay + const Duration(milliseconds: 200),
    );

    expect(env.state.entries.map((e) => e.key), ['m1', 'm2']);
    expect(env.answer.status, EntryStatus.stopped);
    expect(env.answer.text, 'Một phần');
  });
}
