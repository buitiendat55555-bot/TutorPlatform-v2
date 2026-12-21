import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/subject_style.dart';

void main() {
  // Tên môn để \u escape: test cũng chịu luật không viết chuỗi tiếng Việt.
  final cases = <String, IconData>{
    'Toán': AppIcons.mathOperations,
    'Vật lý': AppIcons.atom,
    'Hóa học': AppIcons.flask,
    'Ngữ văn': AppIcons.penNib,
    'Địa lý': AppIcons.globeHemisphereEast,
    'Lịch sử': AppIcons.scroll,
    'Tin học': AppIcons.hardDrives,
    'Lập trình': AppIcons.code,
    // Bắt nhầm chuỗi con trước đây: "thanh" chứa "anh", "tâm lý" chứa "ly".
    'Thanh nhạc': AppIcons.musicNotes,
    'Tâm lý học': AppIcons.bookOpenText,
  };

  // 12 môn trong seed demo (SeedData.Subjects).
  const seedSubjects = [
    'Toán',
    'Ngữ văn',
    'Tiếng Anh',
    'Vật lý',
    'Hoá học',
    'Sinh học',
    'Tin học',
    'Lịch sử',
    'Địa lý',
    'IELTS',
    'TOEIC',
    'Lập trình',
  ];

  Future<BuildContext> ctxFor(WidgetTester tester, ThemeData theme) async {
    late BuildContext ctx;
    await tester.pumpWidget(
      MaterialApp(
        theme: theme,
        home: Builder(
          builder: (c) {
            ctx = c;
            return const SizedBox();
          },
        ),
      ),
    );
    return ctx;
  }

  testWidgets('icon theo môn so theo từ nguyên vẹn', (tester) async {
    final ctx = await ctxFor(tester, buildLightTheme());
    for (final MapEntry(key: name, value: icon) in cases.entries) {
      expect(SubjectStyle.of(ctx, name).icon, icon, reason: name);
    }
  });

  testWidgets('Đợt 12: ngoại ngữ hiện chữ viết tắt, không dùng icon dịch', (
    tester,
  ) async {
    final ctx = await ctxFor(tester, buildLightTheme());
    expect(SubjectStyle.of(ctx, 'Tiếng Anh').glyph, 'Aa');
    expect(SubjectStyle.of(ctx, 'IELTS').glyph, 'IE');
    expect(SubjectStyle.of(ctx, 'TOEIC').glyph, 'TO');
    for (final name in seedSubjects) {
      expect(
        SubjectStyle.of(ctx, name).icon,
        isNot(AppIcons.translate),
        reason: name,
      );
    }
  });

  testWidgets('Đợt 12: mỗi môn trong seed một màu riêng', (tester) async {
    final ctx = await ctxFor(tester, buildLightTheme());
    final hues = {for (final n in seedSubjects) SubjectStyle.of(ctx, n).hue};
    expect(hues, hasLength(seedSubjects.length));
    expect(hues, isNot(contains(SubjectHue.other)));
  });

  double contrast(Color a, Color b) {
    final la = a.computeLuminance();
    final lb = b.computeLuminance();
    final hi = la > lb ? la : lb;
    final lo = la > lb ? lb : la;
    return (hi + 0.05) / (lo + 0.05);
  }

  testWidgets('màu môn đủ tương phản ≥ 3:1 với nền ô ở cả hai chế độ', (
    tester,
  ) async {
    for (final theme in [buildLightTheme(), buildDarkTheme()]) {
      // Lấy nền từ ThemeData: Theme.of đang chuyển cảnh (AnimatedTheme).
      final page = theme.scaffoldBackgroundColor;
      for (final h in SubjectHue.values) {
        final c = h.of(theme.brightness);
        // Ô môn: nền là màu môn 13% trên nền trang.
        final tile = Color.alphaBlend(c.withValues(alpha: 0.13), page);
        expect(
          contrast(c, tile),
          greaterThanOrEqualTo(3),
          reason: '${h.name} ${theme.brightness}',
        );
      }
    }
  });
}
