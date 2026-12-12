import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/widgets/scroll_hint_tab_bar.dart';

Widget _app(double width) => MaterialApp(
  home: MediaQuery(
    data: MediaQueryData(size: Size(width, 600)),
    child: DefaultTabController(
      length: 4,
      child: Scaffold(
        appBar: AppBar(
          bottom: const ScrollHintTabBar(
            tabBar: TabBar(
              isScrollable: true,
              tabs: [
                Tab(text: 'Sắp tới'),
                Tab(text: 'Chờ xác nhận'),
                Tab(text: 'Đã xong'),
                Tab(text: 'Đã huỷ'),
              ],
            ),
          ),
        ),
      ),
    ),
  ),
);

void main() {
  testWidgets('màn hẹp: còn tab khuất bên phải ⇒ mép phải mờ; vuốt hết ⇒ '
      'mép trái mờ', (tester) async {
    tester.view
      ..physicalSize = const Size(320, 600)
      ..devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app(320));
    await tester.pumpAndSettle();
    final state = tester.state<ScrollHintTabBarState>(
      find.byType(ScrollHintTabBar),
    );
    expect(state.after, isTrue);
    expect(state.before, isFalse);
    expect(find.byType(ShaderMask), findsOneWidget);

    await tester.drag(find.text('Chờ xác nhận'), const Offset(-600, 0));
    await tester.pumpAndSettle();
    expect(state.before, isTrue);
    expect(state.after, isFalse);
  });

  testWidgets('màn rộng đủ chỗ ⇒ không mờ mép nào', (tester) async {
    tester.view
      ..physicalSize = const Size(1200, 600)
      ..devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app(1200));
    await tester.pumpAndSettle();
    final state = tester.state<ScrollHintTabBarState>(
      find.byType(ScrollHintTabBar),
    );
    expect(state.after, isFalse);
    expect(state.before, isFalse);
    expect(find.byType(ShaderMask), findsNothing);
  });
}
