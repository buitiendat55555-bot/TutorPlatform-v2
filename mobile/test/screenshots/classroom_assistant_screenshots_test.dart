@Tags(['screenshots'])
library;

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

import '../support/classroom_harness.dart';
import '../support/fake_ai.dart';
import '../support/fake_http.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';

/// Ảnh golden ngăn trợ giảng trong phòng học và trình xem tài liệu
/// (390x844, sáng + tối). Khung video là hình giữ chỗ (không có WebRTC).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots/classroom_assistant_screenshots_test.dart
const _out = '../../../docs/screenshots/mobile-ai';

Widget _video(
  BuildContext context,
  MediaStreamHandle? stream, {
  bool mirror = false,
}) => ColoredBox(
  color: Theme.of(context).colorScheme.primary
      .withValues(alpha: mirror ? 0.25 : 0.12),
);

ResponseBody _text(String s) => ResponseBody.fromString(
  s,
  200,
  headers: {
    Headers.contentTypeHeader: ['text/plain; charset=utf-8'],
  },
);

const _noteText =
    'Đạo hàm của hàm số f tại x0 là giới hạn của tỉ số '
    '(f(x) − f(x0)) / (x − x0) khi x tiến về x0.\n\n'
    'Ý nghĩa hình học: đạo hàm là hệ số góc của tiếp tuyến với đồ thị hàm '
    'số tại điểm có hoành độ x0.\n\n'
    'Quy tắc chuỗi: đạo hàm của hàm hợp bằng tích các đạo hàm thành phần.\n\n'
    'Ví dụ: với y = (3x + 1)², ta có y′ = 2(3x + 1) · 3 = 6(3x + 1).\n\n'
    'Bài tập về nhà: tính đạo hàm của các hàm số trong phiếu số 4.';

Map<String, Object?> _chunk(String id, int ordinal, int? page, String c) => {
  'id': id,
  'documentId': 'd-1',
  'documentTitle': 'dao-ham-co-ban.pdf',
  'ordinal': ordinal,
  'page': page,
  'section': null,
  'content': c,
};

void _aiRoutes(
  ClassroomHarness h, {
  Map<String, Object?>? status,
  bool withHistory = true,
}) {
  h.backend
    ..on('GET /api/ai/status', (_) => jsonBody(status ?? aiStatusJson()))
    ..on(
      'GET /api/ai/conversations',
      (_) =>
          jsonBody(pageJson([aiConversationJson(id: 'c-9', bookingId: 'b-1')])),
    )
    ..on(
      'GET /api/ai/conversations/c-9/messages',
      (_) => jsonBody({
        'items': withHistory
            ? [
                aiMessageJson(
                  id: 'm2',
                  role: 'Assistant',
                  content:
                      'Hãy thử từ định nghĩa: đạo hàm là giới hạn của tỉ số '
                      '(f(x+h) − f(x)) / h khi h tiến về 0 [1].\n\n'
                      '- Viết f(x) = x² rồi thay vào tỉ số.\n'
                      '- Rút gọn rồi cho h tiến về 0.',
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
                  content: 'Đạo hàm của x² tính thế nào?',
                ),
              ]
            : <Object?>[],
        'nextBefore': null,
      }),
    )
    ..on(
      'GET /api/ai/documents',
      (_) => jsonBody(
        pageJson([
          aiDocumentJson(),
          {
            ...aiDocumentJson(id: 'd-n', title: 'Ghi chú đạo hàm'),
            'kind': 'Note',
          },
        ]),
      ),
    )
    ..on('GET /api/ai/documents/d-1', (_) => jsonBody(aiDocumentJson()))
    ..on(
      'GET /api/ai/documents/d-1/chunks/k-1',
      (_) => jsonBody(
        _chunk(
          'k-1',
          3,
          3,
          'Đạo hàm của hàm số f tại x0 là giới hạn của tỉ số '
              '(f(x) − f(x0)) / (x − x0) khi x tiến về x0.',
        ),
      ),
    )
    ..on(
      'GET /api/ai/documents/d-1/chunks/k-2',
      (_) => jsonBody(
        _chunk(
          'k-2',
          1,
          1,
          'Hàm số liên tục tại x0 nếu giới hạn của f(x) khi x tiến về x0 '
              'bằng f(x0).',
        ),
      ),
    )
    ..on(
      'GET /api/ai/documents/d-n',
      (_) => jsonBody({
        ...aiDocumentJson(id: 'd-n', title: 'Ghi chú đạo hàm'),
        'kind': 'Note',
      }),
    )
    ..on('GET /api/ai/documents/d-n/file', (_) => _text(_noteText))
    ..on(
      'GET /api/ai/documents/d-n/chunks/k-3',
      (_) => jsonBody({
        ..._chunk(
          'k-3',
          2,
          null,
          'Quy tắc chuỗi: đạo hàm của hàm hợp bằng tích các đạo hàm thành '
              'phần.',
        ),
        'documentId': 'd-n',
      }),
    );
}

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    Future<void> openPanel(WidgetTester tester, ClassroomHarness h) async {
      await pumpApp(
        tester,
        backend: h.backend,
        location: '/phong-hoc/s-1',
        extra: h.overrides,
        brightness: brightness,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.tap(find.text('Vào lớp'));
      await pumpFrames(tester, 10);
      await tester.tap(find.byTooltip('Mở trợ giảng của buổi này'));
      await pumpFrames(tester, 12);
    }

    testApp('phòng học: ngăn trợ giảng có hội thoại ($suffix)', (tester) async {
      final h = ClassroomHarness(videoView: _video);
      _aiRoutes(h);
      await openPanel(tester, h);
      await shot('phong-hoc-ngan-tro-giang');
    });

    testApp('phòng học: ngăn trợ giảng khi AI ngoại tuyến ($suffix)', (
      tester,
    ) async {
      final h = ClassroomHarness(videoView: _video);
      _aiRoutes(h, status: aiStatusJson(available: false), withHistory: false);
      await openPanel(tester, h);
      await shot('phong-hoc-ngan-tro-giang-offline');
    });

    Future<void> openViewer(
      WidgetTester tester,
      String location, {
      String? search,
    }) async {
      final h = ClassroomHarness();
      _aiRoutes(h);
      await pumpApp(
        tester,
        backend: h.backend,
        location: location,
        brightness: brightness,
      );
      if (search != null) {
        await tester.enterText(find.byType(TextField), search);
        await pumpFrames(tester, 10);
      }
    }

    testApp('trình xem: ghi chú, nhảy tới đoạn trích dẫn ($suffix)', (
      tester,
    ) async {
      await openViewer(tester, '/tro-giang/tai-lieu/d-n?chunks=k-3&focus=k-3');
      await shot('trinh-xem-ghi-chu');
    });

    testApp('trình xem: tìm trong tài liệu ($suffix)', (tester) async {
      await openViewer(tester, '/tro-giang/tai-lieu/d-n', search: 'đạo hàm');
      await shot('trinh-xem-tim-kiem');
    });

    testApp('trình xem: PDF theo đoạn đã trích dẫn ($suffix)', (tester) async {
      await openViewer(
        tester,
        '/tro-giang/tai-lieu/d-1?chunks=k-1,k-2&focus=k-1',
      );
      await shot('trinh-xem-pdf');
    });
  }
}
