import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';

/// Con dấu "lời phê" bút đỏ (docs/design/DINH-HUONG-GIAO-DIEN.md mục 2, 7):
/// đóng xuống một lần (phóng to → co về, xoay nhẹ) kèm rung nhẹ, rồi đứng yên.
/// Dùng khi hoàn thành: phiên tập trung, quiz, đặt lịch thành công.
/// Giảm chuyển động ⇒ hiện ngay, không rung.
class CelebrationStamp extends StatefulWidget {
  const new({
    required this.label,
    this.size = 112,
    this.color,
    this.haptic = true,
    super.key,
  });

  /// Chữ trong con dấu, ví dụ "Giỏi lắm!" hoặc "10".
  final String label;
  final double size;
  final Color? color;
  final bool haptic;

  @override
  State<CelebrationStamp> createState() => _CelebrationStampState();
}

class _CelebrationStampState extends State<CelebrationStamp>
    with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 650),
  );

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (_c.status == AnimationStatus.dismissed) {
      if (MediaQuery.disableAnimationsOf(context)) {
        _c.value = 1;
      } else {
        unawaited(
          _c.forward().then((_) {
            if (widget.haptic && mounted) {
              unawaited(HapticFeedback.mediumImpact());
            }
          }),
        );
      }
    }
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final color = widget.color ?? Theme.of(context).colorScheme.error;
    final scale = TweenSequence<double>([
      TweenSequenceItem(tween: Tween(begin: 2.2, end: 0.92), weight: 55),
      TweenSequenceItem(tween: Tween(begin: 0.92, end: 1), weight: 45),
    ]).animate(CurvedAnimation(parent: _c, curve: Curves.easeOutCubic));
    final opacity = CurvedAnimation(parent: _c, curve: const Interval(0, 0.35));
    return Semantics(
      label: widget.label,
      child: ExcludeSemantics(
        child: FadeTransition(
          opacity: opacity,
          child: ScaleTransition(
            scale: scale,
            child: Transform.rotate(
              angle: -0.18,
              child: SizedBox.square(
                dimension: widget.size,
                child: CustomPaint(
                  painter: _StampPainter(color),
                  child: Center(
                    child: Padding(
                      padding: EdgeInsets.all(widget.size * 0.16),
                      child: FittedBox(
                        child: Text(
                          widget.label,
                          textAlign: TextAlign.center,
                          style: AppTypography.hand(widget.size * 0.3)
                              .copyWith(color: color, height: 1),
                        ),
                      ),
                    ),
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _StampPainter extends CustomPainter {
  new(this.color);

  final Color color;

  @override
  void paint(Canvas canvas, Size size) {
    final c = size.center(Offset.zero);
    final r = size.width / 2;
    final paint = Paint()
      ..color = color
      ..style = PaintingStyle.stroke
      ..strokeWidth = r * 0.06;
    canvas
      ..drawCircle(c, r * 0.94, paint)
      ..drawCircle(c, r * 0.8, paint..strokeWidth = r * 0.025);
    // Răng cưa nhỏ quanh viền như dấu mực.
    final tick = Paint()
      ..color = color.withValues(alpha: 0.6)
      ..strokeWidth = r * 0.03
      ..strokeCap = StrokeCap.round;
    for (var i = 0; i < 24; i++) {
      final a = i * math.pi / 12;
      canvas.drawLine(
        c + Offset(math.cos(a), math.sin(a)) * r * 0.84,
        c + Offset(math.cos(a), math.sin(a)) * r * 0.88,
        tick,
      );
    }
  }

  @override
  bool shouldRepaint(_StampPainter old) => old.color != color;
}

/// Giấy màu rơi một lần (không lặp) quanh khoảnh khắc hoàn thành.
/// Giảm chuyển động ⇒ không vẽ gì.
class ConfettiBurst extends StatefulWidget {
  const new({this.pieces = 36, this.child, super.key});

  final int pieces;
  final Widget? child;

  @override
  State<ConfettiBurst> createState() => _ConfettiBurstState();
}

class _ConfettiBurstState extends State<ConfettiBurst>
    with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 1600),
  );
  final _rng = math.Random(7);
  late final List<_Piece> _pieces = List.generate(
    widget.pieces,
    (i) => _Piece(
      x: _rng.nextDouble(),
      drift: (_rng.nextDouble() - 0.5) * 0.3,
      delay: _rng.nextDouble() * 0.25,
      spin: (_rng.nextDouble() - 0.5) * 8,
      kind: i % 4,
    ),
  );
  bool _reduce = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    _reduce = MediaQuery.disableAnimationsOf(context);
    if (!_reduce && _c.status == AnimationStatus.dismissed) {
      _c.forward();
    }
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = context.appColors;
    final palette = [scheme.primary, colors.accent, colors.ink, scheme.error];
    return Stack(
      clipBehavior: Clip.none,
      children: [
        ?widget.child,
        if (!_reduce)
          Positioned.fill(
            child: IgnorePointer(
              child: AnimatedBuilder(
                animation: _c,
                builder: (context, _) => _c.isCompleted
                    ? const SizedBox.shrink()
                    : CustomPaint(
                        painter: _ConfettiPainter(_pieces, _c.value, palette),
                      ),
              ),
            ),
          ),
      ],
    );
  }
}

class _Piece {
  const new({
    required this.x,
    required this.drift,
    required this.delay,
    required this.spin,
    required this.kind,
  });

  final double x;
  final double drift;
  final double delay;
  final double spin;
  final int kind;
}

class _ConfettiPainter extends CustomPainter {
  new(this.pieces, this.t, this.palette);

  final List<_Piece> pieces;
  final double t;
  final List<Color> palette;

  @override
  void paint(Canvas canvas, Size size) {
    for (final p in pieces) {
      final local = ((t - p.delay) / (1 - p.delay)).clamp(0.0, 1.0);
      if (local <= 0) continue;
      final y = -20 + local * local * (size.height + 40);
      final x = (p.x + p.drift * local) * size.width;
      final paint = Paint()
        ..color = palette[p.kind].withValues(alpha: 1 - local * 0.6);
      canvas
        ..save()
        ..translate(x, y)
        ..rotate(p.spin * local);
      if (p.kind.isEven) {
        canvas.drawRect(const Rect.fromLTWH(-4, -2, 8, 4), paint);
      } else {
        canvas.drawCircle(Offset.zero, 3, paint);
      }
      canvas.restore();
    }
  }

  @override
  bool shouldRepaint(_ConfettiPainter old) => old.t != t;
}
