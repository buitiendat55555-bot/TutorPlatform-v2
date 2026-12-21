import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/material.dart';
import 'package:flutter_animate/flutter_animate.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Cây con vẽ tay: [progress] 0..1 quyết định thân cao, số lá, tán; [wilted]
/// vẽ thân gục và lá úa; [bloom] (xong phiên) thêm hoa màu nhấn.
class Sapling extends StatelessWidget {
  const new({
    required this.progress,
    this.wilted = false,
    this.bloom = false,
    this.size = 220,
    super.key,
  });

  final double progress;
  final bool wilted;
  final bool bloom;
  final double size;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = context.appColors;
    return SizedBox.square(
      dimension: size,
      child: CustomPaint(
        painter: SaplingPainter(
          progress: progress.clamp(0, 1),
          wilted: wilted,
          bloom: bloom,
          leaf: scheme.primary,
          leafSoft: Color.lerp(scheme.primary, scheme.surface, 0.35)!,
          stem: Color.lerp(scheme.primary, colors.muted, 0.45)!,
          soil: scheme.outline,
          dry: colors.warning,
          flower: colors.accent,
        ),
      ),
    );
  }
}

/// Cây đang lớn trong phiên tập trung (Đợt 16): tiến độ thay đổi được nội suy
/// mượt (không nhảy từng giây) và tán cây đung đưa nhẹ quanh gốc như có gió
/// (±1,6°, chu kỳ 3,2 giây). "Giảm chuyển động" ⇒ cây đứng yên, lớn theo
/// từng bước như cũ.
class GrowingSapling extends StatelessWidget {
  const new({required this.progress, this.size = 220, super.key});

  final double progress;
  final double size;

  /// Biên độ đung đưa (radian).
  static const double swayAngle = 0.028;

  @override
  Widget build(BuildContext context) {
    if (MediaQuery.disableAnimationsOf(context)) {
      return Sapling(progress: progress, size: size);
    }
    return TweenAnimationBuilder<double>(
          tween: Tween(end: progress.clamp(0, 1)),
          duration: const Duration(milliseconds: 900),
          curve: Curves.easeOutCubic,
          builder: (context, p, _) => Sapling(progress: p, size: size),
        )
        .animate(onPlay: (c) => c.repeat(reverse: true))
        .rotate(
          begin: -swayAngle / (2 * math.pi),
          end: swayAngle / (2 * math.pi),
          alignment: const Alignment(0, 0.72),
          duration: const Duration(milliseconds: 1600),
          curve: Curves.easeInOutSine,
        );
  }
}

class SaplingPainter extends CustomPainter {
  const new({
    required this.progress,
    required this.wilted,
    required this.bloom,
    required this.leaf,
    required this.leafSoft,
    required this.stem,
    required this.soil,
    required this.dry,
    required this.flower,
  });

  final double progress;
  final bool wilted;
  final bool bloom;
  final Color leaf;
  final Color leafSoft;
  final Color stem;
  final Color soil;
  final Color dry;
  final Color flower;

  /// Mốc mọc từng cặp lá (theo tiến độ).
  static const leafMarks = [0.08, 0.28, 0.48, 0.68];

  @override
  void paint(Canvas canvas, Size size) {
    final w = size.width;
    final h = size.height;
    final ground = Offset(w / 2, h * 0.86);

    // Ụ đất.
    canvas.drawOval(
      Rect.fromCenter(center: ground, width: w * 0.62, height: h * 0.09),
      Paint()..color = soil,
    );

    final p = progress;
    final height = h * (0.1 + 0.52 * Curves.easeOut.transform(p));
    final thickness = 2 + 4 * p;
    // Héo: ngọn gục sang phải.
    final top = wilted
        ? ground + Offset(w * 0.2, -height * 0.55)
        : ground + Offset(0, -height);
    final control = wilted
        ? ground + Offset(-w * 0.02, -height * 0.95)
        : ground + Offset(w * 0.03 * math.sin(p * math.pi), -height * 0.5);

    final stemPath = Path()
      ..moveTo(ground.dx, ground.dy)
      ..quadraticBezierTo(control.dx, control.dy, top.dx, top.dy);
    canvas.drawPath(
      stemPath,
      Paint()
        ..color = wilted ? Color.lerp(stem, dry, 0.6)! : stem
        ..style = PaintingStyle.stroke
        ..strokeWidth = thickness
        ..strokeCap = StrokeCap.round,
    );

    final metric = stemPath.computeMetrics().first;
    for (final (i, mark) in leafMarks.indexed) {
      if (p < mark) continue;
      final grow = ((p - mark) / 0.12).clamp(0.0, 1.0);
      final at = metric.getTangentForOffset(
        metric.length * (0.3 + 0.17 * i).clamp(0, 0.95),
      );
      if (at == null) continue;
      final len = w * (0.11 + 0.025 * (leafMarks.length - i)) * grow;
      for (final side in [-1.0, 1.0]) {
        _leaf(
          canvas,
          at.position,
          len,
          // Lá tươi chếch lên; lá héo rủ xuống.
          wilted ? (side > 0 ? 0.9 : math.pi - 0.9) : 0,
          side,
          wilted ? dry : (i.isEven ? leaf : leafSoft),
          wilted: wilted,
        );
      }
    }

    // Tán lá khi gần xong.
    if (!wilted && p >= 0.85) {
      final crown = ((p - 0.85) / 0.15).clamp(0.0, 1.0);
      final r = w * 0.13 * crown;
      for (final (dx, dy, k) in [
        (0.0, -0.9, 1.0),
        (-0.9, -0.2, 0.85),
        (0.9, -0.2, 0.85),
        (-0.45, 0.45, 0.75),
        (0.45, 0.45, 0.75),
      ]) {
        canvas.drawCircle(
          top + Offset(dx * r, dy * r),
          r * k,
          Paint()..color = (dy < 0 ? leaf : leafSoft),
        );
      }
      if (bloom) {
        for (final (dx, dy) in [(-0.5, -0.9), (0.6, -0.4), (0.1, 0.3)]) {
          final c = top + Offset(dx * r, dy * r);
          canvas
            ..drawCircle(c, r * 0.2, Paint()..color = flower)
            ..drawCircle(c, r * 0.08, Paint()..color = leafSoft);
        }
      }
    }

    // Héo: một chiếc lá rụng dưới đất.
    if (wilted && p >= leafMarks.first) {
      _leaf(
        canvas,
        ground + Offset(-w * 0.16, -h * 0.015),
        w * 0.09,
        -0.15,
        -1,
        dry,
        wilted: true,
      );
    }
  }

  void _leaf(
    Canvas canvas,
    Offset base,
    double length,
    double angle,
    double side,
    Color color, {
    required bool wilted,
  }) {
    if (length <= 0.5) return;
    canvas
      ..save()
      ..translate(base.dx, base.dy)
      ..rotate(wilted ? angle : side * 1.0 - math.pi / 2 + side * 0.25);
    final path = Path()
      ..moveTo(0, 0)
      ..quadraticBezierTo(length * 0.5, -length * 0.38, length, 0)
      ..quadraticBezierTo(length * 0.5, length * 0.38, 0, 0);
    canvas
      ..drawPath(path, Paint()..color = color)
      ..drawLine(
        Offset.zero,
        Offset(length * 0.85, 0),
        Paint()
          ..color = Color.lerp(color, Colors.black, 0.15)!
          ..strokeWidth = 1,
      )
      ..restore();
  }

  @override
  bool shouldRepaint(SaplingPainter old) =>
      old.progress != progress ||
      old.wilted != wilted ||
      old.bloom != bloom ||
      old.leaf != leaf ||
      old.soil != soil;
}

/// Vòng đếm giờ quanh cây.
class FocusRing extends StatelessWidget {
  const new({
    required this.progress,
    required this.child,
    this.size = 280,
    super.key,
  });

  final double progress;
  final Widget child;
  final double size;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    return SizedBox.square(
      dimension: size,
      child: CustomPaint(
        painter: _RingPainter(
          progress: progress,
          track: scheme.outline,
          fill: scheme.primary,
        ),
        child: Center(child: child),
      ),
    );
  }
}

class _RingPainter extends CustomPainter {
  const new({required this.progress, required this.track, required this.fill});

  final double progress;
  final Color track;
  final Color fill;

  @override
  void paint(Canvas canvas, Size size) {
    final rect = (Offset.zero & size).deflate(6);
    canvas
      ..drawArc(
        rect,
        0,
        math.pi * 2,
        false,
        Paint()
          ..color = track
          ..style = PaintingStyle.stroke
          ..strokeWidth = 4,
      )
      ..drawArc(
        rect,
        -math.pi / 2,
        math.pi * 2 * progress.clamp(0, 1),
        false,
        Paint()
          ..color = fill
          ..style = PaintingStyle.stroke
          ..strokeCap = ui.StrokeCap.round
          ..strokeWidth = 6,
      );
  }

  @override
  bool shouldRepaint(_RingPainter old) =>
      old.progress != progress || old.fill != fill || old.track != track;
}
