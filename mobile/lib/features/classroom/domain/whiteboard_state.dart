import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/foundation.dart';

/// Công cụ vẽ (tên khớp `StrokeDto.tool` của hợp đồng).
enum StrokeTool {
  pen,
  highlighter,
  eraser,
  line,
  rect,
  ellipse,
  text;

  bool get isFreehand =>
      this == StrokeTool.pen ||
      this == StrokeTool.highlighter ||
      this == StrokeTool.eraser;

  bool get isShape =>
      this == StrokeTool.line ||
      this == StrokeTool.rect ||
      this == StrokeTool.ellipse;

  /// Độ dày mặc định (1..50), đơn vị phần nghìn chiều rộng bảng; với chữ là
  /// cỡ chữ. Khớp web `TOOL_WIDTH`.
  int get defaultWidth => switch (this) {
    StrokeTool.pen => 3,
    StrokeTool.highlighter => 18,
    StrokeTool.eraser => 28,
    StrokeTool.line || StrokeTool.rect || StrokeTool.ellipse => 3,
    StrokeTool.text => 22,
  };

  static StrokeTool? parse(Object? v) {
    for (final t in values) {
      if (t.name == v) return t;
    }
    return null;
  }
}

/// Giới hạn theo hợp đồng.
const int maxPointsPerStroke = 2000;
const int maxTextLength = 500;
const int clientDrawEventsPerSecond = 50;

/// Bảng 6 màu cố định. Đây là DỮ LIỆU nét vẽ gửi qua hub (`"#RRGGBB"`), không
/// phải màu giao diện (giống web `PALETTE`).
const List<({String id, String hex})> boardPalette = [
  (id: 'ink', hex: '#1B1F23'),
  (id: 'moss', hex: '#0F5C4D'),
  (id: 'clay', hex: '#C2612C'),
  (id: 'red', hex: '#B42318'),
  (id: 'blue', hex: '#1F5FA8'),
  (id: 'yellow', hex: '#D9A21B'),
];

/// Tỉ lệ khung bảng cố định 16:10 để toạ độ chuẩn hoá khớp mọi thiết bị.
const double boardAspect = 16 / 10;

double _round4(double v) => (v * 10000).roundToDouble() / 10000;
double _clamp01(double v) => v < 0 ? 0 : (v > 1 ? 1 : v);

/// Điểm chuẩn hoá 0..1, đã làm tròn 4 chữ số thập phân.
@immutable
class BoardPoint {
  const new(this.x, this.y);

  /// Từ toạ độ cục bộ (px) trong khung [width] x [height].
  factory fromLocal(double dx, double dy, double width, double height) {
    if (width <= 0 || height <= 0) return const BoardPoint(0, 0);
    return BoardPoint(
      _round4(_clamp01(dx / width)),
      _round4(_clamp01(dy / height)),
    );
  }

  final double x;
  final double y;

  @override
  bool operator ==(Object other) =>
      other is BoardPoint && other.x == x && other.y == y;

  @override
  int get hashCode => Object.hash(x, y);
}

/// `StrokeDto`.
@immutable
class Stroke {
  const new({
    required this.id,
    required this.tool,
    required this.color,
    required this.width,
    required this.points,
    this.text,
  });

  /// Nét từ JSON của server; `null` nếu sai định dạng (bỏ qua, không ném).
  /// Giới hạn theo `docs/realtime-contract.md` (StrokeDto).
  static const int maxStrokePoints = 2000;
  static const int minStrokeWidth = 1;
  static const int maxStrokeWidth = 50;

  static Stroke? tryParse(Object? json) {
    if (json is! Map) return null;
    final tool = StrokeTool.parse(json['tool']);
    final id = json['id'];
    final rawPoints = json['points'];
    if (tool == null || id is! String || rawPoints is! List) return null;
    final points = <BoardPoint>[];
    for (final p in rawPoints) {
      if (points.length >= maxStrokePoints) break; // hợp đồng: ≤ 2000 điểm
      if (p is List && p.length >= 2 && p[0] is num && p[1] is num) {
        points.add(
          BoardPoint((p[0] as num).toDouble(), (p[1] as num).toDouble()),
        );
      }
    }
    if (points.isEmpty) return null;
    return Stroke(
      id: id,
      tool: tool,
      color: json['color'] is String ? json['color'] as String : '#1B1F23',
      width: ((json['width'] as num?)?.toInt() ?? tool.defaultWidth).clamp(
        minStrokeWidth,
        maxStrokeWidth,
      ),
      points: points,
      text: json['text'] as String?,
    );
  }

  final String id;
  final StrokeTool tool;
  final String color;
  final int width;
  final List<BoardPoint> points;
  final String? text;

  Map<String, Object?> toJson() => {
    'id': id,
    'tool': tool.name,
    'color': color,
    'width': width,
    'points': [
      for (final p in points) [p.x, p.y],
    ],
    'text': text,
  };
}

/// Cắt danh sách điểm thành các đoạn <= [max] điểm; đoạn sau bắt đầu bằng
/// điểm cuối đoạn trước để liền nét.
List<List<T>> splitPoints<T>(List<T> points, int max) {
  if (points.length <= max) return [points];
  final out = <List<T>>[];
  var start = 0;
  while (start < points.length - 1) {
    final end = math.min(points.length, start + max);
    out.add(points.sublist(start, end));
    start = end - 1;
  }
  return out;
}

int _counter = 0;

/// Id nét: 1..64 ký tự `[A-Za-z0-9_.:-]`, duy nhất trong phòng.
String newStrokeId(String userId, [math.Random? random]) {
  _counter = (_counter + 1) % 1000000;
  final who = userId.replaceAll(RegExp('[^A-Za-z0-9]'), '');
  final prefix = who.length > 12 ? who.substring(0, 12) : who;
  final rnd = (random ?? math.Random()).nextInt(1 << 20).toRadixString(36);
  return '$prefix.${DateTime.now().millisecondsSinceEpoch.toRadixString(36)}'
      '.${_counter.toRadixString(36)}.$rnd';
}

/// Hàng đợi gửi sự kiện vẽ/undo: cửa sổ trượt 1 giây, tối đa
/// [maxPerSecond] sự kiện (server giới hạn 60). Sự kiện thừa được HOÃN, không
/// bỏ.
class RateLimitedQueue<T> {
  new(
    this._send, {
    this.maxPerSecond = clientDrawEventsPerSecond,
    DateTime Function()? now,
  }) : _now = now ?? DateTime.now;

  final void Function(T item) _send;
  final int maxPerSecond;
  final DateTime Function() _now;

  final List<T> _queue = [];
  final List<DateTime> _sentAt = [];
  Timer? _timer;
  bool _disposed = false;

  int get size => _queue.length;

  void push(T item) {
    if (_disposed) return;
    _queue.add(item);
    if (_timer == null) _drain();
  }

  void _drain() {
    _timer = null;
    final t = _now();
    while (_sentAt.isNotEmpty &&
        t.difference(_sentAt.first) >= const Duration(seconds: 1)) {
      _sentAt.removeAt(0);
    }
    while (_queue.isNotEmpty && _sentAt.length < maxPerSecond) {
      _sentAt.add(t);
      _send(_queue.removeAt(0));
    }
    if (_queue.isNotEmpty) {
      final wait = const Duration(seconds: 1) - t.difference(_sentAt.first);
      _timer = Timer(
        wait < const Duration(milliseconds: 1)
            ? const Duration(milliseconds: 1)
            : wait,
        _drain,
      );
    }
  }

  void dispose() {
    _disposed = true;
    _timer?.cancel();
    _timer = null;
    _queue.clear();
  }
}

class _Draft {
  new(this.tool, this.color, this.width, this.points, this.flushedAt);

  final StrokeTool tool;
  final String color;
  final int width;
  List<BoardPoint> points;
  final List<String> committed = [];
  DateTime flushedAt;
}

/// Trạng thái bảng trắng cộng tác: danh sách nét theo thứ tự vẽ (bỏ trùng
/// theo `id`), nét đang kéo, công cụ/màu, hoàn tác nét của mình. Không phụ
/// thuộc Flutter UI (renderer chỉ đọc [strokes] và [draft]).
class WhiteboardState extends ChangeNotifier {
  new({
    required this.userId,
    this.onStroke,
    this.onUndo,
    DateTime Function()? now,
    this.liveFlushInterval = const Duration(milliseconds: 400),
  }) : _now = now ?? DateTime.now;

  final String userId;

  /// Nét mới của mình (đã thêm vào bảng cục bộ) cần gửi lên hub.
  final void Function(Stroke stroke)? onStroke;

  /// Yêu cầu gỡ nét của mình (id) trên hub.
  final void Function(String strokeId)? onUndo;
  final DateTime Function() _now;
  final Duration liveFlushInterval;

  final List<Stroke> _strokes = [];
  final List<List<String>> _mine = [];
  _Draft? _draft;

  StrokeTool tool = StrokeTool.pen;
  String color = boardPalette.first.hex;

  List<Stroke> get strokes => List.unmodifiable(_strokes);
  int get strokeCount => _strokes.length;

  /// Nét đang kéo (để vẽ lớp phủ), `null` nếu không có.
  Stroke? get draft {
    final d = _draft;
    if (d == null || d.points.isEmpty) return null;
    return Stroke(
      id: 'live',
      tool: d.tool,
      color: d.color,
      width: d.width,
      points: d.points,
    );
  }

  bool get canUndo => _mine.any((ids) => ids.any(_has));

  bool _has(String id) => _strokes.any((s) => s.id == id);

  void selectTool(StrokeTool value) {
    tool = value;
    notifyListeners();
  }

  void selectColor(String hex) {
    color = hex;
    notifyListeners();
  }

  // ---- Từ hub ----

  /// Nạp trạng thái bảng từ `JoinSession` (bỏ trùng id).
  void reset(Iterable<Stroke> strokes) {
    _strokes.clear();
    final seen = <String>{};
    for (final s in strokes) {
      if (seen.add(s.id)) _strokes.add(s);
    }
    notifyListeners();
  }

  /// Nét của người khác (hoặc nét tới trùng với snapshot). `true` nếu thêm.
  bool add(Stroke stroke) {
    if (_has(stroke.id)) return false;
    _strokes.add(stroke);
    notifyListeners();
    return true;
  }

  void remove(Iterable<String> ids) {
    final set = ids.toSet();
    final before = _strokes.length;
    _strokes.removeWhere((s) => set.contains(s.id));
    if (_strokes.length != before) notifyListeners();
  }

  void clear() {
    _strokes.clear();
    _mine.clear();
    notifyListeners();
  }

  // ---- Vẽ ----

  void pointerDown(BoardPoint p) {
    if (tool == StrokeTool.text) return;
    _draft = _Draft(
      tool,
      color,
      tool.defaultWidth,
      tool.isShape ? [p, p] : [p],
      _now(),
    );
    notifyListeners();
  }

  void pointerMove(BoardPoint p) {
    final d = _draft;
    if (d == null) return;
    if (d.tool.isFreehand) {
      d.points = [...d.points, p];
      if (d.points.length >= maxPointsPerStroke ||
          _now().difference(d.flushedAt) >= liveFlushInterval) {
        _flushChunk(d);
      }
    } else {
      d.points = [d.points.first, p];
    }
    notifyListeners();
  }

  void pointerUp() {
    final d = _draft;
    if (d == null) return;
    _draft = null;
    if (d.tool.isFreehand) {
      // Chấm đơn vẫn là một nét; phần thừa 1 điểm sau khi đã gửi đoạn thì bỏ.
      if (d.points.length >= 2 || d.committed.isEmpty) _commit(d, d.points);
    } else {
      final a = d.points.first;
      final b = d.points.last;
      if ((a.x - b.x).abs() + (a.y - b.y).abs() > 0.002) _commit(d, d.points);
    }
    if (d.committed.isNotEmpty) _mine.add(d.committed);
    notifyListeners();
  }

  void cancelDrawing() {
    if (_draft == null) return;
    _draft = null;
    notifyListeners();
  }

  /// Đặt chữ tại [p].
  void placeText(BoardPoint p, String raw) {
    var value = raw.trim();
    if (value.length > maxTextLength) value = value.substring(0, maxTextLength);
    if (value.isEmpty) return;
    final d = _Draft(StrokeTool.text, color, StrokeTool.text.defaultWidth, [
      p,
    ], _now());
    _commit(d, d.points, text: value);
    _mine.add(d.committed);
    notifyListeners();
  }

  /// Nét tự do dài được gửi từng đoạn để bên kia thấy gần như trực tiếp.
  void _flushChunk(_Draft d) {
    if (d.points.length < 2) return;
    final chunks = splitPoints(d.points, maxPointsPerStroke);
    for (final c in chunks) {
      if (c.length >= 2) _commit(d, c);
    }
    d
      ..points = [d.points.last]
      ..flushedAt = _now();
  }

  void _commit(_Draft d, List<BoardPoint> points, {String? text}) {
    final parts = splitPoints(points, maxPointsPerStroke);
    for (final part in parts) {
      final stroke = Stroke(
        id: newStrokeId(userId),
        tool: d.tool,
        color: d.color,
        width: d.width,
        points: List.unmodifiable(part),
        text: text,
      );
      d.committed.add(stroke.id);
      _strokes.add(stroke);
      onStroke?.call(stroke);
    }
  }

  /// Hoàn tác nét gần nhất của mình còn trên bảng (gồm mọi đoạn của nét).
  void undo() {
    while (_mine.isNotEmpty) {
      final ids = _mine.removeLast().where(_has).toList();
      if (ids.isEmpty) continue;
      remove(ids);
      ids.forEach(onUndo?.call ?? (_) {});
      return;
    }
  }
}
