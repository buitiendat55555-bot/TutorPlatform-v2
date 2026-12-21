import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_ai.dart';
import '../../support/fonts.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

/// Đợt 11 (docs/design/DINH-HUONG-GIAO-DIEN.md mục 9): màn nhỏ 360x800 với
/// chữ phóng to 1.3 — không lỗi tràn ở cả sáng lẫn tối. Lỗi bố cục
/// (RenderFlex overflow) làm test đỏ ngay.
///
/// Bộ đầy đủ 27 màn chạy bằng bộ ảnh Đợt 11 với cờ cỡ chữ:
///   bash scripts/test.sh --run-skipped --tags screenshots \
///     --dart-define=SHOT_TEXT_PCT=130 test/screenshots/dot11_screenshots_test.dart
void main() {
  // Font thật (Be Vietnam Pro): Ahem mặc định rộng hơn chữ thật rất nhiều.
  setUpAll(loadAppFonts);

  Future<void> open(
    WidgetTester tester,
    TestBackend backend,
    String location,
    Brightness brightness,
  ) async {
    tester.platformDispatcher.textScaleFactorTestValue = 1.3;
    addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
    await pumpApp(
      tester,
      backend: backend,
      location: location,
      brightness: brightness,
      size: const Size(360, 800),
    );
  }

  for (final brightness in Brightness.values) {
    group('360x800, chữ 1.3 (${brightness.name})', () {
      testApp('trang chủ khách', (tester) async {
        await open(tester, aiBackend(), '/', brightness);
        expect(tester.takeException(), isNull);
      });

      testApp('đăng nhập', (tester) async {
        await open(tester, TestBackend(), '/dang-nhap', brightness);
        expect(tester.takeException(), isNull);
        expect(find.text('Đăng nhập'), findsWidgets);
      });

      testApp('đăng ký', (tester) async {
        await open(tester, TestBackend(), '/dang-ky', brightness);
        expect(tester.takeException(), isNull);
      });

      testApp('trợ giảng AI (lưới công cụ)', (tester) async {
        await open(tester, aiBackend(), '/tro-giang', brightness);
        expect(tester.takeException(), isNull);
        expect(find.text('Công cụ học'), findsOneWidget);
      });

      testApp('tài khoản', (tester) async {
        await open(tester, aiBackend(), '/tai-khoan', brightness);
        expect(tester.takeException(), isNull);
      });
    });
  }
}
