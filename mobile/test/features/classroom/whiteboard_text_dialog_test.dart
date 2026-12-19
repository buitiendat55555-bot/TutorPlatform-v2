import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/whiteboard_view.dart';

import '../../support/live_quiz_fixtures.dart';
import '../../support/pump_app.dart';

/// Đợt 13 — lỗi do kịch bản demo tự động trên máy ảo tìm ra: hộp thoại "Nhập
/// chữ" của bảng trắng huỷ TextEditingController ngay khi `showDialog` trả về,
/// trong khi TextField vẫn còn được dựng trong hiệu ứng đóng hộp thoại ⇒
/// "A TextEditingController was used after being disposed" (màn đỏ ở debug).
void main() {
  Future<void> openTextDialog(WidgetTester tester) async {
    await tester.tap(find.text('Bảng trắng').first);
    await pumpFrames(tester);
    await tester.tap(find.byTooltip('Chữ'));
    await pumpFrames(tester);
    await tester.tap(find.bySemanticsLabel('Bảng trắng cộng tác'));
    await pumpFrames(tester);
    expect(find.text('Nhập chữ'), findsOneWidget);
  }

  testApp('bấm "Thêm": đóng hộp thoại không lỗi, chữ được gửi lên bảng', (
    tester,
  ) async {
    final h = await enterRoom(tester, role: 'Tutor');
    await openTextDialog(tester);

    await tester.enterText(
      find.descendant(
        of: find.byType(AlertDialog),
        matching: find.byType(TextField),
      ),
      'Δ = b² − 4ac',
    );
    await tester.tap(find.text('Thêm'));
    // Chạy hết hiệu ứng đóng hộp thoại (lúc lỗi cũ xảy ra).
    for (var i = 0; i < 20; i++) {
      await tester.pump(const Duration(milliseconds: 50));
    }

    expect(tester.takeException(), isNull);
    expect(find.text('Nhập chữ'), findsNothing);
    final draws = h.hub.invocations.where((i) => i.method == 'DrawStroke');
    expect(draws, isNotEmpty);
    expect(draws.last.args.toString(), contains('Δ = b² − 4ac'));
  });

  testApp('bấm "Huỷ": đóng hộp thoại không lỗi, không vẽ gì', (tester) async {
    final h = await enterRoom(tester, role: 'Tutor');
    await openTextDialog(tester);

    await tester.tap(find.text('Huỷ'));
    for (var i = 0; i < 20; i++) {
      await tester.pump(const Duration(milliseconds: 50));
    }

    expect(tester.takeException(), isNull);
    expect(find.text('Nhập chữ'), findsNothing);
    expect(h.hub.invocations.where((i) => i.method == 'DrawStroke'), isEmpty);
  });

  test('Đợt 17: boardMath đổi số mũ/chỉ số, giữ dấu cách thường', () {
    expect(boardMath('x^2 - 5x + 6 = 0'), 'x² - 5x + 6 = 0');
    expect(boardMath('x1 + x2 = 5'), 'x₁ + x₂ = 5');
    expect(boardMath('Δ = b² − 4ac'), 'Δ = b² − 4ac');
  });

  testApp('Đợt 17: chèn ký hiệu toán tại con trỏ, xem trước, gửi chữ đã đổi', (
    tester,
  ) async {
    final h = await enterRoom(tester, role: 'Tutor');
    await openTextDialog(tester);
    final field = find.descendant(
      of: find.byType(AlertDialog),
      matching: find.byType(TextField),
    );
    await tester.enterText(field, 'x^2 = 4 ⇒ x = 2');
    await tester.pump();
    expect(find.text('Lên bảng: x² = 4 ⇒ x = 2'), findsOneWidget);

    // Đặt con trỏ ngay sau "x = " rồi chèn "±".
    final controller = tester.widget<TextField>(field).controller!;
    controller.selection = const TextSelection.collapsed(offset: 14);
    await tester.tap(find.bySemanticsLabel('Chèn ±'));
    await tester.pump();
    expect(controller.text, 'x^2 = 4 ⇒ x = ±2');

    await tester.tap(find.text('Thêm'));
    for (var i = 0; i < 20; i++) {
      await tester.pump(const Duration(milliseconds: 50));
    }
    final draws = h.hub.invocations.where((i) => i.method == 'DrawStroke');
    expect(draws.last.args.toString(), contains('x² = 4 ⇒ x = ±2'));
  });
}
