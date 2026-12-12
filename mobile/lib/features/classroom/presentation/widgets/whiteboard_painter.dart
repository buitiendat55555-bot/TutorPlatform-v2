import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';
import 'package:tutorplatform/features/classroom/domain/whiteboard_state.dart';

/// Màu giấy của bảng: luôn sáng ở cả hai chế độ để nét đọc được như nhau ở
/// hai phía (đây là nội dung bảng, không phải màu giao diện).
const Color boardPaper = Color(0xFFFFFFFF);

/// Đợt 12: bảng là một trang vở ô li — kẻ ô tím nhạt, lề đỏ. Màu cố định
/// (bản sáng của `gridLine`/`marginLine`) vì giấy bảng luôn sáng.
const Color boardGridLine = Color(0xFFE2E0F0);
const Color boardMarginLine = Color(0xFFF0B9B0);

/// Ô lớn của bảng theo phần nghìn chiều rộng (≈ 16 ô ngang): co giãn theo
/// bảng để mọi máy thấy cùng một lưới so với nét vẽ.
const double boardCellPerMille = 62.5;

/// Vẽ giấy ô li: 4 dòng mảnh mỗi ô, dòng đậm + cột dọc mỗi ô, lề đỏ ở cột 1.
void paintBoardPaper(Canvas canvas, Size size) {
  canvas.drawRect(Offset.zero & size, Paint()..color = boardPaper);
  final cell = size.width * boardCellPerMille / 1000;
  if (cell < 4) return;
  final thin = Paint()
    ..color = boardGridLine.withValues(alpha: 0.6)
    ..strokeWidth = 0.6;
  final bold = Paint()
    ..color = boardGridLine
    ..strokeWidth = 1;
  final step = cell / 4;
  var i = 1;
  for (var y = step; y < size.height; y += step, i++) {
    canvas.drawLine(
      Offset(0, y),
      Offset(size.width, y),
      i % 4 == 0 ? bold : thin,
    );
  }
  for (var x = cell; x < size.width; x += cell) {
    canvas.drawLine(Offset(x, 0), Offset(x, size.height), bold);
  }
  canvas.drawLine(
    Offset(cell, 0),
    Offset(cell, size.height),
    Paint()
      ..color = boardMarginLine
      ..strokeWidth = 1.4,
  );
}

/// `"#RRGGBB"` → màu; sai định dạng ⇒ mực đen.
Color parseHexColor(String hex) {
  final m = RegExp(r'^#([0-9a-fA-F]{6})$').firstMatch(hex);
  if (m == null) return const Color(0xFF1B1F23);
  return Color(0xFF000000 | int.parse(m.group(1)!, radix: 16));
}

/// Độ dày nét theo px: đơn vị là phần nghìn chiều rộng bảng.
double strokeWidthPx(int width, double boardWidth) =>
    math.max(1, width * boardWidth / 1000);

/// Vẽ lại toàn bộ bảng từ danh sách nét (+ nét đang kéo). Bản Dart của
/// `renderer.ts`; chữ vẽ bằng `TextPainter` (không có HTML).
class WhiteboardPainter extends CustomPainter {
  new({required this.board, this.fontFamily = 'BeVietnamPro'})
    : super(repaint: board);

  final WhiteboardState board;
  final String fontFamily;

  @override
  void paint(Canvas canvas, Size size) {
    canvas
      ..save()
      ..clipRect(Offset.zero & size);
    paintBoardPaper(canvas, size);
    // Nét nằm trên một lớp riêng: tẩy xoá điểm ảnh của lớp nét (lộ giấy ô li
    // bên dưới) thay vì tô trắng đè lên dòng kẻ.
    canvas.saveLayer(Offset.zero & size, Paint());
    for (final s in board.strokes) {
      drawStroke(canvas, s, size);
    }
    final draft = board.draft;
    if (draft != null) drawStroke(canvas, draft, size);
    canvas
      ..restore()
      ..restore();
  }

  void drawStroke(Canvas canvas, Stroke s, Size size) {
    final pts = s.points;
    if (pts.isEmpty) return;
    final lw = strokeWidthPx(s.width, size.width);
    final color = s.tool == StrokeTool.eraser
        ? boardPaper
        : parseHexColor(s.color);
    final alpha = s.tool == StrokeTool.highlighter ? 0.35 : 1.0;
    final paint = Paint()
      ..color = color.withValues(alpha: alpha)
      ..blendMode = s.tool == StrokeTool.eraser
          ? BlendMode.clear
          : BlendMode.srcOver
      ..strokeWidth = lw
      ..strokeCap = StrokeCap.round
      ..strokeJoin = StrokeJoin.round
      ..style = PaintingStyle.stroke;
    Offset at(BoardPoint p) => Offset(p.x * size.width, p.y * size.height);
    final p0 = at(pts.first);

    switch (s.tool) {
      case StrokeTool.text:
        final text = s.text;
        if (text == null || text.isEmpty) return;
        TextPainter(
            text: TextSpan(
              text: text,
              style: TextStyle(
                color: color,
                fontFamily: fontFamily,
                fontFamilyFallback: AppTypography.fallback,
                fontWeight: FontWeight.w500,
                fontSize: math.max(10, lw),
                height: 1.3,
              ),
            ),
            textDirection: TextDirection.ltr,
          )
          ..layout(maxWidth: math.max(40, size.width - p0.dx))
          ..paint(canvas, p0);
      case StrokeTool.line:
        canvas.drawLine(p0, at(pts.last), paint);
      case StrokeTool.rect:
        canvas.drawRect(Rect.fromPoints(p0, at(pts.last)), paint);
      case StrokeTool.ellipse:
        canvas.drawOval(Rect.fromPoints(p0, at(pts.last)), paint);
      case StrokeTool.pen || StrokeTool.highlighter || StrokeTool.eraser:
        if (pts.length == 1) {
          canvas.drawCircle(p0, lw / 2, paint..style = PaintingStyle.fill);
          return;
        }
        final path = ui.Path()..moveTo(p0.dx, p0.dy);
        for (final p in pts.skip(1)) {
          final o = at(p);
          path.lineTo(o.dx, o.dy);
        }
        canvas.drawPath(path, paint);
    }
  }

  @override
  bool shouldRepaint(WhiteboardPainter old) => old.board != board;
}
