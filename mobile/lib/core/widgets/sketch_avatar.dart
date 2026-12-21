import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Chân dung vẽ tay trên ô giấy vở (Đợt 12) — dùng khi chưa có ảnh đại diện.
///
/// Không phải ảnh thật (không bản quyền, không giả người thật) và không phải
/// chữ cái trên nền gradient (luật `ui-design-system`): đầu, tóc, áo vẽ bằng
/// nét mực; kiểu tóc + màu áo + màu tóc chọn ổn định theo [seed] (thường là
/// họ tên) nên cùng một người luôn ra cùng một hình.
class SketchAvatar extends StatelessWidget {
  const new({required this.seed, required this.size, this.radius, super.key});

  final String seed;
  final double size;
  final BorderRadius? radius;

  /// Băm ổn định (FNV-1a 32 bit): `String.hashCode` không ổn định giữa các
  /// lần chạy nên không dùng.
  static int stableHash(String s) {
    var h = 0x811C9DC5;
    for (final c in s.codeUnits) {
      h = ((h ^ c) * 0x01000193) & 0xFFFFFFFF;
    }
    return h;
  }

  /// Màu áo (tông đậm vừa, đọc được cả sáng/tối).
  static const shirts = [
    Color(0xFF0B6B55),
    Color(0xFF5B3FC4),
    Color(0xFFC0392B),
    Color(0xFF1D4ED8),
    Color(0xFFC2410C),
    Color(0xFF0E7490),
    Color(0xFFA21CAF),
    Color(0xFF3F7D20),
  ];

  static const hairs = [
    Color(0xFF2B211C),
    Color(0xFF3E2A1F),
    Color(0xFF1C1C24),
    Color(0xFF5A3A22),
  ];

  /// Số kiểu tóc ([SketchAvatarPainter.hairStyle]).
  static const hairStyles = 4;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    final dark = Theme.of(context).brightness == Brightness.dark;
    final h = stableHash(seed.trim().toLowerCase());
    return ClipRRect(
      borderRadius: radius ?? BorderRadius.zero,
      child: CustomPaint(
        size: Size.square(size),
        painter: SketchAvatarPainter(
          // Tối: nền thẻ (surface) khác nền ô video (surfaceAlt) để chân dung
          // thành một tấm giấy riêng, không lẫn vào lưới phía sau.
          paper: dark
              ? Theme.of(context).colorScheme.surface
              : const Color(0xFFFFFDF7),
          grid: colors.gridLine,
          margin: colors.marginLine,
          ink: dark
              ? Theme.of(context).colorScheme.onSurface
              : const Color(0xFF2B2440),
          skin: const Color(0xFFF6D7BC),
          shirt: shirts[h % shirts.length],
          hair: hairs[(h >> 4) % hairs.length],
          hairStyle: (h >> 8) % hairStyles,
        ),
      ),
    );
  }
}

/// Vẽ chân dung: ô giấy + lề đỏ, vai/áo, cổ, mặt, tóc, mắt, miệng cười.
class SketchAvatarPainter extends CustomPainter {
  new({
    required this.paper,
    required this.grid,
    required this.margin,
    required this.ink,
    required this.skin,
    required this.shirt,
    required this.hair,
    required this.hairStyle,
  });

  final Color paper;
  final Color grid;
  final Color margin;
  final Color ink;
  final Color skin;
  final Color shirt;
  final Color hair;

  /// 0 tóc ngắn, 1 mái lệch, 2 tóc dài ngang vai, 3 tóc buộc.
  final int hairStyle;

  @override
  void paint(Canvas canvas, Size size) {
    final s = size.width;
    canvas.drawRect(Offset.zero & size, Paint()..color = paper);
    // Ô li: 4 ô mỗi cạnh, nét mảnh; lề đỏ bên trái.
    final g = Paint()
      ..color = grid
      ..strokeWidth = math.max(0.5, s / 160);
    for (var i = 1; i < 4; i++) {
      final p = s * i / 4;
      canvas
        ..drawLine(Offset(p, 0), Offset(p, s), g)
        ..drawLine(Offset(0, p), Offset(s, p), g);
    }
    canvas.drawLine(
      Offset(s * 0.12, 0),
      Offset(s * 0.12, s),
      Paint()
        ..color = margin
        ..strokeWidth = math.max(0.75, s / 120),
    );

    final stroke = Paint()
      ..color = ink
      ..style = PaintingStyle.stroke
      ..strokeWidth = math.max(1, s / 48)
      ..strokeCap = StrokeCap.round
      ..strokeJoin = StrokeJoin.round;
    final cx = s / 2;

    // Tóc dài vẽ trước (nằm sau đầu và vai).
    if (hairStyle == 2) {
      final back = RRect.fromRectAndRadius(
        Rect.fromLTRB(cx - s * 0.23, s * 0.2, cx + s * 0.23, s * 0.66),
        Radius.circular(s * 0.16),
      );
      canvas
        ..drawRRect(back, Paint()..color = hair)
        ..drawRRect(back, stroke);
    }

    // Vai + áo.
    final body = Path()
      ..moveTo(cx - s * 0.36, s * 1.02)
      ..quadraticBezierTo(cx - s * 0.34, s * 0.7, cx, s * 0.69)
      ..quadraticBezierTo(cx + s * 0.34, s * 0.7, cx + s * 0.36, s * 1.02)
      ..close();
    canvas
      ..drawPath(body, Paint()..color = shirt)
      ..drawPath(body, stroke);
    // Cổ áo chữ V.
    final collar = Path()
      ..moveTo(cx - s * 0.08, s * 0.7)
      ..lineTo(cx, s * 0.8)
      ..lineTo(cx + s * 0.08, s * 0.7);
    canvas
      ..drawPath(collar, Paint()..color = skin)
      ..drawPath(collar, stroke);

    // Mặt.
    final face = Rect.fromCenter(
      center: Offset(cx, s * 0.44),
      width: s * 0.38,
      height: s * 0.42,
    );
    canvas
      ..drawOval(face, Paint()..color = skin)
      ..drawOval(face, stroke);

    // Tóc trên đầu.
    final top = Path();
    switch (hairStyle) {
      case 1:
        top
          ..moveTo(face.left - s * 0.01, s * 0.46)
          ..quadraticBezierTo(
            face.left,
            face.top - s * 0.06,
            cx,
            face.top - s * 0.04,
          )
          ..quadraticBezierTo(
            face.right + s * 0.02,
            face.top,
            face.right + s * 0.01,
            s * 0.42,
          )
          ..quadraticBezierTo(
            cx + s * 0.02,
            s * 0.3,
            face.left + s * 0.06,
            s * 0.36,
          )
          ..close();
      case 3:
        canvas
          ..drawCircle(
            Offset(cx, face.top - s * 0.05),
            s * 0.07,
            Paint()..color = hair,
          )
          ..drawCircle(Offset(cx, face.top - s * 0.05), s * 0.07, stroke);
        top
          ..moveTo(face.left, s * 0.42)
          ..quadraticBezierTo(
            face.left,
            face.top - s * 0.02,
            cx,
            face.top - s * 0.02,
          )
          ..quadraticBezierTo(
            face.right,
            face.top - s * 0.02,
            face.right,
            s * 0.42,
          )
          ..quadraticBezierTo(cx, s * 0.3, face.left, s * 0.42)
          ..close();
      default:
        top
          ..moveTo(face.left - s * 0.005, s * 0.44)
          ..quadraticBezierTo(
            face.left - s * 0.01,
            face.top - s * 0.05,
            cx,
            face.top - s * 0.035,
          )
          ..quadraticBezierTo(
            face.right + s * 0.01,
            face.top - s * 0.05,
            face.right + s * 0.005,
            s * 0.44,
          )
          ..quadraticBezierTo(face.right - s * 0.02, s * 0.33, cx, s * 0.335)
          ..quadraticBezierTo(
            face.left + s * 0.02,
            s * 0.33,
            face.left - s * 0.005,
            s * 0.44,
          )
          ..close();
    }
    canvas
      ..drawPath(top, Paint()..color = hair)
      ..drawPath(top, stroke);

    // Mắt + miệng cười.
    final eye = Paint()..color = ink;
    canvas
      ..drawCircle(Offset(cx - s * 0.075, s * 0.47), s * 0.018, eye)
      ..drawCircle(Offset(cx + s * 0.075, s * 0.47), s * 0.018, eye)
      ..drawArc(
        Rect.fromCenter(
          center: Offset(cx, s * 0.52),
          width: s * 0.13,
          height: s * 0.09,
        ),
        0.25,
        math.pi - 0.5,
        false,
        stroke,
      );
  }

  @override
  bool shouldRepaint(SketchAvatarPainter old) =>
      old.paper != paper ||
      old.grid != grid ||
      old.ink != ink ||
      old.shirt != shirt ||
      old.hair != hair ||
      old.hairStyle != hairStyle;
}
