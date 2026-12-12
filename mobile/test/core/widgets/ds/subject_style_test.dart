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
    'Tiếng Anh': AppIcons.translate,
    'Ngữ văn': AppIcons.penNib,
    'Địa lý': AppIcons.globeHemisphereEast,
    'Tin học': AppIcons.code,
    // Bắt nhầm chuỗi con trước đây: "thanh" chứa "anh", "tâm lý" chứa "ly".
    'Thanh nhạc': AppIcons.musicNotes,
    'Tâm lý học': AppIcons.bookOpenText,
  };

  testWidgets('icon theo môn so theo từ nguyên vẹn', (tester) async {
    late BuildContext ctx;
    await tester.pumpWidget(
      MaterialApp(
        theme: buildLightTheme(),
        home: Builder(
          builder: (c) {
            ctx = c;
            return const SizedBox();
          },
        ),
      ),
    );
    for (final MapEntry(key: name, value: icon) in cases.entries) {
      expect(SubjectStyle.of(ctx, name).icon, icon, reason: name);
    }
  });
}
