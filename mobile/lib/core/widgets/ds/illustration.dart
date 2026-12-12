import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Bộ minh hoạ "vẽ bên lề vở" (docs/design/DINH-HUONG-GIAO-DIEN.md mục 6).
///
/// Vẽ bằng `CustomPainter` chứ không dùng ảnh: nhẹ, chạy offline, tự đổi màu
/// theo sáng/tối. Nét 2px màu chữ chính, mảng màu `primarySoft`, một chấm vàng
/// `accent`. Mọi hình vẽ trong hệ toạ độ 160×120 rồi co giãn.
enum IllustrationKind {
  /// Vở + bút chì: rỗng chung.
  notebook,

  /// Kính lúp trên tờ giấy: không tìm thấy.
  search,

  /// Tờ lịch: chưa có buổi học.
  calendar,

  /// Hai bong bóng chat: chưa có tin nhắn.
  chat,

  /// Mây đứt dây: mất mạng, lỗi.
  offline,

  /// Cúp: hoàn thành, thành tích.
  trophy,

  /// Chậu cây non: tập trung.
  plant,

  /// Sách mở: thẻ ôn, tài liệu.
  book,

  /// Chuông: thông báo.
  bell,

  /// Ví/heo đất: ví, giao dịch.
  wallet,
}

class Illustration extends StatelessWidget {
  const new(this.kind, {this.size = 160, this.semanticLabel, super.key});

  final IllustrationKind kind;

  /// Chiều rộng; chiều cao = 3/4 chiều rộng.
  final double size;
  final String? semanticLabel;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = context.appColors;
    final palette = _Palette(
      line: scheme.onSurface,
      fill: colors.primarySoft,
      paper: scheme.surface,
      primary: scheme.primary,
      accent: colors.accent,
      ink: colors.ink,
      danger: scheme.error,
    );
    final painter = CustomPaint(
      size: Size(size, size * 0.75),
      painter: _IllustrationPainter(kind, palette),
    );
    if (semanticLabel == null) return ExcludeSemantics(child: painter);
    return Semantics(label: semanticLabel, image: true, child: painter);
  }
}

@immutable
class _Palette {
  const new({
    required this.line,
    required this.fill,
    required this.paper,
    required this.primary,
    required this.accent,
    required this.ink,
    required this.danger,
  });

  final Color line;
  final Color fill;
  final Color paper;
  final Color primary;
  final Color accent;
  final Color ink;
  final Color danger;

  @override
  bool operator ==(Object other) =>
      other is _Palette &&
      other.line == line &&
      other.fill == fill &&
      other.paper == paper &&
      other.primary == primary &&
      other.accent == accent &&
      other.ink == ink &&
      other.danger == danger;

  @override
  int get hashCode =>
      Object.hash(line, fill, paper, primary, accent, ink, danger);
}

class _IllustrationPainter extends CustomPainter {
  new(this.kind, this.p);

  final IllustrationKind kind;
  final _Palette p;

  late final Paint _stroke = Paint()
    ..color = p.line
    ..style = PaintingStyle.stroke
    ..strokeWidth = 2.2
    ..strokeCap = StrokeCap.round
    ..strokeJoin = StrokeJoin.round;

  Paint _fill(Color c) => Paint()..color = c;

  @override
  void paint(Canvas canvas, Size size) {
    canvas.scale(size.width / 160, size.height / 120);
    _backdrop(canvas);
    switch (kind) {
      case IllustrationKind.notebook:
        _notebook(canvas);
      case IllustrationKind.search:
        _search(canvas);
      case IllustrationKind.calendar:
        _calendar(canvas);
      case IllustrationKind.chat:
        _chat(canvas);
      case IllustrationKind.offline:
        _offline(canvas);
      case IllustrationKind.trophy:
        _trophy(canvas);
      case IllustrationKind.plant:
        _plant(canvas);
      case IllustrationKind.book:
        _book(canvas);
      case IllustrationKind.bell:
        _bell(canvas);
      case IllustrationKind.wallet:
        _wallet(canvas);
    }
  }

  /// Mẩu giấy nghiêng phía sau (không phải blob mờ): hình chữ nhật bo góc,
  /// xoay nhẹ, màu `primarySoft`.
  void _backdrop(Canvas canvas) {
    canvas
      ..save()
      ..translate(80, 64)
      ..rotate(-0.06)
      ..drawRRect(
        RRect.fromRectAndRadius(
          const Rect.fromLTWH(-62, -44, 124, 88),
          const Radius.circular(14),
        ),
        _fill(p.fill),
      )
      ..restore();
    // Vài nét gạch "bút chì" bên lề.
    final dash = Paint()
      ..color = p.line.withValues(alpha: 0.35)
      ..strokeWidth = 1.6
      ..strokeCap = StrokeCap.round;
    canvas
      ..drawLine(const Offset(14, 22), const Offset(22, 18), dash)
      ..drawLine(const Offset(12, 30), const Offset(19, 28), dash)
      ..drawLine(const Offset(140, 100), const Offset(150, 96), dash);
  }

  void _star(Canvas canvas, Offset c, double r) {
    final path = Path();
    for (var i = 0; i < 10; i++) {
      final rad = i.isEven ? r : r * 0.45;
      final a = -math.pi / 2 + i * math.pi / 5;
      final pt = c + Offset(math.cos(a) * rad, math.sin(a) * rad);
      i == 0 ? path.moveTo(pt.dx, pt.dy) : path.lineTo(pt.dx, pt.dy);
    }
    path.close();
    canvas
      ..drawPath(path, _fill(p.accent))
      ..drawPath(path, _stroke..strokeWidth = 1.6);
    _stroke.strokeWidth = 2.2;
  }

  void _dot(Canvas canvas, Offset c, [double r = 5]) {
    canvas.drawCircle(c, r, _fill(p.accent));
  }

  RRect _r(double l, double t, double w, double h, double radius) =>
      RRect.fromRectAndRadius(
        Rect.fromLTWH(l, t, w, h),
        Radius.circular(radius),
      );

  void _paperRect(Canvas canvas, RRect r) {
    canvas
      ..drawRRect(r, _fill(p.paper))
      ..drawRRect(r, _stroke);
  }

  void _notebook(Canvas canvas) {
    // Vở mở hai trang.
    final left = Path()
      ..moveTo(80, 34)
      ..quadraticBezierTo(60, 26, 38, 30)
      ..lineTo(38, 92)
      ..quadraticBezierTo(60, 88, 80, 96)
      ..close();
    final right = Path()
      ..moveTo(80, 34)
      ..quadraticBezierTo(100, 26, 122, 30)
      ..lineTo(122, 92)
      ..quadraticBezierTo(100, 88, 80, 96)
      ..close();
    for (final page in [left, right]) {
      canvas
        ..drawPath(page, _fill(p.paper))
        ..drawPath(page, _stroke);
    }
    // Dòng kẻ ô li (mực tím nhạt) + lề đỏ.
    final rule = Paint()
      ..color = p.ink.withValues(alpha: 0.35)
      ..strokeWidth = 1.2;
    for (var y = 44.0; y <= 82; y += 9) {
      canvas
        ..drawLine(Offset(44, y), Offset(74, y + 1), rule)
        ..drawLine(Offset(86, y + 1), Offset(116, y), rule);
    }
    canvas
      ..drawLine(
        const Offset(50, 36),
        const Offset(50, 88),
        Paint()
          ..color = p.danger.withValues(alpha: 0.5)
          ..strokeWidth = 1.2,
      )
      // Bút chì nằm chéo.
      ..save()
      ..translate(112, 70)
      ..rotate(-0.8);
    final body = _r(-4, -26, 8, 40, 2);
    canvas
      ..drawRRect(body, _fill(p.accent))
      ..drawRRect(body, _stroke);
    final tip = Path()
      ..moveTo(-4, 14)
      ..lineTo(0, 22)
      ..lineTo(4, 14);
    canvas
      ..drawPath(tip, _fill(p.paper))
      ..drawPath(tip, _stroke)
      ..restore();
    _star(canvas, const Offset(132, 26), 7);
  }

  void _search(Canvas canvas) {
    _paperRect(canvas, _r(40, 28, 64, 74, 8));
    final rule = Paint()
      ..color = p.line.withValues(alpha: 0.3)
      ..strokeWidth = 2
      ..strokeCap = StrokeCap.round;
    for (var y = 44.0; y <= 84; y += 10) {
      canvas.drawLine(Offset(50, y), Offset(y > 70 ? 76 : 92, y), rule);
    }
    // Kính lúp.
    canvas
      ..drawCircle(const Offset(102, 62), 20, _fill(p.fill))
      ..drawCircle(const Offset(102, 62), 20, _stroke)
      ..drawLine(
        const Offset(116, 76),
        const Offset(130, 92),
        _stroke..strokeWidth = 5,
      );
    _stroke.strokeWidth = 2.2;
    canvas.drawArc(
      Rect.fromCircle(center: const Offset(102, 62), radius: 13),
      math.pi * 1.1,
      0.9,
      false,
      _stroke,
    );
    // Dấu hỏi viết tay.
    final q = Path()
      ..moveTo(20, 46)
      ..quadraticBezierTo(20, 36, 28, 36)
      ..quadraticBezierTo(36, 36, 35, 44)
      ..quadraticBezierTo(34, 50, 28, 52)
      ..lineTo(28, 58);
    canvas
      ..drawPath(q, _stroke..color = p.ink)
      ..drawCircle(const Offset(28, 65), 1.8, _fill(p.ink));
    _stroke.color = p.line;
    _dot(canvas, const Offset(136, 30));
  }

  void _calendar(Canvas canvas) {
    _paperRect(canvas, _r(42, 30, 76, 70, 10));
    canvas
      ..drawRRect(
        RRect.fromRectAndCorners(
          const Rect.fromLTWH(42, 30, 76, 18),
          topLeft: const Radius.circular(10),
          topRight: const Radius.circular(10),
        ),
        _fill(p.primary),
      )
      ..drawRRect(_r(42, 30, 76, 70, 10), _stroke)
      ..drawLine(const Offset(58, 24), const Offset(58, 36), _stroke)
      ..drawLine(const Offset(102, 24), const Offset(102, 36), _stroke);
    // Ô ngày.
    final cell = Paint()..color = p.line.withValues(alpha: 0.25);
    for (var r = 0; r < 3; r++) {
      for (var c = 0; c < 4; c++) {
        canvas.drawRRect(_r(50 + c * 16.5, 56 + r * 13.0, 9, 7, 2), cell);
      }
    }
    // Ngày được khoanh bằng mực tím.
    canvas.drawOval(
      const Rect.fromLTWH(80, 66, 22, 15),
      _stroke..color = p.ink,
    );
    _stroke.color = p.line;
    _star(canvas, const Offset(128, 30), 7);
  }

  void _chat(Canvas canvas) {
    final a = Path()
      ..addRRect(_r(32, 32, 66, 40, 16))
      ..moveTo(44, 70)
      ..lineTo(40, 84)
      ..lineTo(58, 72);
    canvas
      ..drawPath(a, _fill(p.paper))
      ..drawPath(a, _stroke);
    final b = Path()
      ..addRRect(_r(74, 56, 56, 34, 14))
      ..moveTo(118, 88)
      ..lineTo(124, 100)
      ..lineTo(108, 90);
    canvas
      ..drawPath(b, _fill(p.primary))
      ..drawPath(b, _stroke);
    for (var i = 0; i < 3; i++) {
      canvas
        ..drawCircle(Offset(52 + i * 13.0, 52), 3, _fill(p.line))
        ..drawCircle(Offset(92 + i * 10.0, 73), 2.4, _fill(p.paper));
    }
    _dot(canvas, const Offset(128, 34));
  }

  void _offline(Canvas canvas) {
    final cloud = Path()
      ..moveTo(46, 74)
      ..quadraticBezierTo(32, 74, 34, 60)
      ..quadraticBezierTo(36, 48, 50, 50)
      ..quadraticBezierTo(56, 32, 76, 34)
      ..quadraticBezierTo(96, 34, 100, 50)
      ..quadraticBezierTo(118, 48, 120, 62)
      ..quadraticBezierTo(120, 74, 106, 74)
      ..close();
    canvas
      ..drawPath(cloud, _fill(p.paper))
      ..drawPath(cloud, _stroke);
    // Dây đứt + tia.
    final wire = Path()
      ..moveTo(76, 74)
      ..lineTo(76, 84)
      ..moveTo(76, 92)
      ..quadraticBezierTo(76, 104, 92, 104);
    canvas
      ..drawPath(wire, _stroke)
      ..drawLine(const Offset(70, 86), const Offset(66, 84), _stroke)
      ..drawLine(const Offset(82, 88), const Offset(87, 86), _stroke)
      // Mắt buồn.
      ..drawCircle(const Offset(66, 56), 2.4, _fill(p.line))
      ..drawCircle(const Offset(88, 56), 2.4, _fill(p.line))
      ..drawArc(
        const Rect.fromLTWH(70, 62, 14, 10),
        math.pi * 1.15,
        math.pi * 0.7,
        false,
        _stroke,
      );
    _dot(canvas, const Offset(130, 30), 4);
  }

  void _trophy(Canvas canvas) {
    final cup = Path()
      ..moveTo(58, 30)
      ..lineTo(102, 30)
      ..lineTo(100, 52)
      ..quadraticBezierTo(96, 70, 80, 72)
      ..quadraticBezierTo(64, 70, 60, 52)
      ..close();
    canvas
      ..drawPath(cup, _fill(p.accent))
      ..drawPath(cup, _stroke)
      ..drawArc(
        const Rect.fromLTWH(44, 34, 20, 22),
        math.pi * 0.5,
        math.pi,
        false,
        _stroke,
      )
      ..drawArc(
        const Rect.fromLTWH(96, 34, 20, 22),
        -math.pi * 0.5,
        math.pi,
        false,
        _stroke,
      )
      ..drawLine(const Offset(80, 72), const Offset(80, 84), _stroke);
    _paperRect(canvas, _r(64, 84, 32, 12, 3));
    // Tia sáng.
    for (final (a, b) in [
      (const Offset(40, 22), const Offset(46, 28)),
      (const Offset(120, 22), const Offset(114, 28)),
      (const Offset(80, 12), const Offset(80, 20)),
    ]) {
      canvas.drawLine(a, b, _stroke);
    }
    _star(canvas, const Offset(30, 70), 6);
    _star(canvas, const Offset(132, 64), 5);
  }

  void _plant(Canvas canvas) {
    final pot = Path()
      ..moveTo(60, 72)
      ..lineTo(100, 72)
      ..lineTo(94, 102)
      ..lineTo(66, 102)
      ..close();
    canvas
      ..drawPath(pot, _fill(p.paper))
      ..drawPath(pot, _stroke)
      ..drawLine(const Offset(80, 72), const Offset(80, 46), _stroke);
    final leafL = Path()
      ..moveTo(80, 56)
      ..quadraticBezierTo(60, 54, 56, 38)
      ..quadraticBezierTo(74, 36, 80, 56);
    final leafR = Path()
      ..moveTo(80, 48)
      ..quadraticBezierTo(98, 44, 104, 28)
      ..quadraticBezierTo(84, 26, 80, 48);
    for (final leaf in [leafL, leafR]) {
      canvas
        ..drawPath(leaf, _fill(p.primary))
        ..drawPath(leaf, _stroke);
    }
    _dot(canvas, const Offset(118, 40), 6);
    // Mặt trời nhỏ.
    for (var i = 0; i < 6; i++) {
      final a = i * math.pi / 3;
      canvas.drawLine(
        const Offset(118, 40) + Offset(math.cos(a) * 9, math.sin(a) * 9),
        const Offset(118, 40) + Offset(math.cos(a) * 13, math.sin(a) * 13),
        _stroke..strokeWidth = 1.6,
      );
    }
    _stroke.strokeWidth = 2.2;
  }

  void _book(Canvas canvas) {
    final cover = Path()
      ..moveTo(30, 40)
      ..lineTo(80, 48)
      ..lineTo(130, 40)
      ..lineTo(130, 94)
      ..lineTo(80, 102)
      ..lineTo(30, 94)
      ..close();
    canvas.drawPath(cover, _fill(p.primary));
    final left = Path()
      ..moveTo(36, 34)
      ..quadraticBezierTo(60, 34, 80, 44)
      ..lineTo(80, 96)
      ..quadraticBezierTo(60, 86, 36, 88)
      ..close();
    final right = Path()
      ..moveTo(124, 34)
      ..quadraticBezierTo(100, 34, 80, 44)
      ..lineTo(80, 96)
      ..quadraticBezierTo(100, 86, 124, 88)
      ..close();
    for (final page in [left, right]) {
      canvas
        ..drawPath(page, _fill(p.paper))
        ..drawPath(page, _stroke);
    }
    canvas.drawPath(cover, _stroke);
    final rule = Paint()
      ..color = p.line.withValues(alpha: 0.3)
      ..strokeWidth = 2
      ..strokeCap = StrokeCap.round;
    for (var y = 50.0; y <= 74; y += 8) {
      canvas
        ..drawLine(Offset(44, y), Offset(70, y + 3), rule)
        ..drawLine(Offset(90, y + 3), Offset(116, y), rule);
    }
    _star(canvas, const Offset(132, 24), 7);
  }

  void _bell(Canvas canvas) {
    final bell = Path()
      ..moveTo(56, 84)
      ..quadraticBezierTo(62, 76, 62, 60)
      ..quadraticBezierTo(62, 38, 80, 36)
      ..quadraticBezierTo(98, 38, 98, 60)
      ..quadraticBezierTo(98, 76, 104, 84)
      ..close();
    canvas
      ..drawPath(bell, _fill(p.paper))
      ..drawPath(bell, _stroke)
      ..drawLine(const Offset(80, 28), const Offset(80, 36), _stroke)
      ..drawArc(const Rect.fromLTWH(72, 82, 16, 12), 0, math.pi, false, _stroke)
      ..drawArc(const Rect.fromLTWH(104, 46, 16, 22), -0.8, 1.6, false, _stroke)
      ..drawArc(
        const Rect.fromLTWH(40, 46, 16, 22),
        math.pi - 0.8,
        1.6,
        false,
        _stroke,
      );
    _dot(canvas, const Offset(98, 40), 6);
  }

  void _wallet(Canvas canvas) {
    _paperRect(canvas, _r(36, 40, 88, 58, 12));
    canvas
      ..drawRRect(_r(36, 40, 88, 16, 8), _fill(p.primary))
      ..drawRRect(_r(36, 40, 88, 58, 12), _stroke);
    _paperRect(canvas, _r(98, 62, 30, 18, 9));
    canvas.drawCircle(const Offset(108, 71), 3, _fill(p.line));
    // Đồng xu.
    for (final c in [const Offset(56, 30), const Offset(72, 22)]) {
      canvas
        ..drawCircle(c, 9, _fill(p.accent))
        ..drawCircle(c, 9, _stroke);
    }
  }

  @override
  bool shouldRepaint(_IllustrationPainter old) =>
      old.kind != kind || old.p != p;
}
