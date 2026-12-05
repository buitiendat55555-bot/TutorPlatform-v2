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

  testWidgets('chuyển mượt: hai bước chồng nhau rồi chỉ còn bước mới', (
    tester,
  ) async {
    await tester.pumpWidget(host('a', reduce: true));
    final still = tester.getCenter(find.byKey(const Key('t')));

    await tester.pumpWidget(host('a'));
    await tester.pumpWidget(host('b'));
    await tester.pump(StageSwitcher.duration ~/ 2);
    expect(find.text('a'), findsOneWidget);
    expect(find.text('b'), findsOneWidget);
    await tester.pumpAndSettle();
    expect(find.text('a'), findsNothing);
    // Cùng chỗ với khi không có chuyển động (không lệch do Stack).
    expect(tester.getCenter(find.text('b')), still);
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
