import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/ai/domain/document_view.dart';

import '../../support/fake_ai.dart';
import '../../support/fake_http.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

Map<String, Object?> _chunk(
  String id, {
  int ordinal = 0,
  int? page,
  String content = 'Nội dung',
  String doc = 'd-1',
}) => {
  'id': id,
  'documentId': doc,
  'documentTitle': 'tai-lieu',
  'ordinal': ordinal,
  'page': page,
  'section': null,
  'content': content,
};

ResponseBody _text(String s) => ResponseBody.fromString(
  s,
  200,
  headers: {
    Headers.contentTypeHeader: ['text/plain; charset=utf-8'],
  },
);

Map<String, Object?> _note({String status = 'Ready'}) => {
  ...aiDocumentJson(id: 'd-n', title: 'Ghi chú đạo hàm', status: status),
  'kind': 'Note',
};

final String _paragraphs = [
  for (var i = 0; i < 40; i++)
    if (i == 30)
      'Quy tắc chuỗi: đạo hàm của hàm hợp bằng tích các đạo hàm thành phần.'
    else
      'Đoạn số $i của ghi chú nói về giới hạn và đạo hàm cơ bản.',
].join('\n\n');

TestBackend _noteBackend() => aiBackend()
  ..on('GET /api/ai/documents/d-n', (_) => jsonBody(_note()))
  ..on('GET /api/ai/documents/d-n/file', (_) => _text(_paragraphs))
  ..on(
    'GET /api/ai/documents/d-n/chunks/k-30',
    (_) => jsonBody(
      _chunk(
        'k-30',
        doc: 'd-n',
        content:
            'Quy tắc chuỗi: đạo hàm của hàm hợp bằng tích các đạo hàm thành '
            'phần.',
      ),
    ),
  );

Future<void> _open(WidgetTester tester, TestBackend b, String path) =>
    pumpApp(tester, backend: b, location: path);

void main() {
  group('Logic dựng khối', () {
    test('splitParagraphs tách theo dòng trống và cắt đoạn quá dài', () {
      expect(splitParagraphs('a\n\n  \n\nb\r\n\r\nc'), ['a', 'b', 'c']);
      final long = List.filled(50, 'từ').join(' ');
      final parts = splitParagraphs(long, maxLen: 40);
      expect(parts.length, greaterThan(3));
      expect(parts.every((p) => p.length <= 40), isTrue);
      expect(parts.join(' '), long);
    });

    test('blocksFromText đánh dấu khối thuộc đoạn trích dẫn', () {
      final blocks = blocksFromText(
        'Mở đầu bài học về giới hạn.\n\nĐạo hàm là giới hạn của tỉ số.\n\n'
        'Kết luận chương một.',
        chunkContent: 'Đạo hàm  là giới hạn\nCủa tỉ số.',
      );
      expect(blocks.map((b) => b.cited), [false, true, false]);
    });

    test(
      'searchMatches đếm từng lần xuất hiện, không phân biệt hoa thường',
      () {
        const blocks = [
          ViewerBlock(text: 'Đạo hàm và đạo hàm'),
          ViewerBlock(text: 'Không có'),
          ViewerBlock(text: 'ĐẠO HÀM'),
        ];
        expect(searchMatches(blocks, 'đạo hàm'), [0, 0, 2]);
        expect(searchMatches(blocks, '  '), isEmpty);
        expect(searchMatches(blocks, 'xyz'), isEmpty);
      },
    );
  });

  group('Trình xem tài liệu', () {
    testApp('ghi chú: toàn văn, cuộn tới và tô sáng đoạn được trích dẫn', (
      tester,
    ) async {
      final b = _noteBackend();
      await _open(tester, b, '/tro-giang/tai-lieu/d-n?chunks=k-30&focus=k-30');
      expect(find.text('Ghi chú đạo hàm'), findsOneWidget);
      expect(find.text('Đoạn được trích dẫn'), findsOneWidget);
      final cited = find.byKey(const Key('viewer-cited'));
      expect(cited, findsOneWidget);
      final rect = tester.getRect(cited);
      expect(rect.top, greaterThanOrEqualTo(0));
      expect(rect.bottom, lessThanOrEqualTo(844));
      // Có toàn văn (không chỉ đoạn trích): đoạn 30 là khối được tô sáng.
      expect(find.textContaining('Quy tắc chuỗi'), findsOneWidget);
      expect(find.textContaining('chưa mở trọn tệp'), findsNothing);
      expect(b.api.count('/api/ai/documents/d-n/file'), 1);
    });

    testApp('ghi chú không có focus: mở từ đầu, không có khối tô sáng', (
      tester,
    ) async {
      await _open(tester, _noteBackend(), '/tro-giang/tai-lieu/d-n');
      expect(find.textContaining('Đoạn số 0'), findsOneWidget);
      expect(find.byKey(const Key('viewer-cited')), findsNothing);
    });

    testApp('tìm trong tài liệu: đếm kết quả, Sau/Trước, xoá từ khoá', (
      tester,
    ) async {
      await _open(tester, _noteBackend(), '/tro-giang/tai-lieu/d-n');
      await tester.enterText(find.byType(TextField), 'quy tắc chuỗi');
      await tester.pump();
      await pumpFrames(tester, 10);
      expect(find.text('1/1'), findsOneWidget);
      expect(find.textContaining('Quy tắc chuỗi'), findsOneWidget);

      await tester.enterText(find.byType(TextField), 'đạo hàm');
      await tester.pump();
      expect(find.text('1/41'), findsOneWidget);
      await tester.tap(find.byTooltip('Kết quả sau'));
      await pumpFrames(tester, 10);
      expect(find.text('2/41'), findsOneWidget);
      await tester.tap(find.byTooltip('Kết quả trước'));
      await pumpFrames(tester, 10);
      expect(find.text('1/41'), findsOneWidget);

      await tester.enterText(find.byType(TextField), 'không-có-từ-này');
      await tester.pump();
      expect(find.text('Không có kết quả'), findsOneWidget);
      await tester.tap(find.byTooltip('Xoá từ khoá'));
      await tester.pump();
      expect(find.text('Không có kết quả'), findsNothing);
    });

    testApp('PDF: chỉ các đoạn đã trích dẫn, theo thứ tự, kèm ghi chú', (
      tester,
    ) async {
      final b = aiBackend()
        ..on('GET /api/ai/documents/d-1', (_) => jsonBody(aiDocumentJson()))
        ..on(
          'GET /api/ai/documents/d-1/chunks/k-9',
          (_) => jsonBody(
            _chunk('k-9', ordinal: 9, page: 5, content: 'Đoạn ở trang năm'),
          ),
        )
        ..on(
          'GET /api/ai/documents/d-1/chunks/k-2',
          (_) => jsonBody(
            _chunk('k-2', ordinal: 2, page: 1, content: 'Đoạn ở trang một'),
          ),
        );
      await _open(
        tester,
        b,
        '/tro-giang/tai-lieu/d-1?chunks=k-9,k-2&focus=k-9',
      );
      expect(find.textContaining('chưa mở trọn tệp PDF'), findsOneWidget);
      final first = tester.getTopLeft(find.text('Đoạn ở trang một')).dy;
      final second = tester.getTopLeft(find.text('Đoạn ở trang năm')).dy;
      expect(first, lessThan(second));
      expect(find.text('Trang 1'), findsOneWidget);
      expect(find.text('Trang 5'), findsOneWidget);
      expect(find.byKey(const Key('viewer-cited')), findsOneWidget);
      expect(b.api.count('/api/ai/documents/d-1/file'), 0);
    });

    testApp('PDF chưa có đoạn nào được trích dẫn: trạng thái rỗng', (
      tester,
    ) async {
      final b = aiBackend()
        ..on('GET /api/ai/documents/d-1', (_) => jsonBody(aiDocumentJson()));
      await _open(tester, b, '/tro-giang/tai-lieu/d-1');
      expect(find.text('Chưa có đoạn nào để hiển thị'), findsOneWidget);
    });

    testApp('đoạn được trích dẫn không còn: báo nhẹ, vẫn hiện phần còn lại', (
      tester,
    ) async {
      final b = aiBackend()
        ..on('GET /api/ai/documents/d-1', (_) => jsonBody(aiDocumentJson()))
        ..on(
          'GET /api/ai/documents/d-1/chunks/k-1',
          (_) => jsonBody(_chunk('k-1', page: 2, content: 'Còn đoạn này')),
        );
      await _open(
        tester,
        b,
        '/tro-giang/tai-lieu/d-1?chunks=k-1,k-x&focus=k-x',
      );
      expect(
        find.textContaining('Không mở được đoạn được trích dẫn'),
        findsOneWidget,
      );
      expect(find.text('Còn đoạn này'), findsOneWidget);
      expect(find.byKey(const Key('viewer-cited')), findsNothing);
    });

    testApp('ghi chú: tệp không đọc được ⇒ lùi về các đoạn đã trích dẫn', (
      tester,
    ) async {
      final b = aiBackend()
        ..on('GET /api/ai/documents/d-n', (_) => jsonBody(_note()))
        ..on(
          'GET /api/ai/documents/d-n/file',
          (_) => problemBody(404, code: 'ai.document_file_missing'),
        )
        ..on(
          'GET /api/ai/documents/d-n/chunks/k-1',
          (_) => jsonBody(_chunk('k-1', doc: 'd-n', content: 'Đoạn dự phòng')),
        );
      await _open(tester, b, '/tro-giang/tai-lieu/d-n?chunks=k-1&focus=k-1');
      expect(find.text('Đoạn dự phòng'), findsOneWidget);
      expect(find.textContaining('chưa mở trọn tệp ghi chú'), findsOneWidget);
    });

    testApp('đang tải: khung xương; xong thì hiện nội dung', (tester) async {
      final gate = Completer<void>();
      final b = aiBackend()
        ..on('GET /api/ai/documents/d-n', (_) async {
          await gate.future;
          return jsonBody(_note());
        })
        ..on(
          'GET /api/ai/documents/d-n/file',
          (_) => _text('Một đoạn duy nhất'),
        );
      await pumpApp(
        tester,
        backend: b,
        location: '/tro-giang/tai-lieu/d-n',
        settle: false,
      );
      await pumpFrames(tester, 3);
      expect(find.text('Tài liệu'), findsOneWidget);
      expect(find.text('Một đoạn duy nhất'), findsNothing);
      gate.complete();
      await pumpFrames(tester, 8);
      expect(find.text('Một đoạn duy nhất'), findsOneWidget);
    });

    testApp('đang xử lý: thông báo, tự tải lại sau 5 giây rồi hiện nội dung', (
      tester,
    ) async {
      var status = 'Processing';
      final b = aiBackend()
        ..on(
          'GET /api/ai/documents/d-n',
          (_) => jsonBody(_note(status: status)),
        )
        ..on(
          'GET /api/ai/documents/d-n/file',
          (_) => _text('Nội dung đã xong'),
        );
      await pumpApp(tester, backend: b, location: '/tro-giang/tai-lieu/d-n');
      expect(find.text('Tài liệu đang được xử lý'), findsOneWidget);
      status = 'Ready';
      await tester.pump(const Duration(seconds: 5));
      await pumpFrames(tester, 8);
      expect(find.text('Nội dung đã xong'), findsOneWidget);
      expect(find.text('Tài liệu đang được xử lý'), findsNothing);
    });

    testApp('lỗi trích xuất: hiện lý do từ mã lỗi', (tester) async {
      final b = aiBackend()
        ..on(
          'GET /api/ai/documents/d-1',
          (_) => jsonBody(
            aiDocumentJson(status: 'Failed', errorCode: 'ai.document_no_text'),
          ),
        );
      await _open(tester, b, '/tro-giang/tai-lieu/d-1');
      expect(find.text('Không đọc được tài liệu'), findsOneWidget);
      expect(
        find.text('Không đọc được chữ trong tài liệu (có thể là ảnh quét).'),
        findsOneWidget,
      );
    });

    testApp('lỗi máy chủ: Thử lại tải lại được', (tester) async {
      var fail = true;
      final b = aiBackend()
        ..on('GET /api/ai/documents/d-n', (_) {
          if (fail) return problemBody(500);
          return jsonBody(_note());
        })
        ..on('GET /api/ai/documents/d-n/file', (_) => _text('Đã tải được'));
      await _open(tester, b, '/tro-giang/tai-lieu/d-n');
      expect(find.text('Thử lại'), findsOneWidget);
      fail = false;
      await tester.tap(find.text('Thử lại'));
      await pumpFrames(tester, 8);
      expect(find.text('Đã tải được'), findsOneWidget);
    });

    testApp('không có quyền/không tồn tại (404): báo không tìm thấy', (
      tester,
    ) async {
      final b = aiBackend()
        ..on(
          'GET /api/ai/documents/d-x',
          (_) => problemBody(404, code: 'ai.document_not_found'),
        );
      await _open(tester, b, '/tro-giang/tai-lieu/d-x');
      expect(find.text('Không tìm thấy tài liệu.'), findsOneWidget);
    });

    testApp('danh sách tài liệu: chạm một tài liệu ⇒ mở trình xem', (
      tester,
    ) async {
      final b = aiBackend()
        ..on(
          'GET /api/ai/documents',
          (_) => jsonBody(pageJson([aiDocumentJson()])),
        )
        ..on('GET /api/ai/documents/d-1', (_) => jsonBody(aiDocumentJson()));
      await _open(tester, b, '/tro-giang/tai-lieu');
      await tester.tap(find.text('dao-ham-co-ban.pdf'));
      await pumpFrames(tester, 8);
      expect(find.text('Chưa có đoạn nào để hiển thị'), findsOneWidget);
    });

    testApp('chữ 1.3x: không tràn bố cục', (tester) async {
      tester.platformDispatcher.textScaleFactorTestValue = 1.3;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      await _open(
        tester,
        _noteBackend(),
        '/tro-giang/tai-lieu/d-n?chunks=k-30&focus=k-30',
      );
      await tester.enterText(find.byType(TextField), 'đạo hàm');
      await tester.pump();
      expect(tester.takeException(), isNull);
    });
  });
}
