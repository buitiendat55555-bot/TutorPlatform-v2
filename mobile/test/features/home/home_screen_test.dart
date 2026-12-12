import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

TestBackend _backend() => TestBackend()
  ..on(
    'GET /api/catalog/subjects',
    (_) => jsonBody([subjectJson('s-toan', 'Toán', 'toan')]),
  )
  ..on('GET /api/catalog/grade-levels', (_) => jsonBody(<Object?>[]))
  ..on('GET /api/tutors', (_) => jsonBody(paged([tutorSummaryJson()])));

void main() {
  testWidgets('ô tìm kiếm đủ vùng chạm tối thiểu 48dp', (tester) async {
    await pumpApp(tester, backend: _backend());

    final size = tester.getSize(find.byType(TextField));
    expect(size.height, greaterThanOrEqualTo(48));
  });

  testWidgets('màn hình đầu đạt hướng dẫn trợ năng của Flutter', (
    tester,
  ) async {
    final handle = tester.ensureSemantics();
    await pumpApp(tester, backend: _backend());

    await expectLater(tester, meetsGuideline(androidTapTargetGuideline));
    await expectLater(tester, meetsGuideline(labeledTapTargetGuideline));
    await expectLater(tester, meetsGuideline(textContrastGuideline));
    handle.dispose();
  });

  testWidgets('theo chế độ tối của hệ điều hành thì dùng nền tối', (
    tester,
  ) async {
    await pumpApp(tester, backend: _backend(), brightness: Brightness.dark);

    final context = tester.element(find.byType(Scaffold).first);
    final theme = Theme.of(context);
    expect(theme.brightness, Brightness.dark);
    expect(theme.scaffoldBackgroundColor, const Color(0xFF0E1613));
  });
}
