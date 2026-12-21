import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';

/// Nền "vở ô li" — điểm nhấn nhận diện của Gia Sư Việt
/// (docs/design/DINH-HUONG-GIAO-DIEN.md mục 2): dòng kẻ mảnh mỗi [cell]/4,
/// dòng đậm hơn mỗi [cell], cột dọc mỗi [cell], và đường lề đỏ bên trái.
/// Chỉ dùng cho dải đầu màn chính, onboarding, trạng thái rỗng lớn.
class NotebookBackground extends StatelessWidget {
  const new({
    required this.child,
    this.cell = 32,
    this.margin = 20,
    this.showMargin = true,
    this.fadeBottom = true,
    super.key,
  });

  final Widget child;
  final double cell;

  /// Khoảng cách đường lề đỏ tính từ mép trái.
  final double margin;
  final bool showMargin;

  /// Dòng kẻ mờ dần về phía dưới để hoà vào nền màn hình.
  final bool fadeBottom;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final paint = CustomPaint(
      painter: _NotebookPainter(
        grid: colors.gridLine,
        marginColor: colors.marginLine,
        cell: cell,
        margin: showMargin ? margin : null,
      ),
      child: const SizedBox.expand(),
    );
    return Stack(
      children: [
        Positioned.fill(
          child: ExcludeSemantics(
            child: fadeBottom
                ? ShaderMask(
                    blendMode: BlendMode.dstIn,
                    shaderCallback: (r) => const LinearGradient(
                      begin: Alignment.topCenter,
                      end: Alignment.bottomCenter,
                      colors: [Colors.white, Colors.white, Colors.transparent],
                      stops: [0, 0.55, 1],
                    ).createShader(r),
                    child: paint,
                  )
                : paint,
          ),
        ),
        child,
      ],
    );
  }
}

class _NotebookPainter extends CustomPainter {
  new({
    required this.grid,
    required this.marginColor,
    required this.cell,
    required this.margin,
  });

  final Color grid;
  final Color marginColor;
  final double cell;
  final double? margin;

  @override
  void paint(Canvas canvas, Size size) {
    final thin = Paint()
      ..color = grid.withValues(alpha: grid.a * 0.55)
      ..strokeWidth = 0.6;
    final bold = Paint()
      ..color = grid
      ..strokeWidth = 1;
    final step = cell / 4;
    var i = 0;
    for (var y = step; y < size.height; y += step, i++) {
      canvas.drawLine(
        Offset(0, y),
        Offset(size.width, y),
        (i + 1) % 4 == 0 ? bold : thin,
      );
    }
    for (var x = cell; x < size.width; x += cell) {
      canvas.drawLine(Offset(x, 0), Offset(x, size.height), bold);
    }
    final m = margin;
    if (m != null) {
      canvas.drawLine(
        Offset(m, 0),
        Offset(m, size.height),
        Paint()
          ..color = marginColor
          ..strokeWidth = 1.4,
      );
    }
  }

  @override
  bool shouldRepaint(_NotebookPainter old) =>
      old.grid != grid ||
      old.marginColor != marginColor ||
      old.cell != cell ||
      old.margin != margin;
}

/// Chữ viết tay mực tím (Patrick Hand) cho lời nhắn, lời khen — tối đa một
/// câu ngắn trên mỗi màn. [rotate] nghiêng nhẹ như viết vội.
class HandNote extends StatelessWidget {
  const new(
    this.text, {
    this.size = 22,
    this.rotate = -0.02,
    this.color,
    this.textAlign,
    this.maxLines,
    super.key,
  });

  final String text;
  final double size;
  final double rotate;
  final Color? color;
  final TextAlign? textAlign;
  final int? maxLines;

  @override
  Widget build(BuildContext context) {
    final t = Text(
      text,
      textAlign: textAlign,
      maxLines: maxLines,
      overflow: maxLines == null ? null : TextOverflow.ellipsis,
      style: AppTypography.hand(size)
          .copyWith(color: color ?? context.appColors.ink),
    );
    if (rotate == 0) return t;
    return Transform.rotate(angle: rotate, child: t);
  }
}
