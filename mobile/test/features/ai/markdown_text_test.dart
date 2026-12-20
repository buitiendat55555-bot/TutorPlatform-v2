// Đợt 14: các nhánh còn thiếu test của MarkdownText/MathText — mã inline,
// khối mã, trích dẫn có/không có nguồn, LaTeX hỏng thì hiện chữ dự phòng.
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_math_fork/flutter_math.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

Widget _host(Widget child) => MaterialApp(
  theme: buildLightTheme(),
  locale: const Locale('vi'),
  supportedLocales: AppStrings.supportedLocales,
  localizationsDelegates: const [
    AppStrings.delegate,
    GlobalMaterialLocalizations.delegate,
    GlobalWidgetsLocalizations.delegate,
    GlobalCupertinoLocalizations.delegate,
  ],
  home: Scaffold(body: SingleChildScrollView(child: child)),
);

/// Toàn bộ chữ đang hiện (gộp mọi RichText).
String _visible(WidgetTester tester) => tester
    .widgetList<RichText>(find.byType(RichText))
    .map((r) => r.text.toPlainText())
    .join('\n');

void main() {
  group('MarkdownText', () {
    testWidgets('mã inline dùng font monospace; khối mã cuộn ngang', (
      tester,
    ) async {
      await tester.pumpWidget(
        _host(
          const MarkdownText(
            text:
                'Gọi `solve(a, b)` để giải.\n\n```\nfor i in range(3):\n'
                '    print(i)\n```',
          ),
        ),
      );

      final codeSpan = tester
          .widgetList<RichText>(find.byType(RichText))
          .expand((r) {
            final spans = <TextSpan>[];
            r.text.visitChildren((s) {
              if (s is TextSpan && s.text == 'solve(a, b)') spans.add(s);
              return true;
            });
            return spans;
          })
          .single;
      expect(codeSpan.style?.fontFamily, 'monospace');

      final block = find.textContaining('print(i)');
      expect(block, findsOneWidget);
      expect(tester.widget<Text>(block).style?.fontFamily, 'monospace');
      expect(
        find.ancestor(of: block, matching: find.byType(SingleChildScrollView)),
        findsWidgets,
      );
    });

    testWidgets('khối mã cuối cùng đang stream có con trỏ ▍', (tester) async {
      await tester.pumpWidget(
        _host(const MarkdownText(text: '```\nx = 1\n```', caret: true)),
      );
      expect(find.text('x = 1▍'), findsOneWidget);
    });

    testWidgets('trích dẫn: có nguồn ⇒ chip bấm được; không có ⇒ giữ chữ [n]', (
      tester,
    ) async {
      final tapped = <int>[];
      await tester.pumpWidget(
        _host(
          MarkdownText(
            text: 'Theo tài liệu [1] và ghi chú [2].',
            hasCitation: (i) => i == 1,
            onCitation: tapped.add,
          ),
        ),
      );

      expect(find.byType(CitationChip), findsOneWidget);
      expect(_visible(tester), contains('[2]'));
      // Chip nằm trong WidgetSpan: toạ độ chạm của test không tin được, gọi
      // thẳng onTap của InkWell để kiểm dây nối.
      tester
          .widget<InkWell>(
            find.descendant(
              of: find.byType(CitationChip),
              matching: find.byType(InkWell),
            ),
          )
          .onTap!();
      expect(tapped, [1]);
    });

    testWidgets('không truyền hasCitation ⇒ mọi [n] là chữ thường', (
      tester,
    ) async {
      await tester.pumpWidget(_host(const MarkdownText(text: 'Xem [3].')));
      expect(find.byType(CitationChip), findsNothing);
      expect(_visible(tester), contains('[3]'));
    });

    testWidgets('khối công thức LaTeX hỏng ⇒ hiện chữ dự phòng, không màn đỏ', (
      tester,
    ) async {
      await tester.pumpWidget(
        _host(const MarkdownText(text: r'$$\frac{1}{$$')),
      );
      expect(tester.takeException(), isNull);
      expect(find.byType(MathBlock), findsOneWidget);
      expect(_visible(tester), contains('frac'));
    });
  });

  group('MathText', () {
    testWidgets('trộn chữ đậm, mã, trích dẫn và công thức trên một dòng', (
      tester,
    ) async {
      await tester.pumpWidget(
        _host(
          const MathText(
            r'**Chú ý:** x^2 có `Δ` theo [1], nghiệm $x = \frac{5}{2}$',
          ),
        ),
      );

      expect(find.byType(InlineMath), findsOneWidget);
      expect(find.byType(Math), findsOneWidget);
      final text = _visible(tester);
      expect(text, contains('Chú ý:'));
      expect(text, contains('x²'));
      expect(text, contains('Δ'));
      expect(text, contains('[1]'));
      expect(text, isNot(contains(r'$')));
    });

    testWidgets('chỉ có chữ ⇒ một Text đơn, đổi x^2 thành x²', (tester) async {
      await tester.pumpWidget(
        _host(const MathText('Giải x^2 = 4', maxLines: 1)),
      );
      final t = tester.widget<Text>(find.byType(Text).last);
      expect(t.data, contains('x²'));
      expect(t.data, isNot(contains('^')));
      expect(t.maxLines, 1);
    });

    testWidgets(
      'Đợt 21: gợi ý có (x + y) * 2 ⇒ hiện ×, giữ in đậm, gạch đầu dòng',
      (tester) async {
        const hint =
            '**Lập phương trình:** chu vi là (x + y) * 2 = 30.\n'
            '* Diện tích bằng 6 * 9.';
        await tester.pumpWidget(_host(const MarkdownText(text: hint)));

        final text = _visible(tester);
        expect(text, contains('Lập phương trình:'));
        expect(text, isNot(contains('**')));
        expect(text, contains('(x\u00A0+\u00A0y)\u00A0×\u00A02'));
        expect(text, contains('6\u00A0×\u00A09'));
        expect(text, isNot(contains(' * ')));
      },
    );
  });
}
