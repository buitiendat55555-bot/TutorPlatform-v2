// Đợt 13: icon launcher từng là logo Flutter mặc định (xanh da trời). Icon
// đúng là logo Gia Sư Việt (nền xanh bảng), sinh bằng test/tools/launcher_icon_test.dart.
import 'dart:io';
import 'dart:ui' as ui;

import 'package:flutter_test/flutter_test.dart';

void main() {
  const sizes = {
    'mdpi': 48,
    'hdpi': 72,
    'xhdpi': 96,
    'xxhdpi': 144,
    'xxxhdpi': 192,
  };

  for (final MapEntry(key: density, value: px) in sizes.entries) {
    test('ic_launcher $density là logo Gia Sư Việt ($px px)', () async {
      final bytes = File(
        'android/app/src/main/res/mipmap-$density/ic_launcher.png',
      ).readAsBytesSync();
      final codec = await ui.instantiateImageCodec(bytes);
      final image = (await codec.getNextFrame()).image;
      expect(image.width, px);
      expect(image.height, px);
      final data = (await image.toByteData())!;
      // Điểm ở mép trái, giữa chiều cao: nền xanh bảng (G trội hơn R và B).
      final x = (px * 0.08).round();
      final y = px ~/ 2;
      final i = (y * px + x) * 4;
      final (r, g, b, a) = (
        data.getUint8(i),
        data.getUint8(i + 1),
        data.getUint8(i + 2),
        data.getUint8(i + 3),
      );
      expect(a, greaterThan(200), reason: 'không trong suốt');
      expect(g, greaterThan(r), reason: 'xanh bảng: G > R');
      expect(
        g,
        greaterThan(b),
        reason: 'xanh bảng: G > B (logo Flutter có B trội)',
      );
    });
  }
}
