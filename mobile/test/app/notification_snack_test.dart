import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/realtime_gate.dart';

Future<void> _show(WidgetTester tester, {VoidCallback? onView}) async {
  await tester.pumpWidget(
    MaterialApp(
      home: Scaffold(
        body: Builder(
          builder: (context) => TextButton(
            onPressed: () => ScaffoldMessenger.of(context).showSnackBar(
              notificationSnackBar(
                title: 'Bài ôn đã sẵn sàng',
                viewLabel: 'Xem',
                onView: onView,
              ),
            ),
            child: const Text('hiện'),
          ),
        ),
      ),
    ),
  );
  await tester.tap(find.text('hiện'));
  await tester.pumpAndSettle();
}

void main() {
  // Đợt 19: snackbar có nút "Xem" không được nằm mãi đè nút ở đáy màn
  // (vd. "Gợi ý tiếp" của màn chụp bài tập).
  testWidgets('thông báo có nút Xem tự ẩn sau 5 giây', (tester) async {
    var opened = false;
    await _show(tester, onView: () => opened = true);
    expect(find.text('Bài ôn đã sẵn sàng'), findsOneWidget);
    expect(find.text('Xem'), findsOneWidget);

    await tester.pump(const Duration(seconds: 5));
    await tester.pumpAndSettle();

    expect(find.text('Bài ôn đã sẵn sàng'), findsNothing);
    expect(opened, isFalse);
  });

  testWidgets('bấm Xem trước khi hết giờ thì mở đích', (tester) async {
    var opened = false;
    await _show(tester, onView: () => opened = true);
    await tester.tap(find.text('Xem'));
    await tester.pumpAndSettle();
    expect(opened, isTrue);
  });

  testWidgets('thông báo không có đích: không có nút, vẫn tự ẩn', (
    tester,
  ) async {
    await _show(tester);
    expect(find.text('Xem'), findsNothing);
    await tester.pump(const Duration(seconds: 5));
    await tester.pumpAndSettle();
    expect(find.text('Bài ôn đã sẵn sàng'), findsNothing);
  });
}
