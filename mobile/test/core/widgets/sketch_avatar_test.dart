import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/app_avatar.dart';
import 'package:tutorplatform/core/widgets/sketch_avatar.dart';

Widget _host(Widget child, {ThemeData? theme}) => MaterialApp(
  theme: theme ?? buildLightTheme(),
  home: Scaffold(body: Center(child: child)),
);

SketchAvatarPainter _painterOf(WidgetTester tester) =>
    tester
            .widget<CustomPaint>(
              find.descendant(
                of: find.byType(SketchAvatar),
                matching: find.byType(CustomPaint),
              ),
            )
            .painter!
        as SketchAvatarPainter;

void main() {
  test('băm ổn định: cùng tên cùng số, khác tên khác số', () {
    expect(
      SketchAvatar.stableHash('nguyễn thị lan'),
      SketchAvatar.stableHash('nguyễn thị lan'),
    );
    expect(
      SketchAvatar.stableHash('nguyễn thị lan'),
      isNot(SketchAvatar.stableHash('trần văn minh')),
    );
  });

  testWidgets('chưa có ảnh + có tên ⇒ chân dung vẽ tay, không có chữ cái', (
    tester,
  ) async {
    await tester.pumpWidget(
      _host(const AppAvatar(size: 64, semanticLabel: 'Nguyễn Thị Lan')),
    );
    expect(find.byType(SketchAvatar), findsOneWidget);
    // Luật hệ thống thiết kế: không phải chữ viết tắt.
    expect(find.byType(Text), findsNothing);
    expect(find.bySemanticsLabel('Nguyễn Thị Lan'), findsOneWidget);
  });

  testWidgets('không có tên ⇒ biểu tượng người như cũ', (tester) async {
    await tester.pumpWidget(_host(const AppAvatar(size: 64)));
    expect(find.byType(SketchAvatar), findsNothing);
    expect(find.byType(Icon), findsOneWidget);
  });

  testWidgets('cùng tên luôn cùng hình; 8 tên khác nhau ra nhiều kiểu', (
    tester,
  ) async {
    const names = [
      'Nguyễn Thị Lan',
      'Trần Văn Minh',
      'Lê Hoàng Nam',
      'Phạm Thu Hà',
      'Võ Quốc Bảo',
      'Đặng Mai Anh',
      'Bùi Đức Huy',
      'Hoàng Ngọc Trâm',
    ];
    final shirts = <Color>{};
    final styles = <int>{};
    for (final n in names) {
      await tester.pumpWidget(_host(SketchAvatar(seed: n, size: 64)));
      final a = _painterOf(tester);
      await tester.pumpWidget(_host(SketchAvatar(seed: '  $n ', size: 64)));
      final b = _painterOf(tester);
      expect(b.shirt, a.shirt, reason: n);
      expect(b.hairStyle, a.hairStyle, reason: n);
      shirts.add(a.shirt);
      styles.add(a.hairStyle);
    }
    expect(shirts.length, greaterThanOrEqualTo(4));
    expect(styles.length, greaterThanOrEqualTo(3));
  });
}
