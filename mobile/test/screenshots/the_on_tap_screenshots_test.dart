@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/ai/data/flashcard_memory_store.dart';
import 'package:tutorplatform/features/ai/domain/spaced_repetition.dart';

import '../features/ai/flashcard_srs_test.dart' show deckJson;
import '../support/fake_ai.dart';
import '../support/fake_http.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh Đợt 4 — thẻ ôn vuốt + lặp lại ngắt quãng (390x844, sáng + tối): thẻ
/// đang kéo sang phải/trái, mặt sau, tổng kết, chưa đến hạn.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/the_on_tap_screenshots_test.dart
const _out = '../../../docs/screenshots/dot-4-the-on-tap';

void main() {
  setUpAll(loadAppFonts);
  final now = DateTime(2026, 12, 5, 20);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    Future<TestBackend> open(
      WidgetTester tester, [
      Map<String, CardMemory>? memory,
    ]) async {
      final b = aiBackend()
        ..on('GET /api/ai/study-items/f-1', (_) => jsonBody(deckJson()));
      if (memory != null) b.flashcardStore.decks['f-1'] = memory;
      await pumpApp(
        tester,
        backend: b,
        location: '/tro-giang/on-tap/f-1',
        brightness: brightness,
        extra: [
          flashcardClockProvider.overrideWithValue(() => now),
          flashcardHapticProvider.overrideWithValue((_) async {}),
        ],
      );
      return b;
    }

    CardMemory level(int box) =>
        CardMemory(box: box, due: DateTime(2026, 12, 5), reviews: box);

    Future<void> drag(WidgetTester tester, double dx, String name) async {
      final g = await tester.startGesture(
        tester.getCenter(find.text('Đạo hàm là gì?')),
      );
      await g.moveBy(Offset(dx / 2, 0));
      await g.moveBy(Offset(dx / 2, 0));
      await tester.pump();
      await shot(name);
      await g.moveBy(Offset(-dx, 0));
      await g.up();
      await tester.pumpAndSettle();
    }

    testApp('keo-phai $suffix', (tester) async {
      await open(tester, {
        'Đạo hàm là gì?': level(2),
        'Nguyên hàm của 2x': level(3),
        'sin² + cos² =': level(4),
      });
      await drag(tester, 90, 'keo-phai');
    });

    testApp('keo-trai $suffix', (tester) async {
      await open(tester, {
        'Đạo hàm là gì?': level(2),
        'Nguyên hàm của 2x': level(3),
        'sin² + cos² =': level(4),
      });
      await drag(tester, -90, 'keo-trai');
    });

    testApp('mat-sau $suffix', (tester) async {
      await open(tester);
      await tester.tap(find.text('Đạo hàm là gì?'));
      await tester.pumpAndSettle();
      await shot('mat-sau');
    });

    testApp('tong-ket $suffix', (tester) async {
      await open(tester);
      for (final known in [true, false, true]) {
        await tester.tap(find.text(known ? 'Đã nhớ' : 'Chưa nhớ'));
        await tester.pumpAndSettle();
      }
      await shot('tong-ket');
    });

    testApp('chua-den-han $suffix', (tester) async {
      await open(tester, {
        for (final f in [
          'Đạo hàm là gì?',
          'Nguyên hàm của 2x',
          'sin² + cos² =',
        ])
          f: CardMemory(box: 2, due: DateTime(2026, 12, 8)),
      });
      await shot('chua-den-han');
    });
  }
}
