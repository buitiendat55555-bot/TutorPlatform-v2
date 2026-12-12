import 'dart:ui' show lerpDouble;

import 'package:flutter/material.dart';

/// Viền bo góc có "mép dày" phía dưới (docs/design/DINH-HUONG-GIAO-DIEN.md
/// mục 5): nút chính trông như một phím có độ dày, khi nhấn thì mép mỏng lại
/// (theme đổi [edge] theo `WidgetState.pressed`).
///
/// Mép được vẽ BÊN TRONG khung nút (không đổi kích thước bố cục), cắt theo
/// bo góc, nên an toàn với mọi chỗ đang dùng `FilledButton`.
class EdgedBorder extends OutlinedBorder {
  const new({
    required this.radius,
    this.edge = 3,
    this.edgeColor = Colors.transparent,
    super.side,
  });

  final double radius;
  final double edge;
  final Color edgeColor;

  BorderRadius get _br => BorderRadius.circular(radius);

  @override
  EdgeInsetsGeometry get dimensions => EdgeInsets.all(side.strokeInset);

  @override
  Path getInnerPath(Rect rect, {TextDirection? textDirection}) =>
      Path()..addRRect(_br.toRRect(rect).deflate(side.strokeInset));

  @override
  Path getOuterPath(Rect rect, {TextDirection? textDirection}) =>
      Path()..addRRect(_br.toRRect(rect));

  @override
  void paint(Canvas canvas, Rect rect, {TextDirection? textDirection}) {
    if (edge > 0 && edgeColor.a > 0) {
      canvas
        ..save()
        ..clipRRect(_br.toRRect(rect))
        ..drawRect(
          Rect.fromLTRB(rect.left, rect.bottom - edge, rect.right, rect.bottom),
          Paint()..color = edgeColor,
        )
        ..restore();
    }
    if (side.style != BorderStyle.none && side.width > 0) {
      final rrect = _br.toRRect(rect).deflate(side.strokeInset / 2);
      canvas.drawRRect(rrect, side.toPaint());
    }
  }

  @override
  ShapeBorder scale(double t) => EdgedBorder(
    radius: radius * t,
    edge: edge * t,
    edgeColor: edgeColor,
    side: side.scale(t),
  );

  @override
  EdgedBorder copyWith({
    BorderSide? side,
    double? radius,
    double? edge,
    Color? edgeColor,
  }) => EdgedBorder(
    radius: radius ?? this.radius,
    edge: edge ?? this.edge,
    edgeColor: edgeColor ?? this.edgeColor,
    side: side ?? this.side,
  );

  @override
  ShapeBorder? lerpFrom(ShapeBorder? a, double t) {
    if (a is EdgedBorder) {
      return EdgedBorder(
        radius: lerpDouble(a.radius, radius, t)!,
        edge: lerpDouble(a.edge, edge, t)!,
        edgeColor: Color.lerp(a.edgeColor, edgeColor, t)!,
        side: BorderSide.lerp(a.side, side, t),
      );
    }
    return super.lerpFrom(a, t);
  }

  @override
  ShapeBorder? lerpTo(ShapeBorder? b, double t) {
    if (b is EdgedBorder) return b.lerpFrom(this, t);
    return super.lerpTo(b, t);
  }

  @override
  bool operator ==(Object other) =>
      other is EdgedBorder &&
      other.radius == radius &&
      other.edge == edge &&
      other.edgeColor == edgeColor &&
      other.side == side;

  @override
  int get hashCode => Object.hash(radius, edge, edgeColor, side);
}
