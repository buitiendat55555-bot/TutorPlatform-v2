import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_colors.dart';

/// Tương phản WCAG 2.1 AA cho mọi cặp màu chữ/nền và icon/nền dùng trong app
/// (docs/design/DINH-HUONG-GIAO-DIEN.md mục 3): chữ thường ≥ 4.5:1, chữ lớn
/// và thành phần đồ hoạ có nghĩa ≥ 3:1.
double contrast(Color a, Color b) {
  final l1 = a.computeLuminance();
  final l2 = b.computeLuminance();
  final hi = l1 > l2 ? l1 : l2;
  final lo = l1 > l2 ? l2 : l1;
  return (hi + 0.05) / (lo + 0.05);
}

void main() {
  for (final (name, c) in [
    ('sáng', AppColors.light),
    ('tối', AppColors.dark),
  ]) {
    group('Tương phản ($name)', () {
      final text = <String, (Color, Color)>{
        'chữ chính / nền': (c.foreground, c.background),
        'chữ chính / thẻ': (c.foreground, c.surface),
        'chữ chính / vùng lõm': (c.foreground, c.surfaceAlt),
        'chữ chính / primarySoft': (c.foreground, c.primarySoft),
        'chữ phụ / nền': (c.muted, c.background),
        'chữ phụ / thẻ': (c.muted, c.surface),
        'chữ phụ / vùng lõm': (c.muted, c.surfaceAlt),
        'chữ trên nút chính': (c.primaryForeground, c.primary),
        'liên kết primary / nền': (c.primary, c.background),
        'liên kết primary / thẻ': (c.primary, c.surface),
        'primary / primarySoft (chip đã chọn)': (c.primary, c.primarySoft),
        'chữ trên vàng mai': (c.accentForeground, c.accent),
        'mực tím / thẻ': (c.ink, c.surface),
        'mực tím / nền': (c.ink, c.background),
        'lỗi / thẻ': (c.danger, c.surface),
        'thành công / thẻ': (c.success, c.surface),
        'cảnh báo / thẻ': (c.warning, c.surface),
        'snackbar (nền đảo)': (c.background, c.foreground),
        'chữ trên thẻ hero': (c.heroForeground, c.hero),
        'primary trên thẻ (nút trong thẻ hero)': (c.primary, c.surface),
      };
      for (final MapEntry(key: label, value: (fg, bg)) in text.entries) {
        test('$label ≥ 4.5:1', () {
          expect(
            contrast(fg, bg),
            greaterThanOrEqualTo(4.5),
            reason: '$label: ${contrast(fg, bg).toStringAsFixed(2)}',
          );
        });
      }

      final graphics = <String, (Color, Color)>{
        'viền ô nhập đang chọn (primary) / thẻ': (c.primary, c.surface),
        'thumb công tắc tắt (muted) / vùng lõm': (c.muted, c.surfaceAlt),
        'lỗi / nền': (c.danger, c.background),
      };
      for (final MapEntry(key: label, value: (fg, bg)) in graphics.entries) {
        test('$label ≥ 3:1', () {
          expect(contrast(fg, bg), greaterThanOrEqualTo(3));
        });
      }
    });
  }
}
