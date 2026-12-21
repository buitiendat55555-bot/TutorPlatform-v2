import 'dart:io';
import 'dart:typed_data';

import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';

/// Đợt 12: màn Bài ôn mất "Δ" vì Be Vietnam Pro không có chữ Hy Lạp/ký hiệu
/// toán. Mọi ký hiệu toán hay gặp phải có glyph ở font chính HOẶC font dự
/// phòng bundle trong app (không trông vào font hệ thống).
Set<int> _cmap(String path) {
  final b = ByteData.sublistView(File(path).readAsBytesSync());
  final tables = b.getUint16(4);
  var cmap = -1;
  for (var i = 0; i < tables; i++) {
    final o = 12 + i * 16;
    final tag = String.fromCharCodes([
      for (var k = 0; k < 4; k++) b.getUint8(o + k),
    ]);
    if (tag == 'cmap') cmap = b.getUint32(o + 8);
  }
  expect(cmap, isNot(-1), reason: '$path không có bảng cmap');
  final out = <int>{};
  final subtables = b.getUint16(cmap + 2);
  for (var i = 0; i < subtables; i++) {
    final off = cmap + b.getUint32(cmap + 4 + i * 8 + 4);
    switch (b.getUint16(off)) {
      case 4:
        final seg = b.getUint16(off + 6) ~/ 2;
        for (var s = 0; s < seg; s++) {
          final end = b.getUint16(off + 14 + s * 2);
          final start = b.getUint16(off + 16 + seg * 2 + s * 2);
          for (var c = start; c <= end && c != 0xFFFF; c++) {
            out.add(c);
          }
        }
      case 12:
        final groups = b.getUint32(off + 12);
        for (var g = 0; g < groups; g++) {
          final start = b.getUint32(off + 16 + g * 12);
          final end = b.getUint32(off + 20 + g * 12);
          for (var c = start; c <= end; c++) {
            out.add(c);
          }
        }
    }
  }
  return out;
}

/// Ký hiệu xuất hiện trong bài ôn, thẻ ôn, gợi ý bài tập, trợ giảng.
const _symbols = 'ΔΣΩΠΦΓΘΛ αβγδεθλμπσφω √∛∞≥≤≠≈±×÷∑∫∂∈∉∀∃⇒⇔→←∠°′″·⋅−∆ ²³¹½¼';

void main() {
  test('font dự phòng toán được khai trong kiểu chữ chung', () {
    expect(AppTypography.fallback, contains(AppTypography.mathFamily));
    final t = AppTypography.textTheme();
    for (final s in [t.bodyMedium, t.titleMedium, t.headlineSmall]) {
      expect(s!.fontFamilyFallback, AppTypography.fallback);
    }
    expect(AppTypography.hand(20).fontFamilyFallback, AppTypography.fallback);
  });

  test('mọi ký hiệu toán có glyph ở font chính hoặc font dự phòng', () {
    final main = _cmap('assets/fonts/be_vietnam_pro/BeVietnamPro-Regular.ttf');
    final math = _cmap('assets/fonts/noto_sans_math/NotoSansMath-Regular.ttf');
    final missing = [
      for (final r in _symbols.runes)
        if (r != 0x20 && !main.contains(r) && !math.contains(r))
          String.fromCharCode(r),
    ];
    expect(missing, isEmpty, reason: 'thiếu glyph: ${missing.join(' ')}');
    // Chứng cứ cho nguyên nhân gốc: font chính thật sự thiếu Δ.
    expect(main.contains('Δ'.runes.single), isFalse);
  });
}
