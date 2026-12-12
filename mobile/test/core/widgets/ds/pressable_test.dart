import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/pressable.dart';

/// Đợt 12: chạm vào thẻ đục phải thấy phản hồi (lớp phủ đổi màu phía trên
/// nội dung), kể cả khi bật "giảm chuyển động".
Widget _app({required bool reduce, VoidCallback? onTap}) => MaterialApp(
  theme: buildLightTheme(),
  home: MediaQuery(
    data: MediaQueryData(disableAnimations: reduce),
    child: Scaffold(
      body: Center(
        child: Pressable(
          onTap: onTap ?? () {},
          child: const ColoredBox(
            color: Colors.white,
            child: SizedBox(width: 200, height: 80),
          ),
        ),
      ),
    ),
  ),
);

double _overlayOpacity(WidgetTester tester) =>
    tester.widget<AnimatedOpacity>(find.byKey(Pressable.overlayKey)).opacity;

void main() {
  for (final reduce in [false, true]) {
    testWidgets('nhấn giữ ⇒ lớp phủ hiện trên thẻ đục (giảm chuyển động: '
        '$reduce)', (tester) async {
      await tester.pumpWidget(_app(reduce: reduce));
      expect(_overlayOpacity(tester), 0);

      final g = await tester.startGesture(
        tester.getCenter(find.byType(Pressable)),
      );
      await tester.pump(const Duration(milliseconds: 200));
      expect(_overlayOpacity(tester), 1);
      final scale = tester.widget<AnimatedScale>(find.byType(AnimatedScale));
      expect(scale.scale, reduce ? 1 : lessThan(1));
      if (reduce) {
        final op = tester.widget<AnimatedOpacity>(
          find.byKey(Pressable.overlayKey),
        );
        expect(op.duration, Duration.zero);
      }

      await g.up();
      await tester.pumpAndSettle();
      expect(_overlayOpacity(tester), 0);
    });
  }

  testWidgets('giữ nguyên kích thước con (không nới ràng buộc)', (
    tester,
  ) async {
    await tester.pumpWidget(
      MaterialApp(
        home: Align(
          alignment: Alignment.topLeft,
          child: SizedBox(
            width: 300,
            height: 100,
            child: Pressable(
              onTap: () {},
              child: const ColoredBox(color: Colors.red),
            ),
          ),
        ),
      ),
    );
    expect(
      tester
          .getSize(
            find
                .descendant(
                  of: find.byType(Pressable),
                  matching: find.byType(ColoredBox),
                )
                .first,
          )
          .width,
      300,
    );
  });
}
