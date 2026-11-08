import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

const _findTutor = 'Tìm gia sư';

void main() {
  testWidgets('bấm "Tìm gia sư" hiện SnackBar báo sắp ra mắt', (tester) async {
    await pumpApp(tester, backend: TestBackend());

    expect(find.byType(SnackBar), findsNothing);

    await tester.tap(find.widgetWithText(FilledButton, _findTutor));
    await tester.pump();

    expect(find.byType(SnackBar), findsOneWidget);
    expect(
      find.text('Tính năng tìm gia sư đang được xây dựng.'),
      findsOneWidget,
    );
  });

  testWidgets('nút chính đủ vùng chạm tối thiểu 48dp', (tester) async {
    await pumpApp(tester, backend: TestBackend());

    final size = tester.getSize(find.widgetWithText(FilledButton, _findTutor));
    expect(size.height, greaterThanOrEqualTo(48));
  });

  testWidgets('màn hình đầu đạt hướng dẫn trợ năng của Flutter', (
    tester,
  ) async {
    final handle = tester.ensureSemantics();
    await pumpApp(tester, backend: TestBackend());

    await expectLater(tester, meetsGuideline(androidTapTargetGuideline));
    await expectLater(tester, meetsGuideline(labeledTapTargetGuideline));
    await expectLater(tester, meetsGuideline(textContrastGuideline));
    handle.dispose();
  });

  testWidgets('theo chế độ tối của hệ điều hành thì dùng nền tối', (
    tester,
  ) async {
    await pumpApp(tester, backend: TestBackend(), brightness: Brightness.dark);

    final context = tester.element(find.text('TutorPlatform'));
    final theme = Theme.of(context);
    expect(theme.brightness, Brightness.dark);
    expect(theme.scaffoldBackgroundColor, const Color(0xFF14171A));
  });
}
