// Đợt 13: icon launcher từng là logo Flutter mặc định (xanh da trời). Icon
// đúng là logo Gia Sư Việt (nền xanh bảng), sinh bằng test/tools/launcher_icon_test.dart.
// Đợt 16: logo mới (vở mở + bóng nói vàng mai), icon adaptive + đơn sắc, màn
// khởi động Android 12+ và trước 12 dùng logo, widget có logo.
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
      // Đợt 16: bóng nói vàng mai ở nửa trên (giữa ngang, y = 8/48).
      final j = ((px * 8 / 48).round() * px + px ~/ 2) * 4;
      expect(data.getUint8(j), greaterThan(200), reason: 'vàng: R cao');
      expect(data.getUint8(j + 1), greaterThan(140), reason: 'vàng: G vừa');
      expect(data.getUint8(j + 2), lessThan(90), reason: 'vàng: B thấp');
    });
  }

  String res(String path) =>
      File('android/app/src/main/res/$path').readAsStringSync();

  test('icon adaptive có lớp nền, lớp trước và bản đơn sắc', () {
    final xml = res('mipmap-anydpi-v26/ic_launcher.xml');
    expect(xml, contains('@color/ic_launcher_background'));
    expect(xml, contains('@drawable/ic_launcher_foreground'));
    expect(xml, contains('<monochrome'));
    expect(res('values/ic_launcher_colors.xml'), contains('#1E8A6E'));
    expect(res('drawable/ic_launcher_foreground.xml'), contains('#F4B400'));
  });

  test('màn khởi động dùng logo (Android 12+ và máy cũ)', () {
    for (final v in ['values-v31', 'values-night-v31']) {
      final xml = res('$v/styles.xml');
      expect(xml, contains('windowSplashScreenAnimatedIcon'));
      expect(xml, contains('@drawable/ic_launcher_foreground'));
    }
    for (final d in ['drawable', 'drawable-v21']) {
      expect(
        res('$d/launch_background.xml'),
        contains('@drawable/ic_brand_mark'),
      );
    }
  });

  test('widget "Buổi học tới" có logo', () {
    expect(
      res('layout/next_session_widget.xml'),
      contains('@drawable/ic_brand_mark'),
    );
  });
}
