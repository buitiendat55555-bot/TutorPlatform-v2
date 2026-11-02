import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/app.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

void main() {
  testWidgets('hiển thị tên ứng dụng TutorPlatform ở màn hình đầu', (
    tester,
  ) async {
    await tester.pumpWidget(const ProviderScope(child: TutorPlatformApp()));
    await tester.pumpAndSettle();

    expect(find.text('TutorPlatform'), findsOneWidget);
  });

  test('màu primary của theme khớp token web', () {
    expect(buildLightTheme().colorScheme.primary, const Color(0xFF0F5C4D));
    expect(buildDarkTheme().colorScheme.primary, const Color(0xFF3FB59A));
  });
}
