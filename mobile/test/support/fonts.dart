import 'package:flutter/services.dart';

/// Nạp font thật (Be Vietnam Pro, Patrick Hand, Phosphor) cho ảnh chụp:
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
    'assets/fonts/be_vietnam_pro/BeVietnamPro-ExtraBold.ttf',
  ]);
  await load('PatrickHand', [
    'assets/fonts/patrick_hand/PatrickHand-Regular.ttf',
  ]);
  await load('NotoSansMath', [
    'assets/fonts/noto_sans_math/NotoSansMath-Regular.ttf',
  ]);
  await load('packages/phosphor_flutter/PhosphorRegular', [
    'packages/phosphor_flutter/lib/fonts/Phosphor.ttf',
  ]);
  await load('packages/phosphor_flutter/PhosphorFill', [
    'packages/phosphor_flutter/lib/fonts/Phosphor-Fill.ttf',
  ]);
  // Font KaTeX của flutter_math_fork (công thức toán trong câu trả lời AI).
  const katex = 'packages/flutter_math_fork/lib/katex_fonts/fonts';
  const families = {
    'KaTeX_AMS': ['Regular'],
    'KaTeX_Caligraphic': ['Regular', 'Bold'],
    'KaTeX_Fraktur': ['Regular', 'Bold'],
    'KaTeX_Main': ['Regular', 'Italic', 'Bold', 'BoldItalic'],
    'KaTeX_Math': ['Italic', 'BoldItalic'],
    'KaTeX_SansSerif': ['Regular', 'Italic', 'Bold'],
    'KaTeX_Script': ['Regular'],
    'KaTeX_Size1': ['Regular'],
    'KaTeX_Size2': ['Regular'],
    'KaTeX_Size3': ['Regular'],
    'KaTeX_Size4': ['Regular'],
    'KaTeX_Typewriter': ['Regular'],
  };
  for (final MapEntry(key: family, value: styles) in families.entries) {
    await load('packages/flutter_math_fork/$family', [
      for (final s in styles) '$katex/$family-$s.ttf',
    ]);
  }
}
