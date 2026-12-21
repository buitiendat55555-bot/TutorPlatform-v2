import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';
import 'package:tutorplatform/core/theme/edged_border.dart';

/// Giá trị lấy trực tiếp từ bảng token trong docs/design/DINH-HUONG-GIAO-DIEN.md
/// (mục 3), không đọc lại từ `AppColors` để phát hiện khi mã lệch khỏi đặc tả.
void main() {
  group('ColorScheme sáng khớp token "giấy vở"', () {
    final theme = buildLightTheme();
    final scheme = theme.colorScheme;

    test('brightness là light', () {
      expect(scheme.brightness, Brightness.light);
      expect(theme.brightness, Brightness.light);
    });

    test('nền, bề mặt, chữ, viền', () {
      expect(theme.scaffoldBackgroundColor, const Color(0xFFF4F6F3));
      expect(scheme.surface, const Color(0xFFFFFFFF));
      expect(scheme.onSurface, const Color(0xFF14201B));
      expect(scheme.onSurfaceVariant, const Color(0xFF566660));
      expect(scheme.outline, const Color(0xFFDAE2DD));
    });

    test('primary/onPrimary và error', () {
      expect(scheme.primary, const Color(0xFF0B6B55));
      expect(scheme.onPrimary, const Color(0xFFFFFFFF));
      expect(scheme.primaryContainer, const Color(0xFFDDF0E8));
      expect(scheme.error, const Color(0xFFC2352B));
    });

    test('ThemeExtension chứa màu nhận diện', () {
      final ext = theme.extension<AppColorsExtension>()!;
      expect(ext.accent, const Color(0xFFF5B300));
      expect(ext.ink, const Color(0xFF5B3FC4));
      expect(ext.primaryStrong, const Color(0xFF064A3A));
      expect(ext.surfaceAlt, const Color(0xFFEAEFEB));
      expect(ext.gridLine, const Color(0xFFE2E0F0));
      expect(ext.marginLine, const Color(0xFFF0B9B0));
      expect(ext.success, const Color(0xFF1F7A4A));
      expect(ext.warning, const Color(0xFFA0600A));
      expect(ext.muted, const Color(0xFF566660));
      expect(ext.primarySoft, const Color(0xFFDDF0E8));
    });
  });

  group('ColorScheme tối khớp token "bảng đen"', () {
    final theme = buildDarkTheme();
    final scheme = theme.colorScheme;

    test('brightness là dark', () {
      expect(scheme.brightness, Brightness.dark);
      expect(theme.brightness, Brightness.dark);
    });

    test('nền, bề mặt, chữ, viền', () {
      expect(theme.scaffoldBackgroundColor, const Color(0xFF0E1613));
      expect(scheme.surface, const Color(0xFF15201C));
      expect(scheme.onSurface, const Color(0xFFE8EFEA));
      expect(scheme.onSurfaceVariant, const Color(0xFF9AACA4));
      expect(scheme.outline, const Color(0xFF26372F));
    });

    test('primary/onPrimary và error', () {
      expect(scheme.primary, const Color(0xFF4CCFA5));
      // Chữ trên nút chính ở chế độ tối gần đen (khớp --primary-foreground).
      expect(scheme.onPrimary, const Color(0xFF04201A));
      expect(scheme.primaryContainer, const Color(0xFF173A30));
      expect(scheme.error, const Color(0xFFFF7A6B));
    });

    test('ThemeExtension chứa màu nhận diện', () {
      final ext = theme.extension<AppColorsExtension>()!;
      expect(ext.accent, const Color(0xFFFFCE4A));
      expect(ext.ink, const Color(0xFFB7A4FF));
      expect(ext.primaryStrong, const Color(0xFF2E9C7A));
      expect(ext.surfaceAlt, const Color(0xFF1C2A25));
      expect(ext.muted, const Color(0xFF9AACA4));
    });
  });

  test('mực tím chỉ nằm trong extension, ColorScheme không có sắc tím', () {
    for (final theme in [buildLightTheme(), buildDarkTheme()]) {
      final s = theme.colorScheme;
      for (final color in [
        s.primary,
        s.secondary,
        s.tertiary,
        s.surface,
        s.primaryContainer,
        s.surfaceContainerHighest,
      ]) {
        final hsl = HSLColor.fromColor(color);
        final isPurple =
            hsl.saturation > 0.2 && hsl.hue >= 250 && hsl.hue <= 300;
        expect(isPurple, isFalse, reason: 'màu tím: $color');
      }
    }
  });

  test('nút chính có mép dày, nhấn thì mỏng lại, tắt thì phẳng', () {
    final style = buildLightTheme().filledButtonTheme.style!;
    EdgedBorder shape(Set<WidgetState> s) =>
        style.shape!.resolve(s)! as EdgedBorder;
    expect(shape({}).edge, AppRadius.edge);
    expect(shape({WidgetState.pressed}).edge, lessThan(AppRadius.edge));
    expect(shape({WidgetState.disabled}).edge, 0);
    expect(shape({}).edgeColor, const Color(0xFF064A3A));
  });

  test('EdgedBorder nội suy mượt giữa hai độ dày mép', () {
    const a = EdgedBorder(radius: 14, edgeColor: Colors.black);
    const b = EdgedBorder(radius: 14, edge: 1, edgeColor: Colors.black);
    final mid = b.lerpFrom(a, 0.5)! as EdgedBorder;
    expect(mid.edge, 2);
    expect(a.copyWith(edge: 1), b);
  });

  group('Chữ', () {
    for (final entry in {
      'sáng': buildLightTheme(),
      'tối': buildDarkTheme(),
    }.entries) {
      final t = entry.value.textTheme;

      test('một họ Be Vietnam Pro cho mọi kiểu chữ (${entry.key})', () {
        for (final style in [
          t.displayLarge,
          t.displayMedium,
          t.displaySmall,
          t.headlineLarge,
          t.headlineMedium,
          t.headlineSmall,
          t.titleLarge,
          t.titleMedium,
          t.titleSmall,
          t.bodyLarge,
          t.bodyMedium,
          t.bodySmall,
          t.labelLarge,
          t.labelMedium,
          t.labelSmall,
        ]) {
          expect(style?.fontFamily, 'BeVietnamPro');
        }
      });

      test('tiêu đề đậm 800, khoảng chữ âm (${entry.key})', () {
        for (final style in [t.headlineMedium, t.displaySmall]) {
          expect(style?.fontWeight, FontWeight.w800);
          expect(style?.letterSpacing, lessThan(0));
        }
        expect(t.bodyLarge?.fontSize, 16);
        expect(t.bodyLarge?.height, 1.5);
      });

      test('chữ mặc định có màu foreground (${entry.key})', () {
        expect(t.bodyLarge?.color, entry.value.colorScheme.onSurface);
        expect(t.displaySmall?.color, entry.value.colorScheme.onSurface);
      });
    }

    test('chữ viết tay dùng Patrick Hand', () {
      expect(AppTypography.hand(20).fontFamily, 'PatrickHand');
      expect(AppTypography.hand(20).fontSize, 20);
    });
  });
}
