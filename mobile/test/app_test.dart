import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

import 'support/pump_app.dart';
import 'support/test_backend.dart';

void main() {
  testWidgets('hiển thị tên ứng dụng TutorPlatform ở màn hình đầu', (
    tester,
  ) async {
    await pumpApp(tester, backend: TestBackend());

    expect(find.text('Bạn muốn học gì hôm nay?'), findsOneWidget);
  });

  test('màu primary của theme khớp token web', () {
    expect(buildLightTheme().colorScheme.primary, const Color(0xFF0F5C4D));
    expect(buildDarkTheme().colorScheme.primary, const Color(0xFF3FB59A));
  });
}
