import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';

/// Giá trị lấy trực tiếp từ bảng token của skill `ui-design-system` (mục 3),
/// không đọc lại từ `AppColors` để phát hiện khi mã lệch khỏi đặc tả.
void main() {
  group('ColorScheme sáng khớp token', () {
    final theme = buildLightTheme();
    final scheme = theme.colorScheme;

    test('brightness là light', () {
      expect(scheme.brightness, Brightness.light);
      expect(theme.brightness, Brightness.light);
    });

    test('nền, bề mặt, chữ, viền', () {
      expect(theme.scaffoldBackgroundColor, const Color(0xFFFBF8F3));
      expect(scheme.surface, const Color(0xFFFFFFFF));
      expect(scheme.onSurface, const Color(0xFF1B1F23));
      expect(scheme.onSurfaceVariant, const Color(0xFF6B6560));
      expect(scheme.outline, const Color(0xFFE8E1D6));
    });

    test('primary/onPrimary và error', () {
      expect(scheme.primary, const Color(0xFF0F5C4D));
      expect(scheme.onPrimary, const Color(0xFFFFFFFF));
      expect(scheme.primaryContainer, const Color(0xFFE3EFEB));
      expect(scheme.error, const Color(0xFFB42318));
    });

    test('ThemeExtension chứa accent/success/warning/muted', () {
      final ext = theme.extension<AppColorsExtension>();
      expect(ext, isNotNull);
      expect(ext!.accent, const Color(0xFFE07A3F));
      expect(ext.success, const Color(0xFF2F7D4F));
      expect(ext.warning, const Color(0xFFB7791F));
      expect(ext.muted, const Color(0xFF6B6560));
      expect(ext.primarySoft, const Color(0xFFE3EFEB));
    });
  });

  group('ColorScheme tối khớp token', () {
    final theme = buildDarkTheme();
    final scheme = theme.colorScheme;

    test('brightness là dark', () {
      expect(scheme.brightness, Brightness.dark);
      expect(theme.brightness, Brightness.dark);
    });

    test('nền, bề mặt, chữ, viền', () {
      expect(theme.scaffoldBackgroundColor, const Color(0xFF14171A));
      expect(scheme.surface, const Color(0xFF1C2024));
      expect(scheme.onSurface, const Color(0xFFECE7DF));
      expect(scheme.onSurfaceVariant, const Color(0xFFA8A29A));
      expect(scheme.outline, const Color(0xFF2C3238));
    });

    test('primary/onPrimary và error', () {
      expect(scheme.primary, const Color(0xFF3FB59A));
      // Chữ trên nút chính ở chế độ tối là màu nền tối (khớp
      // --primary-foreground của web).
      expect(scheme.onPrimary, const Color(0xFF14171A));
      expect(scheme.primaryContainer, const Color(0xFF183A33));
      expect(scheme.error, const Color(0xFFF06A5D));
    });

    test('ThemeExtension chứa accent/success/warning/muted', () {
      final ext = theme.extension<AppColorsExtension>();
      expect(ext, isNotNull);
      expect(ext!.accent, const Color(0xFFF0935C));
      expect(ext.success, const Color(0xFF5CC489));
      expect(ext.warning, const Color(0xFFE3A845));
      expect(ext.muted, const Color(0xFFA8A29A));
      expect(ext.primarySoft, const Color(0xFF183A33));
    });
  });

  test(
    'tương phản onPrimary trên primary đạt tối thiểu 4.5:1 ở cả hai chế độ',
    () {
      for (final theme in [buildLightTheme(), buildDarkTheme()]) {
        final s = theme.colorScheme;
        final l1 = s.primary.computeLuminance();
        final l2 = s.onPrimary.computeLuminance();
        final ratio =
            (l1 > l2 ? l1 + 0.05 : l2 + 0.05) /
            (l1 > l2 ? l2 + 0.05 : l1 + 0.05);
        expect(
          ratio,
          greaterThanOrEqualTo(4.5),
          reason: '${theme.brightness}: tương phản $ratio',
        );
      }
    },
  );

  test('tương phản onSecondary trên secondary (accent) đạt tối thiểu 4.5:1 '
      'ở cả hai chế độ', () {
    for (final theme in [buildLightTheme(), buildDarkTheme()]) {
      final s = theme.colorScheme;
      final l1 = s.secondary.computeLuminance();
      final l2 = s.onSecondary.computeLuminance();
      final ratio =
          (l1 > l2 ? l1 + 0.05 : l2 + 0.05) / (l1 > l2 ? l2 + 0.05 : l1 + 0.05);
      expect(
        ratio,
        greaterThanOrEqualTo(4.5),
        reason: '${theme.brightness}: tương phản $ratio',
      );
    }
  });

  test('không dùng sắc tím mặc định của Material 3', () {
    for (final theme in [buildLightTheme(), buildDarkTheme()]) {
      final s = theme.colorScheme;
      for (final color in [s.primary, s.secondary, s.tertiary, s.surface]) {
        final hue = HSLColor.fromColor(color).hue;
        final saturation = HSLColor.fromColor(color).saturation;
        final isPurple = saturation > 0.2 && hue >= 250 && hue <= 300;
        expect(isPurple, isFalse, reason: 'màu tím: $color');
      }
    }
  });

  group('Chữ', () {
    for (final entry in {
      'sáng': buildLightTheme(),
      'tối': buildDarkTheme(),
    }.entries) {
      final t = entry.value.textTheme;

      test('tiêu đề dùng Lora (${entry.key})', () {
        for (final style in [
          t.displayLarge,
          t.displayMedium,
          t.displaySmall,
          t.headlineLarge,
          t.headlineMedium,
          t.headlineSmall,
          t.titleLarge,
        ]) {
          expect(style?.fontFamily, AppTypography.headingFamily);
          expect(style?.fontFamily, 'Lora');
          expect(style?.height, 1.15);
        }
      });

      test('thân bài và nhãn dùng BeVietnamPro (${entry.key})', () {
        for (final style in [
          t.titleMedium,
          t.titleSmall,
          t.bodyLarge,
          t.bodyMedium,
          t.bodySmall,
          t.labelLarge,
          t.labelMedium,
          t.labelSmall,
        ]) {
          expect(style?.fontFamily, AppTypography.bodyFamily);
          expect(style?.fontFamily, 'BeVietnamPro');
        }
        expect(t.bodyLarge?.fontSize, 16);
        expect(t.bodyLarge?.height, 1.6);
      });

      test('chữ mặc định có màu foreground (${entry.key})', () {
        expect(t.bodyLarge?.color, entry.value.colorScheme.onSurface);
        expect(t.displaySmall?.color, entry.value.colorScheme.onSurface);
      });
    }
  });
}
