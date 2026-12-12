// Sinh icon launcher Android từ chính logo của app (BrandMark, CustomPainter).
// Đợt 13: trước đây ic_launcher vẫn là logo Flutter mặc định từ lúc khởi tạo
// dự án ⇒ màn hình chính và màn khởi động Android 12+ hiện logo Flutter.
//
// Chạy lại khi đổi logo:
//   flutter test --run-skipped --tags tool test/tools/launcher_icon_test.dart
@Tags(['tool'])
library;

import 'dart:io';
import 'dart:ui' as ui;

import 'package:flutter/material.dart';
import 'package:flutter/rendering.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/brand_logo.dart';

const _densities = {
  'mdpi': 48,
  'hdpi': 72,
  'xhdpi': 96,
  'xxhdpi': 144,
  'xxxhdpi': 192,
};

void main() {
  testWidgets('sinh mipmap-*/ic_launcher.png từ BrandMark', (tester) async {
    final key = GlobalKey();
    await tester.pumpWidget(
      MaterialApp(
        theme: buildLightTheme(),
        debugShowCheckedModeBanner: false,
        home: Center(
          child: RepaintBoundary(
            key: key,
            child: const BrandMark(size: 192),
          ),
        ),
      ),
    );
    await tester.pump();
    final boundary =
        key.currentContext!.findRenderObject()! as RenderRepaintBoundary;
    await tester.runAsync(() async {
      for (final MapEntry(key: density, value: px) in _densities.entries) {
        final image = await boundary.toImage(pixelRatio: px / 192);
        final bytes = await image.toByteData(format: ui.ImageByteFormat.png);
        File(
          'android/app/src/main/res/mipmap-$density/ic_launcher.png',
        ).writeAsBytesSync(bytes!.buffer.asUint8List());
        image.dispose();
      }
    });
  });
}
