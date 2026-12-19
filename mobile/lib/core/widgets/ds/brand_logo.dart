import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_colors.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Logo Gia Sư Việt (Đợt 16, phương án C ở `docs/brand/logo-options.html`):
/// ô vuông bo xanh bảng có mép dày, cuốn vở ô li mở và bóng nói vàng mai có ba
/// chấm "đang trả lời" trỏ xuống gáy vở — trợ giảng AI trả lời từ tài liệu buổi
/// học. Vẽ bằng `CustomPainter` trên khung 48×48, màu cố định ở cả hai chế độ;
/// web (`web/public/logo.svg`) và icon Android dùng cùng hình học.
class BrandMark extends StatelessWidget {
  const new({this.size = 48, super.key});

  final double size;

  @override
  Widget build(BuildContext context) {
    return ExcludeSemantics(
      child: CustomPaint(
        size: Size.square(size),
        painter: const BrandPainter(),
      ),
    );
  }
}

/// Logo + chữ "Gia Sư Việt".
class BrandLockup extends StatelessWidget {
  const new({this.markSize = 40, this.textStyle, super.key});

  final double markSize;
  final TextStyle? textStyle;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Semantics(
      label: context.l10n.appName,
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          BrandMark(size: markSize),
          const SizedBox(width: AppSpacing.sm + 2),
          Flexible(
            child: ExcludeSemantics(
              child: Text(
                context.l10n.appName,
                maxLines: 2,
                style:
                    textStyle ??
                    theme.textTheme.titleLarge?.copyWith(
                      fontWeight: FontWeight.w800,
                      letterSpacing: -0.4,
                    ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}

/// Vẽ logo trên khung 48×48 (tự phóng theo `size`). `withBackground: false`
/// chỉ vẽ hình vở + bóng nói (dùng cho lớp trước của icon adaptive).
class BrandPainter extends CustomPainter {
  const new({this.withBackground = true});

  final bool withBackground;

  @override
  void paint(Canvas canvas, Size size) {
    canvas
      ..save()
      ..scale(size.width / 48);
    if (withBackground) {
      canvas
        ..drawRRect(
          RRect.fromRectAndRadius(
            const Rect.fromLTWH(0, 0, 48, 48),
            const Radius.circular(12),
          ),
          Paint()..color = AppColors.brandEdge,
        )
        ..drawRRect(
          RRect.fromRectAndRadius(
            const Rect.fromLTWH(0, 0, 48, 45),
            const Radius.circular(12),
          ),
          Paint()..color = AppColors.brandBg,
        );
    }
    final page = Paint()..color = AppColors.brandPage;
    // Hai trang vở, khe 1,6 ở gáy để lộ nền.
    final left = Path()
      ..moveTo(23.2, 26)
      ..cubicTo(19.5, 23.6, 14, 23.2, 9, 24.4)
      ..lineTo(9, 38.4)
      ..cubicTo(14, 37.2, 19.5, 37.6, 23.2, 40)
      ..close();
    final right = Path()
      ..moveTo(24.8, 26)
      ..cubicTo(28.5, 23.6, 34, 23.2, 39, 24.4)
      ..lineTo(39, 38.4)
      ..cubicTo(34, 37.2, 28.5, 37.6, 24.8, 40)
      ..close();
    canvas
      ..drawPath(left, page)
      ..drawPath(right, page);
    final rule = Paint()
      ..color = AppColors.brandRule
      ..style = PaintingStyle.stroke
      ..strokeWidth = 1.3
      ..strokeCap = StrokeCap.round;
    for (final y in [29.2, 33.4]) {
      canvas
        ..drawPath(
          Path()
            ..moveTo(12, y)
            ..cubicTo(15.2, y - 0.6, 18.6, y - 0.3, 21, y + 1),
          rule,
        )
        ..drawPath(
          Path()
            ..moveTo(36, y)
            ..cubicTo(32.8, y - 0.6, 29.4, y - 0.3, 27, y + 1),
          rule,
        );
    }
    // Bóng nói vàng mai + đuôi trỏ xuống gáy vở.
    final sun = Paint()..color = AppColors.brandSun;
    canvas
      ..drawRRect(
        RRect.fromRectAndRadius(
          const Rect.fromLTRB(15, 6, 33, 19),
          const Radius.circular(6.5),
        ),
        sun,
      )
      ..drawPath(
        Path()
          ..moveTo(21.4, 18.6)
          ..lineTo(24, 22.6)
          ..lineTo(26.6, 18.6)
          ..close(),
        sun,
      );
    final dot = Paint()..color = AppColors.brandEdge;
    for (final x in [19.6, 24.0, 28.4]) {
      canvas.drawCircle(Offset(x, 12.5), 1.6, dot);
    }
    canvas.restore();
  }

  @override
  bool shouldRepaint(BrandPainter oldDelegate) =>
      oldDelegate.withBackground != withBackground;
}
