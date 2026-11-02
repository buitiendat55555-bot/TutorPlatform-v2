import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/app.dart';
import 'package:tutorplatform/core/l10n/strings_vi.dart';

Future<void> _pumpApp(WidgetTester tester) async {
  await tester.pumpWidget(const ProviderScope(child: TutorPlatformApp()));
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('bấm "Tìm gia sư" hiện SnackBar báo sắp ra mắt', (tester) async {
    await _pumpApp(tester);

    expect(find.byType(SnackBar), findsNothing);

    await tester.tap(
      find.widgetWithText(FilledButton, StringsVi.homeFindTutor),
    );
    await tester.pump();

    expect(find.byType(SnackBar), findsOneWidget);
    expect(find.text(StringsVi.homeComingSoon), findsOneWidget);
  });

  testWidgets('nút chính đủ vùng chạm tối thiểu 48dp', (tester) async {
    await _pumpApp(tester);

    final size = tester.getSize(
      find.widgetWithText(FilledButton, StringsVi.homeFindTutor),
    );
    expect(size.height, greaterThanOrEqualTo(48));
  });

  testWidgets('màn hình đầu đạt hướng dẫn trợ năng của Flutter', (
    tester,
  ) async {
    final handle = tester.ensureSemantics();
    await _pumpApp(tester);

    await expectLater(tester, meetsGuideline(androidTapTargetGuideline));
    await expectLater(tester, meetsGuideline(labeledTapTargetGuideline));
    await expectLater(tester, meetsGuideline(textContrastGuideline));
    handle.dispose();
  });

  testWidgets('theo chế độ tối của hệ điều hành thì dùng nền tối', (
    tester,
  ) async {
    tester.platformDispatcher.platformBrightnessTestValue = Brightness.dark;
    addTearDown(tester.platformDispatcher.clearPlatformBrightnessTestValue);

    await _pumpApp(tester);

    final context = tester.element(find.text(StringsVi.appName));
    final theme = Theme.of(context);
    expect(theme.brightness, Brightness.dark);
    expect(theme.scaffoldBackgroundColor, const Color(0xFF14171A));
  });
}
