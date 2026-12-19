import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/widgets/status_bar_scrim.dart';

double _opacity(WidgetTester tester) => tester
    .widget<AnimatedOpacity>(find.byKey(const ValueKey('status-bar-scrim')))
    .opacity;

void main() {
  testWidgets(
    'Đợt 12: dải nền dưới thanh trạng thái chỉ hiện khi đã cuộn dọc',
    (tester) async {
      await tester.pumpWidget(
        MaterialApp(
          home: MediaQuery(
            data: const MediaQueryData(
              size: Size(400, 800),
              padding: EdgeInsets.only(top: 24),
              disableAnimations: true,
            ),
            child: Scaffold(
              body: StatusBarScrim(
                child: ListView(
                  children: [
                    SizedBox(
                      height: 80,
                      child: ListView(
                        key: const ValueKey('hang-ngang'),
                        scrollDirection: Axis.horizontal,
                        children: [
                          for (var i = 0; i < 20; i++)
                            const SizedBox(width: 80),
                        ],
                      ),
                    ),
                    for (var i = 0; i < 30; i++) const SizedBox(height: 100),
                  ],
                ),
              ),
            ),
          ),
        ),
      );
      expect(_opacity(tester), 0);
      expect(
        tester.getSize(find.byKey(const ValueKey('status-bar-scrim'))).height,
        24,
      );

      // Cuộn hàng ngang lồng bên trong: không bật dải.
      await tester.drag(
        find.byKey(const ValueKey('hang-ngang')),
        const Offset(-200, 0),
      );
      await tester.pump();
      expect(_opacity(tester), 0);

      await tester.drag(find.byType(ListView).first, const Offset(0, -300));
      await tester.pump();
      expect(_opacity(tester), 1);

      await tester.drag(find.byType(ListView).first, const Offset(0, 600));
      await tester.pumpAndSettle();
      expect(_opacity(tester), 0);
    },
  );
}
