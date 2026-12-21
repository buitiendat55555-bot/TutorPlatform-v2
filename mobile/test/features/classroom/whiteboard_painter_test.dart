import 'dart:typed_data';
import 'dart:ui' as ui;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/whiteboard_state.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/whiteboard_painter.dart';

/// Đợt 12: bảng trắng là trang vở ô li; tẩy phải lộ lại dòng kẻ/lề đỏ chứ
/// không tô trắng đè lên.
Future<ByteData> _render(WhiteboardState board, Size size) async {
  final recorder = ui.PictureRecorder();
  WhiteboardPainter(board: board).paint(Canvas(recorder), size);
  final image = await recorder.endRecording().toImage(
    size.width.toInt(),
    size.height.toInt(),
  );
  return (await image.toByteData())!;
}

Color _pixel(ByteData d, int width, int x, int y) {
  final i = (y * width + x) * 4;
  return Color.fromARGB(
    d.getUint8(i + 3),
    d.getUint8(i),
    d.getUint8(i + 1),
    d.getUint8(i + 2),
  );
}

/// Dòng kẻ 1 px bị khử răng cưa ⇒ so "ánh tím của dòng kẻ" thay vì đúng màu.
Matcher _gridTint = predicate<Color>(
  (c) => c != boardPaper && c.b > c.r && c.b > c.g,
  'ánh tím của dòng kẻ ô',
);

void main() {
  const size = Size(400, 225);
  const cell = 400 * boardCellPerMille / 1000; // 25 px

  Stroke line(String id, StrokeTool tool, int width, String color) => Stroke(
    id: id,
    tool: tool,
    color: color,
    width: width,
    points: const [BoardPoint(0, 0.5), BoardPoint(1, 0.5)],
  );

  test('giấy có lề đỏ và cột kẻ ô', () async {
    final board = WhiteboardState(userId: 'me');
    final d = await _render(board, size);
    expect(_pixel(d, 400, cell.toInt(), 10), isNot(boardPaper));
    expect(_pixel(d, 400, (cell * 2).toInt(), 10), _gridTint);
    expect(_pixel(d, 400, (cell * 1.5).toInt(), 3), boardPaper);
  });

  test('tẩy xoá nét và lộ lại dòng kẻ bên dưới', () async {
    final board = WhiteboardState(userId: 'me')
      ..reset([
        line('pen', StrokeTool.pen, 40, '#E5484D'),
        line('era', StrokeTool.eraser, 50, '#FFFFFF'),
      ]);
    final d = await _render(board, size);
    const y = 112;
    expect(_pixel(d, 400, (cell * 2).toInt(), y), _gridTint);
    expect(
      _pixel(d, 400, (cell * 2.5).toInt(), y),
      isNot(const Color(0xFFE5484D)),
    );
  });

  test('nét bút vẫn đè lên giấy', () async {
    final board = WhiteboardState(userId: 'me')
      ..reset([line('pen', StrokeTool.pen, 40, '#E5484D')]);
    final d = await _render(board, size);
    expect(_pixel(d, 400, (cell * 2).toInt(), 112), const Color(0xFFE5484D));
  });
}
