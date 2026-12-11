@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';

import '../support/fonts.dart';

/// Ảnh Đợt 10 — công thức toán ở MỌI vị trí trong nội dung AI (lỗi màn Chụp
/// bài tập hiện thô `$$x_1 + x_2$$`). Mỗi dòng: nhãn trường hợp + cách vẽ.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/cong_thuc_toan_screenshots_test.dart
const _out = '../../../docs/screenshots/dot-10';

const _cases = <(String, String)>[
  (r'$$…$$ giữa câu', r'b) Tính tổng hai nghiệm $$x_1 + x_2$$'),
  (r'$…$ trong câu', r'Với $a = 2$, $b = -7$, $c = 3$ thì'),
  (r'\(…\) sát chữ', r'Nghiệm\(x = \frac{1}{2}\)thoả mãn'),
  (r'\[…\] giữa câu', r'Ta có \[\Delta = b^2 - 4ac = 25\] nên có 2 nghiệm.'),
  (
    'trộn + đậm',
    r'**Vi-ét:** $x_1 + x_2 = -\frac{b}{a}$ và $$x_1x_2 = \frac{c}{a}$$',
  ),
  ('chữ thường x^2', 'Viết x^2 - 5x + 6 = 0 rồi tìm x1, x2'),
  ('tiền, không phải công thức', r'Học phí $5 và $10 mỗi buổi'),
];

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    testWidgets('cong-thuc-giua-dong $suffix', (tester) async {
      tester.view
        ..physicalSize = const Size(390, 844) * 3
        ..devicePixelRatio = 3;
      addTearDown(tester.view.reset);
      await tester.pumpWidget(
        MaterialApp(
          debugShowCheckedModeBanner: false,
          theme: dark ? buildDarkTheme() : buildLightTheme(),
          home: Builder(
            builder: (context) {
              final theme = Theme.of(context);
              return Scaffold(
                appBar: AppBar(title: const Text('Công thức trong dòng')),
                body: ListView(
                  padding: const EdgeInsets.all(AppSpacing.lg),
                  children: [
                    for (final (label, text) in _cases) ...[
                      Text(
                        label,
                        style: theme.textTheme.labelMedium?.copyWith(
                          color: context.appColors.muted,
                        ),
                      ),
                      const SizedBox(height: AppSpacing.xs),
                      MathText(text, style: theme.textTheme.bodyLarge),
                      const SizedBox(height: AppSpacing.md),
                    ],
                    const Divider(),
                    const MarkdownText(
                      text:
                          'Bài 3. Giải phương trình:\n'
                          r'$$2x^2 - 7x + 3 = 0$$'
                          '\n'
                          r'b) Tính tổng hai nghiệm $$x_1 + x_2$$',
                    ),
                  ],
                ),
              );
            },
          ),
        ),
      );
      await tester.pumpAndSettle();
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/cong-thuc-giua-dong-$suffix.png'),
      );
    });
  }
}
