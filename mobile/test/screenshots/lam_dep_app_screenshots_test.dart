@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';

import '../support/fake_ai.dart';
import '../support/fake_http.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh Đợt 1 mục 3 — làm đẹp app (390x844, sáng + tối): chọn giao diện ở
/// Tài khoản, câu trả lời AI có công thức toán (trong dòng + khối) đang chạy
/// chữ.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/lam_dep_app_screenshots_test.dart
const _out = '../../../docs/screenshots/lop-hoc-tuong-tac';

const _mathAnswer =
    r'Phương trình $ax^2 + bx + c = 0$ có biệt thức $\Delta = b^2 - 4ac$.'
    '\n\n'
    r'$$x_{1,2} = \frac{-b \pm \sqrt{\Delta}}{2a}$$'
    '\n\n'
    r'Với $x^2 - 5x + 6 = 0$ ta có $\Delta = 1$ nên hai nghiệm là ';

TestBackend _backend() => aiBackend(conversations: [aiConversationJson()])
  ..on('GET /api/ai/conversations/c-1', (_) => jsonBody(aiConversationJson()))
  ..on(
    'GET /api/ai/conversations/c-1/messages',
    (_) => jsonBody({'items': <Object>[], 'nextBefore': null}),
  );

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    testApp('tai-khoan-giao-dien $suffix', (tester) async {
      final backend = TestBackend(refreshToken: 'rt', role: 'Student')
        ..refreshHandler = (o) => jsonBody(authJson(roles: ['Student']));
      await pumpApp(
        tester,
        backend: backend,
        location: '/tai-khoan',
        brightness: brightness,
      );
      await tester.ensureVisible(find.text('Giao diện'));
      await tester.pumpAndSettle();
      await shot('tai-khoan-giao-dien');
    });

    testApp('ai-cong-thuc-chay-chu $suffix', (tester) async {
      final chat = FakeAiChat();
      await pumpApp(
        tester,
        backend: _backend(),
        location: '/tro-giang/c-1',
        brightness: brightness,
        extra: [aiChatRepositoryProvider.overrideWithValue(chat)],
      );
      await tester.enterText(
        find.byType(TextField),
        'Giải phương trình bậc hai thế nào?',
      );
      await tester.pump();
      await tester.tap(find.text('Gửi'));
      await pumpFrames(tester, 2);
      chat.emitAll([_mathAnswer], done: false);
      await pumpFrames(tester, 3);
      await shot('ai-cong-thuc-chay-chu');
    });
  }
}
