import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/data/sse_parser.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';

Stream<List<int>> _chunks(List<List<int>> parts) => Stream.fromIterable(parts);

Future<List<SseEvent>> _parse(List<List<int>> parts) =>
    parseSse(_chunks(parts)).toList();

void main() {
  test('tách sự kiện đủ id/event/data', () async {
    final events = await _parse([
      utf8.encode('id: 1\nevent: delta\ndata: {"text":"Xin"}\n\n'),
    ]);
    expect(events, hasLength(1));
    expect(events.single.id, '1');
    expect(events.single.event, 'delta');
    expect(events.single.data, '{"text":"Xin"}');
  });

  test('dòng bị cắt giữa chừng giữa các gói mạng', () async {
    final all = utf8.encode(
      'event: delta\ndata: {"text":"a"}\n\nevent: done\ndata: {}\n\n',
    );
    for (var cut = 1; cut < all.length; cut++) {
      final events = await _parse([all.sublist(0, cut), all.sublist(cut)]);
      expect(events.map((e) => e.event), ['delta', 'done'], reason: 'cut=$cut');
    }
  });

  test('UTF-8 tiếng Việt bị cắt giữa ký tự', () async {
    final bytes = utf8.encode('event: delta\ndata: {"text":"Đạo hàm ạ"}\n\n');
    // Cắt từng byte một: mọi ký tự nhiều byte đều bị tách đôi.
    final events = await _parse([
      for (final b in bytes) [b],
    ]);
    expect(events.single.data, '{"text":"Đạo hàm ạ"}');
  });

  test('CRLF và CR đơn', () async {
    final crlf = await _parse([utf8.encode('event: delta\r\ndata: x\r\n\r\n')]);
    expect(crlf.single.data, 'x');
    final cr = await _parse([utf8.encode('event: delta\rdata: y\r\r')]);
    expect(cr.single.data, 'y');
  });

  test('bỏ comment ": ping"', () async {
    final events = await _parse([
      utf8.encode(': ping\n\n: ping\n\nevent: delta\ndata: z\n\n'),
    ]);
    expect(events, hasLength(1));
    expect(events.single.data, 'z');
  });

  test(
    'nhiều dòng data nối bằng xuống dòng, bỏ một khoảng trắng đầu',
    () async {
      final events = await _parse([utf8.encode('data: a\ndata:  b\n\n')]);
      expect(events.single.event, 'message');
      expect(events.single.data, 'a\n b');
    },
  );

  test('sự kiện cuối chưa có dòng trống kết thúc bị bỏ', () async {
    final events = await _parse([utf8.encode('event: delta\ndata: x\n')]);
    expect(events, isEmpty);
  });

  group('parseAiEvent', () {
    AiChunk? parse(String event, Object data) =>
        parseAiEvent(SseEvent(event: event, data: jsonEncode(data)));

    test('meta, citations, delta, done, error, moderated', () {
      final meta =
          parse('meta', {
                'conversationId': 'c',
                'mode': 'Explain',
                'grounded': true,
              })!
              as AiMetaChunk;
      expect(meta.mode, AiMode.explain);
      expect(meta.grounded, isTrue);

      final cites =
          parse('citations', {
                'items': [
                  {
                    'index': 1,
                    'documentId': 'd',
                    'chunkId': 'k',
                    'title': 'a.pdf',
                    'page': 3,
                    'snippet': 'đoạn',
                  },
                ],
              })!
              as AiCitationChunk;
      expect(cites.items.single.page, 3);
      expect(cites.items.single.snippet, 'đoạn');

      expect((parse('delta', {'text': 'Xin'})! as AiTextChunk).text, 'Xin');

      final done =
          parse('done', {
                'finishReason': 'length',
                'citationsUsed': [1, 3],
                'ttftMs': 900,
              })!
              as AiDoneChunk;
      expect(done.citationsUsed, [1, 3]);
      expect(done.finishReason, 'length');

      expect(
        (parse('error', {'code': 'ai.timeout'})! as AiErrorChunk).code,
        'ai.timeout',
      );
      expect(
        (parse('moderated', {'replacement': 'Đã lọc'})! as AiModeratedChunk)
            .replacement,
        'Đã lọc',
      );
    });

    test('sự kiện lạ hoặc JSON hỏng bị bỏ qua', () {
      expect(parse('khac', {'a': 1}), isNull);
      expect(
        parseAiEvent(const SseEvent(event: 'delta', data: '{hong')),
        isNull,
      );
    });
  });
}
