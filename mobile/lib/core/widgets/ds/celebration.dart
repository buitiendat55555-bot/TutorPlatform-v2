import 'dart:async';
import 'dart:math' as math;

import 'package:confetti/confetti.dart';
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

/// Pháo giấy bắn một lần (không lặp) quanh khoảnh khắc hoàn thành — đúng
/// quiz, xong phiên tập trung, lên cấp, top 3. Đợt 16: dùng gói `confetti`
/// (vật lý rơi + xoay thật), mảnh giấy hình chữ nhật/tròn theo bảng màu Vở ô
/// li (xanh bảng, vàng mai, mực tím, bút đỏ). Bắn từ mép trên giữa của vùng.
/// Giảm chuyển động ⇒ không bắn.
class ConfettiBurst extends StatefulWidget {
  const new({this.pieces = 36, this.child, super.key});

  /// Tổng số mảnh giấy (xấp xỉ).
  final int pieces;
  final Widget? child;

  @override
  State<ConfettiBurst> createState() => _ConfettiBurstState();
}

class _ConfettiBurstState extends State<ConfettiBurst> {
  /// Thời gian bắn; mảnh giấy rơi tiếp tới khi ra khỏi vùng.
  static const _emit = Duration(milliseconds: 450);
  final _controller = ConfettiController(duration: _emit);
  bool _reduce = false;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    _reduce = MediaQuery.disableAnimationsOf(context);
    if (!_reduce && _controller.state == ConfettiControllerState.stopped) {
      _controller.play();
    }
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  static Path _piece(Size size) {
    // Mảnh tròn thỉnh thoảng (chấm giấy đục lỗ), còn lại là dải giấy.
    if (size.width < size.height * 1.4) {
      return Path()..addOval(Rect.fromLTWH(0, 0, size.height, size.height));
    }
    return Path()..addRect(Offset.zero & size);
  }

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = context.appColors;
    return Stack(
      clipBehavior: Clip.none,
      children: [
        ?widget.child,
        if (!_reduce)
          Positioned.fill(
            child: IgnorePointer(
              child: Align(
                alignment: Alignment.topCenter,
                child: ConfettiWidget(
                  confettiController: _controller,
                  blastDirectionality: BlastDirectionality.explosive,
                  // Bắn đủ ~[pieces] mảnh trong thời gian bắn (~27 khung).
                  emissionFrequency: 0.35,
                  numberOfParticles: math.max(1, widget.pieces ~/ 9),
                  maxBlastForce: 22,
                  minBlastForce: 8,
                  gravity: 0.25,
                  particleDrag: 0.06,
                  minimumSize: const Size(6, 6),
                  maximumSize: const Size(14, 7),
                  createParticlePath: _piece,
                  colors: [
                    scheme.primary,
                    colors.accent,
                    colors.ink,
                    scheme.error,
                  ],
                ),
              ),
            ),
          ),
      ],
    );
  }
}

/// Hiệu ứng "mở khoá" (Đợt 17) cho huy hiệu mới và chuỗi ngày học: biểu tượng
/// bật lên (nhỏ → hơi to → vừa, xoay nhẹ) sau một vòng sáng lan ra rồi tắt,
/// kèm rung nhẹ. Giảm chuyển động ⇒ hiện ngay, không vòng sáng, không rung.
class UnlockReveal extends StatefulWidget {
  const new({
    required this.child,
    this.glowColor,
    this.size = 120,
    this.delay = Duration.zero,
    this.haptic = true,
    super.key,
  });

  final Widget child;
  final Color? glowColor;

  /// Cạnh vùng vòng sáng (child đặt giữa).
  final double size;
  final Duration delay;
  final bool haptic;

  @override
  State<UnlockReveal> createState() => _UnlockRevealState();
}

class _UnlockRevealState extends State<UnlockReveal>
    with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 900),
  );
  Timer? _delay;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (_c.status != AnimationStatus.dismissed || _delay != null) return;
    if (MediaQuery.disableAnimationsOf(context)) {
      _c.value = 1;
      return;
    }
    _delay = Timer(widget.delay, () {
      if (!mounted) return;
      if (widget.haptic) unawaited(HapticFeedback.lightImpact());
      _c.forward();
    });
  }

  @override
  void dispose() {
    _delay?.cancel();
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final glow = widget.glowColor ?? Theme.of(context).colorScheme.primary;
    final pop = TweenSequence<double>([
      TweenSequenceItem(tween: Tween(begin: 0.3, end: 1.18), weight: 55),
      TweenSequenceItem(tween: Tween(begin: 1.18, end: 1), weight: 45),
    ]).animate(CurvedAnimation(parent: _c, curve: Curves.easeOutCubic));
    final ring = CurvedAnimation(
      parent: _c,
      curve: const Interval(0.1, 1, curve: Curves.easeOut),
    );
    return SizedBox.square(
      dimension: widget.size,
      child: AnimatedBuilder(
        animation: _c,
        builder: (context, child) => Stack(
          alignment: Alignment.center,
          children: [
            if (_c.value > 0 && _c.value < 1)
              Opacity(
                opacity: (1 - ring.value).clamp(0, 1),
                child: Container(
                  width: widget.size * (0.4 + 0.6 * ring.value),
                  height: widget.size * (0.4 + 0.6 * ring.value),
                  decoration: BoxDecoration(
                    shape: BoxShape.circle,
                    border: Border.all(
                      color: glow.withValues(alpha: 0.7),
                      width: 3,
                    ),
                    color: glow.withValues(alpha: 0.12),
                  ),
                ),
              ),
            Opacity(
              opacity: _c.value < 0.15 ? _c.value / 0.15 : 1,
              child: Transform.rotate(
                angle: (1 - _c.value) * -0.35,
                child: Transform.scale(scale: pop.value, child: child),
              ),
            ),
          ],
        ),
        child: widget.child,
      ),
    );
  }
}
