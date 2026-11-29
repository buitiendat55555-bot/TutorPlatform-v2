@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/audio/recorder.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';

import '../support/fake_ai.dart';
import '../support/fake_http.dart';
import '../support/fake_webrtc.dart';
import '../support/fixtures.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh golden các màn trợ giảng AI (390x844, sáng + tối).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots/ai_screenshots_test.dart
/// (Ảnh chụp trên emulator là `emulator-*.png`; golden dùng tiền tố `mobile-`.)
const _out = '../../../docs/screenshots/phase-7';

const _cite = AiCitation(
  index: 1,
  documentId: 'd-1',
  chunkId: 'k-1',
  title: 'dao-ham-co-ban.pdf',
  page: 3,
  snippet: 'Đạo hàm của hàm số f tại x0 là giới hạn của tỉ số…',
);

TestBackend _backend({Map<String, Object?>? status}) =>
    aiBackend(
        status: status,
        conversations: [
          aiConversationJson(),
          aiConversationJson(id: 'c-2', title: 'Thì hiện tại hoàn thành'),
          aiConversationJson(id: 'c-3', title: 'Cân bằng phương trình hoá học'),
        ],
      )
      ..on(
        'GET /api/ai/conversations/c-1',
        (_) => jsonBody(aiConversationJson()),
      )
      ..on(
        'GET /api/ai/conversations/c-1/messages',
        (_) => jsonBody({
          'items': [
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
              content: 'Tại sao đạo hàm của x² là 2x?',
            ),
          ],
          'nextBefore': null,
        }),
      )
      ..on(
        'GET /api/ai/documents',
        (_) => jsonBody(
          pageJson([
            aiDocumentJson(),
            aiDocumentJson(
              id: 'd-2',
              title: 'ghi-chu-buoi-4.docx',
              status: 'Processing',
            ),
            aiDocumentJson(
              id: 'd-3',
              title: 'de-scan.pdf',
              status: 'Failed',
              errorCode: 'ai.document_no_text',
            ),
          ]),
        ),
      )
      ..on('GET /api/ai/study-items/q-1', (_) => jsonBody(quizJson()))
      ..on('GET /api/ai/study-items/f-1', (_) => jsonBody(flashcardsJson()))
      ..on(
        'POST /api/ai/tutor-recommendations',
        (_) => jsonBody({
          'filters': {
            'subject': 'Toán',
            'gradeLevel': 'THPT',
            'mode': 'Online',
            'maxHourlyRate': 200000,
          },
          'items': [
            {
              'tutor': tutorSummaryJson(hourlyRate: 180000),
              'matchReasons': [
                'Dạy Toán cấp THPT',
                'Học phí 180.000 ₫ mỗi giờ, trong ngân sách',
                'Dạy được trực tuyến',
              ],
            },
          ],
        }),
      );

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(
      WidgetTester tester,
      String name, {
      required String location,
      TestBackend? backend,
      List<Override> extra = const [],
      Future<void> Function()? before,
      bool settle = true,
    }) async {
      await pumpApp(
        tester,
        backend: backend ?? _backend(),
        extra: extra,
        location: location,
        brightness: brightness,
        settle: settle,
      );
      await before?.call();
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-$name-$suffix.png'),
      );
    }

    testApp('danh-sach $suffix', (tester) async {
      await shot(tester, 'tro-giang-danh-sach', location: '/tro-giang');
    });

    testApp('ai-tat $suffix', (tester) async {
      await shot(
        tester,
        'tro-giang-ai-tat',
        location: '/tro-giang',
        backend: _backend(status: aiStatusJson(available: false)),
      );
    });

    testApp('thread $suffix', (tester) async {
      await shot(
        tester,
        'tro-giang-thread',
        location: '/tro-giang/c-1',
        extra: [aiChatRepositoryProvider.overrideWithValue(FakeAiChat())],
      );
    });

    testApp('thread-dang-stream $suffix', (tester) async {
      final chat = FakeAiChat();
      await shot(
        tester,
        'tro-giang-dang-stream',
        location: '/tro-giang/c-1',
        extra: [aiChatRepositoryProvider.overrideWithValue(chat)],
        before: () async {
          await tester.enterText(find.byType(TextField), 'Cho ví dụ với x³?');
          await tester.pump();
          await tester.tap(find.text('Gửi'));
          await pumpFrames(tester, 2);
          chat.emitAll(
            ['Áp dụng quy tắc luỹ thừa cho số mũ n [1], ', 'nên với n = 3'],
            citations: const [_cite],
            done: false,
          );
          await pumpFrames(tester, 3);
        },
      );
    });

    testApp('trich-dan $suffix', (tester) async {
      await shot(
        tester,
        'tro-giang-trich-dan',
        location: '/tro-giang/c-1',
        extra: [aiChatRepositoryProvider.overrideWithValue(FakeAiChat())],
        backend: _backend()
          ..on(
            'GET /api/ai/documents/d-1',
            (_) => jsonBody(aiDocumentJson()),
          )
          ..on(
            'GET /api/ai/documents/d-1/chunks/k-1',
            (_) => jsonBody({
              'id': 'k-1',
              'documentId': 'd-1',
              'documentTitle': 'dao-ham-co-ban.pdf',
              'ordinal': 0,
              'page': 3,
              'content':
                  'Đạo hàm của hàm số f tại điểm x0 là giới hạn (nếu có) của '
                  'tỉ số giữa số gia của hàm số và số gia của đối số khi số '
                  'gia của đối số tiến tới 0.',
            }),
          ),
        before: () async {
          await tester.tap(find.text('[1]').first);
          await tester.pumpAndSettle();
        },
      );
    });

    testApp('tai-lieu $suffix', (tester) async {
      await shot(tester, 'tai-lieu', location: '/tro-giang/tai-lieu');
    });

    testApp('quiz $suffix', (tester) async {
      await shot(tester, 'quiz', location: '/tro-giang/on-tap/q-1');
    });

    testApp('flashcard $suffix', (tester) async {
      await shot(
        tester,
        'flashcard',
        location: '/tro-giang/on-tap/f-1',
        before: () async {
          await tester.tap(find.text('Đạo hàm là gì?'));
          await tester.pumpAndSettle();
        },
      );
    });

    testApp('goi-y-gia-su $suffix', (tester) async {
      await shot(
        tester,
        'goi-y-gia-su',
        location: '/tim-gia-su/goi-y',
        before: () async {
          await tester.enterText(
            find.byType(TextField),
            'Cần gia sư Toán lớp 11, học online, dưới 200k một giờ',
          );
          await tester.pump();
          await tester.tap(find.text('Tìm gia sư'));
          await tester.pumpAndSettle();
        },
      );
    });

    testApp('ghi-am $suffix', (tester) async {
      await shot(
        tester,
        'ghi-am',
        location: '/tro-giang/c-1',
        settle: false,
        extra: [
          aiChatRepositoryProvider.overrideWithValue(FakeAiChat()),
          permissionGatewayProvider.overrideWithValue(
            FakePermissionGateway(microphone: PermissionResult.granted),
          ),
          voiceRecorderProvider.overrideWithValue(FakeVoiceRecorder()),
        ],
        before: () async {
          await tester.tap(find.byTooltip('Hỏi bằng giọng nói'));
          await pumpFrames(tester);
          await tester.pump(const Duration(seconds: 12));
        },
      );
    });
  }
}
