import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/widgets/stage_switcher.dart';

/// Đợt 5: chuyển bước dùng chung — có chuyển động thì hai bước chồng nhau
/// trong 220ms rồi bước cũ biến mất, vị trí nội dung giống hệt khi không có
/// chuyển động; "giảm chuyển động" thì đổi ngay.
void main() {
  Widget host(Object stage, {bool reduce = false}) => MediaQuery(
    data: MediaQueryData(disableAnimations: reduce),
    child: Directionality(
      textDirection: TextDirection.ltr,
      child: StageSwitcher(
        stageKey: stage,
        child: SingleChildScrollView(
          child: Column(
            children: [
              const SizedBox(width: 200, height: 200),
              Text('$stage', key: const Key('t')),
            ],
          ),
        ),
      ),
    ),
  );

  /// Bước đang bị chặn chạm (bước rời đi). Scrollable có IgnorePointer riêng
  /// nhưng không bật khi không kéo.
  final ignoring = find.byWidgetPredicate(
    (w) => w is IgnorePointer && w.ignoring,
  );

  testWidgets('chuyển mượt: hai bước chồng nhau rồi chỉ còn bước mới', (
    tester,
  ) async {
    await tester.pumpWidget(host('a', reduce: true));
    final still = tester.getCenter(find.byKey(const Key('t')));

    await tester.pumpWidget(host('a'));
    await tester.pumpWidget(host('b'));
    // Khung đầu: bước mới thấp hơn đúng 8px rồi nâng dần lên.
    expect(
      tester.getCenter(find.text('b')),
      still + const Offset(0, StageSwitcher.rise),
    );
    await tester.pump(StageSwitcher.duration ~/ 2);
    expect(find.text('a'), findsOneWidget);
    expect(find.text('b'), findsOneWidget);
    final mid = tester.getCenter(find.text('b')).dy - still.dy;
    expect(mid, inExclusiveRange(0, StageSwitcher.rise));
    // Bước cũ (đang rời đi) không nhận chạm; bước mới nhận.
    expect(find.descendant(of: ignoring, matching: find.text('a')), findsOne);
    expect(
      find.descendant(of: ignoring, matching: find.text('b')),
      findsNothing,
    );

    await tester.pumpAndSettle();
    expect(find.text('a'), findsNothing);
    // Cùng chỗ với khi không có chuyển động (không lệch do Stack).
    expect(tester.getCenter(find.text('b')), still);
    expect(ignoring, findsNothing);
  });

  testWidgets('giảm chuyển động: đổi ngay, không chồng hai bước', (
    tester,
  ) async {
    await tester.pumpWidget(host('a', reduce: true));
    await tester.pumpWidget(host('b', reduce: true));
    expect(find.text('a'), findsNothing);
    expect(find.text('b'), findsOneWidget);
  });
}
