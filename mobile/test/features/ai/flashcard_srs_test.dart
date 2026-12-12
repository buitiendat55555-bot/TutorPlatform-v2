import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/format/pretty_math.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/data/flashcard_memory_store.dart';
import 'package:tutorplatform/features/ai/domain/spaced_repetition.dart';

import '../../support/fake_ai.dart';
import '../../support/fake_http.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

/// Bộ 3 thẻ dùng cho test vuốt.
Map<String, Object?> deckJson() => {
  ...flashcardsJson(),
  'flashcards': {
    'cards': [
      {'front': 'Đạo hàm là gì?', 'back': 'Tốc độ biến thiên tức thời.'},
      {'front': 'Nguyên hàm của 2x', 'back': 'x² + C'},
      {'front': 'sin² + cos² =', 'back': '1'},
    ],
  },
};

class SrsRig {
  DateTime now = DateTime(2026, 12, 5, 20);
  final haptics = <SwipeHaptic>[];

  List<Override> get overrides => [
    flashcardClockProvider.overrideWithValue(() => now),
    flashcardHapticProvider.overrideWithValue((k) async => haptics.add(k)),
  ];
}

void main() {
  group('Leitner', () {
    final now = DateTime(2026, 12, 5, 21, 30);

    test('nhớ ⇒ lên hộp, hẹn theo ngày; chưa nhớ ⇒ về hộp 0, đến hạn ngay', () {
      final a = Leitner.review(null, known: true, now: now);
      expect(a.box, 1);
      expect(a.due, DateTime(2026, 12, 6));
      final b = Leitner.review(a, known: true, now: now);
      expect(b.box, 2);
      expect(b.due, DateTime(2026, 12, 8));
      final c = Leitner.review(b, known: false, now: now);
      expect(c.box, 0);
      expect(Leitner.isDue(c, now), isTrue);
      expect(c.reviews, 3);
    });

    test('hộp cao nhất không vượt trần', () {
      var m = Leitner.review(null, known: true, now: now);
      for (var i = 0; i < 10; i++) {
        m = Leitner.review(m, known: true, now: now);
      }
      expect(m.box, Leitner.maxBox);
      expect(m.due, DateTime(2026, 12, 5).add(const Duration(days: 35)));
    });

    test('hàng đợi: chỉ thẻ đến hạn, thẻ chưa nhớ lên trước thẻ mới', () {
      final keys = ['a', 'b', 'c', 'd'];
      final memory = {
        'a': CardMemory(box: 2, due: DateTime(2026, 12, 9)), // chưa đến hạn
        'c': CardMemory(box: 0, due: DateTime(2026, 12, 5)), // chưa nhớ
        'd': CardMemory(box: 1, due: DateTime(2026, 12, 5)),
      };
      expect(Leitner.dueQueue(keys, memory, now), [1, 2, 3]);
      expect(Leitner.dueQueue(keys, memory, now).first, 1); // b mới (-1)
      expect(Leitner.nextDue(['a'], memory), DateTime(2026, 12, 9));
    });

    test('mã hoá/giải mã; dữ liệu hỏng ⇒ rỗng', () {
      final m = {
        'x': CardMemory(box: 3, due: DateTime(2026, 12, 12), reviews: 4),
      };
      final back = decodeMemory(encodeMemory(m));
      expect(back['x']!.box, 3);
      expect(back['x']!.due, DateTime(2026, 12, 12));
      expect(back['x']!.reviews, 4);
      expect(decodeMemory('{hỏng'), isEmpty);
      expect(decodeMemory('[1,2]'), isEmpty);
      expect(decodeMemory(null), isEmpty);
    });
  });

  group('Vuốt thẻ', () {
    Future<(TestBackend, SrsRig)> open(
      WidgetTester tester, {
      TestBackend? backend,
      SrsRig? rig,
      bool animate = false,
    }) async {
      final b =
          backend ??
          (aiBackend()
            ..on('GET /api/ai/study-items/f-1', (_) => jsonBody(deckJson())));
      final r = rig ?? SrsRig();
      await pumpApp(
        tester,
        backend: b,
        location: '/tro-giang/on-tap/f-1',
        extra: r.overrides,
        disableAnimations: !animate,
      );
      return (b, r);
    }

    Future<void> swipe(WidgetTester tester, String front, double dx) async {
      await tester.drag(find.text(prettyMath(front)), Offset(dx, 0));
      await tester.pumpAndSettle();
    }

    testApp('Đợt 5: đang đọc tiến độ ⇒ khung thẻ, nghe "Đang tải…"', (
      tester,
    ) async {
      final semantics = tester.ensureSemantics();
      final b = aiBackend()
        ..on('GET /api/ai/study-items/f-1', (_) => jsonBody(deckJson()));
      final gate = b.flashcardStore.readGate = Completer<void>();
      await open(tester, backend: b);
      expect(find.byType(Skeleton), findsWidgets);
      expect(find.bySemanticsLabel('Đang tải…'), findsOneWidget);
      expect(find.text('Thẻ 1/3'), findsNothing);

      gate.complete();
      await tester.pumpAndSettle();
      expect(find.byType(Skeleton), findsNothing);
      expect(find.text('Thẻ 1/3'), findsOneWidget);
      semantics.dispose();
    });

    testApp('vuốt phải = nhớ, vuốt trái = chưa nhớ; rung; lưu tiến độ', (
      tester,
    ) async {
      final (b, rig) = await open(tester);
      expect(find.text('Thẻ 1/3'), findsOneWidget);
      await swipe(tester, 'Đạo hàm là gì?', 300);
      expect(find.text('Thẻ 2/3'), findsOneWidget);
      await swipe(tester, 'Nguyên hàm của 2x', -300);
      await swipe(tester, 'sin² + cos² =', 300);

      expect(find.text('Đã xem hết bộ thẻ: nhớ 2/3'), findsOneWidget);
      // Đợt 5: vòng tiến độ "đã nhớ" thay biểu tượng chung.
      expect(find.text('2/3'), findsOneWidget);
      expect(
        tester
            .widget<CircularProgressIndicator>(
              find.byType(CircularProgressIndicator),
            )
            .value,
        closeTo(2 / 3, 0.001),
      );
      expect(find.text('Ôn lại 1 thẻ chưa nhớ'), findsOneWidget);
      expect(rig.haptics.where((h) => h == SwipeHaptic.commit), hasLength(3));
      expect(rig.haptics, contains(SwipeHaptic.threshold));

      final saved = b.flashcardStore.decks['f-1']!;
      expect(saved['Đạo hàm là gì?']!.box, 1);
      expect(saved['Nguyên hàm của 2x']!.box, 0);
    });

    testApp('Đợt 12: lật thẻ 3D — giữa chừng thẻ xoay, xong thấy mặt đáp', (
      tester,
    ) async {
      await open(tester, animate: true);
      await tester.tap(find.text('Đạo hàm là gì?'));
      await tester.pump();
      await tester.pump(const Duration(milliseconds: 150));
      // Đang xoay quanh trục dọc: ma trận có phối cảnh và đã nghiêng.
      final turning = tester
          .widgetList<Transform>(find.byType(Transform))
          .any(
            (t) =>
                t.transform.entry(3, 2) != 0 && t.transform.entry(0, 0) < 0.99,
          );
      expect(turning, isTrue);
      expect(find.text('Tốc độ biến thiên tức thời.'), findsNothing);
      await tester.pumpAndSettle();
      expect(find.text('Tốc độ biến thiên tức thời.'), findsOneWidget);
      expect(find.text('Đạo hàm là gì?'), findsNothing);

      await tester.tap(find.text('Tốc độ biến thiên tức thời.'));
      await tester.pumpAndSettle();
      expect(find.text('Đạo hàm là gì?'), findsOneWidget);
    });

    testApp('Đợt 12: thẻ không kéo hết màn hình, có nhãn mức nhớ', (
      tester,
    ) async {
      await open(tester);
      final screen = tester.getSize(find.byType(Scaffold).first).height;
      final card = tester.getSize(
        find
            .ancestor(
              of: find.text('Đạo hàm là gì?'),
              matching: find.byType(DecoratedBox),
            )
            .first,
      );
      expect(card.height, lessThanOrEqualTo(screen * 0.62));
      expect(find.text('Thẻ mới'), findsWidgets);
    });

    testApp('kéo chưa qua ngưỡng thì thẻ bật về, không chấm', (tester) async {
      final (b, rig) = await open(tester);
      await swipe(tester, 'Đạo hàm là gì?', 40);
      expect(find.text('Thẻ 1/3'), findsOneWidget);
      expect(rig.haptics, isEmpty);
      expect(b.flashcardStore.decks, isEmpty);
    });

    testApp('ôn lại thẻ chưa nhớ ngay trong buổi', (tester) async {
      await open(tester);
      await swipe(tester, 'Đạo hàm là gì?', -300);
      await swipe(tester, 'Nguyên hàm của 2x', 300);
      await swipe(tester, 'sin² + cos² =', 300);
      await tester.tap(find.text('Ôn lại 1 thẻ chưa nhớ'));
      await tester.pumpAndSettle();
      expect(find.text('Thẻ 1/1'), findsOneWidget);
      expect(find.text('Đạo hàm là gì?'), findsOneWidget);
    });

    testApp('mở lại cùng ngày: chỉ thẻ chưa nhớ đến hạn; hôm sau thì cả bộ', (
      tester,
    ) async {
      final b = aiBackend()
        ..on('GET /api/ai/study-items/f-1', (_) => jsonBody(deckJson()));
      final now = DateTime(2026, 12, 5, 20);
      b.flashcardStore.decks['f-1'] = {
        'Đạo hàm là gì?': Leitner.review(null, known: true, now: now),
        'Nguyên hàm của 2x': Leitner.review(null, known: false, now: now),
        'sin² + cos² =': Leitner.review(null, known: true, now: now),
      };
      await open(tester, backend: b);
      expect(find.text('Thẻ 1/1'), findsOneWidget);
      expect(find.text('Nguyên hàm của 2x'), findsOneWidget);
    });

    testApp('không còn thẻ đến hạn ⇒ báo lần ôn tới, cho ôn tất cả', (
      tester,
    ) async {
      final b = aiBackend()
        ..on('GET /api/ai/study-items/f-1', (_) => jsonBody(deckJson()));
      final now = DateTime(2026, 12, 5, 8);
      b.flashcardStore.decks['f-1'] = {
        for (final f in [
          'Đạo hàm là gì?',
          'Nguyên hàm của 2x',
          'sin² + cos² =',
        ])
          f: Leitner.review(
            Leitner.review(null, known: true, now: now),
            known: true,
            now: now,
          ),
      };
      await open(tester, backend: b);
      expect(find.text('Bộ thẻ này chưa đến hạn ôn'), findsOneWidget);
      expect(find.text('Lần ôn tới: sau 3 ngày (08/12).'), findsOneWidget);
      await tester.tap(find.text('Ôn tất cả 3 thẻ'));
      await tester.pumpAndSettle();
      expect(find.text('Thẻ 1/3'), findsOneWidget);
      expect(find.bySemanticsLabel('Mức nhớ 2/5'), findsWidgets);
    });

    testApp('nút vẫn chấm được (trình đọc màn hình); giảm chuyển động', (
      tester,
    ) async {
      tester.platformDispatcher.accessibilityFeaturesTestValue =
          const FakeAccessibilityFeatures(disableAnimations: true);
      addTearDown(
        tester.platformDispatcher.clearAccessibilityFeaturesTestValue,
      );
      final (b, _) = await open(tester);
      await tester.tap(find.text('Đã nhớ'));
      await tester.pump();
      expect(find.text('Thẻ 2/3'), findsOneWidget);
      expect(b.flashcardStore.decks['f-1']!.length, 1);
    });
  });
}
