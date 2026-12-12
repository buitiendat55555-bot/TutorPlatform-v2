import 'package:flutter/material.dart';
import 'package:flutter_math_fork/flutter_math.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/answer_block.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/typewriter_markdown.dart';

Widget _host(Widget child, {bool reduceMotion = false}) => MaterialApp(
  theme: buildLightTheme(),
  home: Builder(
    builder: (context) => MediaQuery(
      data: MediaQuery.of(context).copyWith(disableAnimations: reduceMotion),
      child: Scaffold(body: SingleChildScrollView(child: child)),
    ),
  ),
);

/// Văn bản đang hiện (gộp mọi đoạn RichText của câu trả lời).
String _visible(WidgetTester tester) => tester
    .widgetList<RichText>(find.byType(RichText))
    .map((r) => r.text.toPlainText())
    .join()
    .replaceAll('▍', '')
    // Con trỏ là WidgetSpan ⇒ ký tự giữ chỗ U+FFFC trong văn bản thuần.
    .replaceAll('￼', '');

void main() {
  const answer = 'Đạo hàm cho biết tốc độ thay đổi của hàm số tại một điểm.';

  testWidgets('đang stream: chữ hiện dần đều, chạy nốt khi luồng kết thúc', (
    tester,
  ) async {
    await tester.pumpWidget(
      _host(const TypewriterMarkdown(text: answer, streaming: true)),
    );
    expect(_visible(tester), isEmpty);

    await tester.pump(const Duration(milliseconds: 16));
    await tester.pump(const Duration(milliseconds: 100));
    final partial = _visible(tester);
    expect(partial, isNotEmpty);
    expect(partial.length, lessThan(answer.length));
    expect(answer.startsWith(partial), isTrue);

    // Luồng xong nhưng chữ vẫn chạy nốt, rồi hết.
    await tester.pumpWidget(
      _host(const TypewriterMarkdown(text: answer, streaming: false)),
    );
    await tester.pump(const Duration(milliseconds: 16));
    expect(_visible(tester).length, lessThan(answer.length));
    await tester.pumpAndSettle();
    expect(_visible(tester), answer);
  });

  testWidgets('tụt lại xa ⇒ tăng tốc theo khoảng cách rồi đuổi kịp', (
    tester,
  ) async {
    final long = List.filled(40, answer).join(' ');
    await tester.pumpWidget(
      _host(TypewriterMarkdown(text: long, streaming: true)),
    );
    for (var i = 0; i < 50; i++) {
      await tester.pump(const Duration(milliseconds: 16));
    }
    // 0,8 giây ở tốc độ nền chỉ ~72 ký tự; đuổi theo phải nhanh hơn nhiều lần.
    expect(_visible(tester).length, greaterThan(long.length * 0.6));
    await tester.pumpWidget(
      _host(TypewriterMarkdown(text: long, streaming: false)),
    );
    await tester.pumpAndSettle();
    expect(_visible(tester), long);
  });

  testWidgets('mở lại lịch sử (đã xong) ⇒ hiện ngay toàn bộ', (tester) async {
    await tester.pumpWidget(
      _host(const TypewriterMarkdown(text: answer, streaming: false)),
    );
    expect(_visible(tester), answer);
  });

  testWidgets('giảm chuyển động ⇒ hiện ngay phần đã nhận', (tester) async {
    await tester.pumpWidget(
      _host(
        const TypewriterMarkdown(text: answer, streaming: true),
        reduceMotion: true,
      ),
    );
    await tester.pump();
    expect(_visible(tester), answer);
  });

  testWidgets('công thức trong dòng và khối được dựng bằng Math', (
    tester,
  ) async {
    await tester.pumpWidget(
      _host(
        const MarkdownText(
          text:
              r'Nghiệm là $x = \frac{-b}{2a}$ khi $\Delta = 0$.'
              '\n\n'
              r'$$\int_0^1 x^2\,dx = \frac13$$',
        ),
      ),
    );
    expect(find.byType(InlineMath), findsNWidgets(2));
    expect(find.byType(MathBlock), findsOneWidget);
    expect(find.byType(Math), findsNWidgets(3));
    expect(tester.takeException(), isNull);
  });

  testWidgets('công thức sai cú pháp ⇒ hiện nguyên văn, không vỡ màn hình', (
    tester,
  ) async {
    await tester.pumpWidget(
      _host(const MarkdownText(text: r'Sai: $\frac{1}{$ rồi')),
    );
    expect(tester.takeException(), isNull);
    expect(find.textContaining(r'\frac{1}{', findRichText: true), findsWidgets);
  });

  testWidgets('văn bản bị thay hẳn (thử lại) ⇒ chạy lại từ đầu', (
    tester,
  ) async {
    await tester.pumpWidget(
      _host(const TypewriterMarkdown(text: answer, streaming: true)),
    );
    for (var i = 0; i < 20; i++) {
      await tester.pump(const Duration(milliseconds: 16));
    }
    expect(_visible(tester), isNotEmpty);
    const other =
        'Một câu trả lời hoàn toàn khác, dài hơn câu trước một chút nhé.';
    await tester.pumpWidget(
      _host(const TypewriterMarkdown(text: other, streaming: true)),
    );
    await tester.pump(const Duration(milliseconds: 16));
    final shown = _visible(tester);
    expect(other.startsWith(shown), isTrue);
    expect(shown.length, lessThan(10));
  });

  testWidgets('công thức trong dòng dài hơn màn hình ⇒ không tràn', (
    tester,
  ) async {
    final long = List.generate(30, (i) => 'x_{$i}').join(' + ');
    await tester.pumpWidget(
      _host(
        SizedBox(width: 300, child: MarkdownText(text: 'Tổng \$$long\$ nhé')),
      ),
    );
    expect(tester.takeException(), isNull);
  });

  testWidgets(
    'Đợt 12: mục "2." sau gạch đầu dòng không bị đánh lại thành "1."',
    (tester) async {
      await tester.pumpWidget(
        _host(const MarkdownText(text: '1. Phân tích\n- ý phụ\n2. Kết luận')),
      );
      expect(find.text('1.'), findsOneWidget);
      expect(find.text('2.'), findsOneWidget);
    },
  );

  group('MathText (Đợt 10: thẻ, quiz, tóm tắt, bước gợi ý)', () {
    testWidgets(
      r'Đợt 12: câu hỏi người dùng gõ x^2 hiện x², $…$ vẽ công thức',
      (tester) async {
        await tester.pumpWidget(
          _host(const QuestionLine(text: 'Giải x^2 - 1 = 0')),
        );
        expect(find.textContaining('x²'), findsOneWidget);
        expect(find.textContaining('x^2'), findsNothing);
        await tester.pumpWidget(
          _host(const QuestionLine(text: r'Tính $\frac{1}{2}$')),
        );
        expect(find.byType(Math), findsOneWidget);
      },
    );

    testWidgets(r'$$…$$ giữa câu ⇒ Math cỡ display, không còn dấu $', (
      tester,
    ) async {
      await tester.pumpWidget(
        _host(const MathText(r'b) Tính tổng hai nghiệm $$x_1 + x_2$$')),
      );
      final math = tester.widget<Math>(find.byType(Math));
      expect(math.mathStyle, MathStyle.display);
      expect(find.textContaining(r'$', findRichText: true), findsNothing);
      expect(
        find.textContaining('Tính tổng hai nghiệm', findRichText: true),
        findsOneWidget,
      );
    });

    testWidgets(r'\(…\) và \[…\] trong cùng dòng', (tester) async {
      await tester.pumpWidget(
        _host(const MathText(r'Có \(a=2\) nên \[\Delta = 25\] vậy')),
      );
      expect(find.byType(Math), findsNWidgets(2));
    });

    testWidgets(
      'không có công thức ⇒ Text thường, làm đẹp x^2 và giữ maxLines',
      (tester) async {
        await tester.pumpWidget(
          _host(const MathText('Tìm x^2 - 1 = 0', maxLines: 1)),
        );
        expect(find.byType(Math), findsNothing);
        final text = tester.widget<Text>(find.byType(Text).last);
        expect(text.data, 'Tìm x²\u00A0-\u00A01\u00A0=\u00A00');
        expect(text.maxLines, 1);
      },
    );
  });
}
