import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_colors.dart';
import 'package:tutorplatform/core/theme/app_transitions.dart';
import 'package:tutorplatform/core/theme/theme_mode_controller.dart';

import '../../support/fake_http.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

TestBackend _signedIn() =>
    TestBackend(refreshToken: 'rt', role: 'Student')
      ..refreshHandler = (o) => jsonBody(authJson(roles: ['Student']));

Color _background(WidgetTester tester) =>
    Theme.of(tester.element(find.byType(Scaffold).first))
        .scaffoldBackgroundColor;

void main() {
  group('Chế độ sáng/tối', () {
    testWidgets('mặc định theo máy; chọn Tối ⇒ đổi ngay và lưu lại', (
      tester,
    ) async {
      final backend = _signedIn();
      final c = await pumpApp(tester, backend: backend, location: '/tai-khoan');
      expect(c.read(themeModeProvider), ThemeMode.system);
      expect(_background(tester), AppColors.light.background);

      await tester.ensureVisible(find.text('Tối'));
      await tester.tap(find.text('Tối'));
      await tester.pumpAndSettle();

      expect(c.read(themeModeProvider), ThemeMode.dark);
      expect(backend.themeStore.value, ThemeMode.dark);
      expect(_background(tester), AppColors.dark.background);

      await tester.tap(find.text('Sáng'));
      await tester.pumpAndSettle();
      expect(backend.themeStore.value, ThemeMode.light);
      expect(_background(tester), AppColors.light.background);
    });

    testWidgets('mở app lần sau ⇒ dùng lựa chọn đã lưu, kể cả máy đang sáng', (
      tester,
    ) async {
      final backend = _signedIn()..themeStore.value = ThemeMode.dark;
      final c = await pumpApp(tester, backend: backend, location: '/tai-khoan');
      expect(c.read(themeModeProvider), ThemeMode.dark);
      expect(_background(tester), AppColors.dark.background);
    });

    testWidgets('chọn "Theo máy" ⇒ theo độ sáng hệ điều hành', (tester) async {
      final backend = _signedIn()..themeStore.value = ThemeMode.light;
      await pumpApp(
        tester,
        backend: backend,
        location: '/tai-khoan',
        brightness: Brightness.dark,
      );
      expect(_background(tester), AppColors.light.background);
      await tester.ensureVisible(find.text('Theo máy'));
      await tester.tap(find.text('Theo máy'));
      await tester.pumpAndSettle();
      expect(_background(tester), AppColors.dark.background);
    });
  });

  group('TabFadeThrough', () {
    Widget host(int index, {bool reduce = false}) => MaterialApp(
      home: Builder(
        builder: (context) => MediaQuery(
          data: MediaQuery.of(context).copyWith(disableAnimations: reduce),
          child: TabFadeThrough(index: index, child: Text('tab $index')),
        ),
      ),
    );

    double opacity(WidgetTester tester) => tester
        .widget<FadeTransition>(
          find.descendant(
            of: find.byType(TabFadeThrough),
            matching: find.byType(FadeTransition),
          ),
        )
        .opacity
        .value;

    testWidgets('đổi tab ⇒ mờ dần vào trong ~200ms', (tester) async {
      await tester.pumpWidget(host(0));
      expect(opacity(tester), 1);
      await tester.pumpWidget(host(1));
      await tester.pump(const Duration(milliseconds: 20));
      expect(opacity(tester), lessThan(1));
      await tester.pump(const Duration(milliseconds: 250));
      expect(opacity(tester), 1);
    });

    testWidgets('giảm chuyển động ⇒ đổi ngay', (tester) async {
      await tester.pumpWidget(host(0, reduce: true));
      await tester.pumpWidget(host(1, reduce: true));
      await tester.pump(const Duration(milliseconds: 20));
      expect(opacity(tester), 1);
    });
  });
}
