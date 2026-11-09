import 'package:flutter/services.dart';

/// Nạp font thật (Be Vietnam Pro, Lora, Phosphor) cho ảnh chụp màn hình:
/// mặc định `flutter test` dùng font Ahem nên ảnh không đọc được.
Future<void> loadAppFonts() async {
  Future<void> load(String family, List<String> assets) async {
    final loader = FontLoader(family);
    for (final asset in assets) {
      loader.addFont(rootBundle.load(asset));
    }
    await loader.load();
  }

  await load('BeVietnamPro', [
    'assets/fonts/be_vietnam_pro/BeVietnamPro-Regular.ttf',
    'assets/fonts/be_vietnam_pro/BeVietnamPro-Medium.ttf',
    'assets/fonts/be_vietnam_pro/BeVietnamPro-SemiBold.ttf',
    'assets/fonts/be_vietnam_pro/BeVietnamPro-Bold.ttf',
  ]);
  await load('Lora', ['assets/fonts/lora/Lora-VariableFont_wght.ttf']);
  await load('packages/phosphor_flutter/PhosphorRegular', [
    'packages/phosphor_flutter/lib/fonts/Phosphor.ttf',
  ]);
  await load('packages/phosphor_flutter/PhosphorFill', [
    'packages/phosphor_flutter/lib/fonts/Phosphor-Fill.ttf',
  ]);
}
