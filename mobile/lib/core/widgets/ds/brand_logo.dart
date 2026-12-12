import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_colors.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Logo Gia Sư Việt: ô vuông bo màu xanh bảng, bên trong là trang vở gấp góc
/// có dòng kẻ và dấu tích viết tay, chấm vàng mai ở góc. Vẽ bằng
/// `CustomPainter`, màu cố định ở cả hai chế độ (chỉ chấm vàng theo theme);
/// web dùng cùng hình
/// (`web/public/logo.svg`).
class BrandMark extends StatelessWidget {
  const new({this.size = 48, super.key});

  final double size;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    return ExcludeSemantics(
      child: CustomPaint(
        size: Size.square(size),
        painter: _BrandPainter(
          bg: AppColors.light.primary,
          edge: AppColors.light.primaryStrong,
          page: AppColors.brandPage,
          rule: AppColors.light.ink.withValues(alpha: 0.35),
          tick: AppColors.brandTick,
          sun: colors.accent,
        ),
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

class _BrandPainter extends CustomPainter {
  new({
    required this.bg,
    required this.edge,
    required this.page,
    required this.rule,
    required this.tick,
    required this.sun,
  });

  final Color bg;
  final Color edge;
  final Color page;
  final Color rule;
  final Color tick;
  final Color sun;

  @override
  void paint(Canvas canvas, Size size) {
    final s = size.width / 48;
    canvas.scale(s);
    final outer = RRect.fromRectAndRadius(
      const Rect.fromLTWH(0, 0, 48, 48),
      const Radius.circular(13),
    );
    canvas
      ..drawRRect(outer, Paint()..color = edge)
      ..drawRRect(
        RRect.fromRectAndRadius(
          const Rect.fromLTWH(0, 0, 48, 45),
          const Radius.circular(13),
        ),
        Paint()..color = bg,
      );
    // Trang vở gấp góc trên phải.
    final pagePath = Path()
      ..moveTo(12, 10)
      ..lineTo(29, 10)
      ..lineTo(36, 17)
      ..lineTo(36, 37)
      ..quadraticBezierTo(36, 38, 35, 38)
      ..lineTo(13, 38)
      ..quadraticBezierTo(12, 38, 12, 37)
      ..close();
    canvas.drawPath(pagePath, Paint()..color = page);
    final fold = Path()
      ..moveTo(29, 10)
      ..lineTo(29, 17)
      ..lineTo(36, 17)
      ..close();
    canvas.drawPath(fold, Paint()..color = rule);
    final rulePaint = Paint()
      ..color = rule
      ..strokeWidth = 1;
    for (final y in [21.0, 26.0, 31.0]) {
      canvas.drawLine(Offset(15, y), Offset(33, y), rulePaint);
    }
    // Dấu tích viết tay.
    final tickPath = Path()
      ..moveTo(16.5, 24.5)
      ..quadraticBezierTo(19, 27, 21.5, 30.5)
      ..quadraticBezierTo(25.5, 21, 32.5, 16.5);
    canvas
      ..drawPath(
        tickPath,
        Paint()
          ..color = tick
          ..style = PaintingStyle.stroke
          ..strokeWidth = 3.4
          ..strokeCap = StrokeCap.round
          ..strokeJoin = StrokeJoin.round,
      )
      ..drawCircle(const Offset(38.5, 9.5), 4.5, Paint()..color = sun);
  }

  @override
  bool shouldRepaint(_BrandPainter old) =>
      old.bg != bg || old.edge != edge || old.sun != sun || old.rule != rule;
}
