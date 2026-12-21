import 'dart:math' as math;

import 'package:flutter/scheduler.dart';
import 'package:flutter/widgets.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';

/// Câu trả lời AI hiện ra dạng "chạy chữ": token từ luồng SSE tới theo cục
/// không đều, widget này nhả chữ đều đặn (≥ [baseRate] ký tự/giây, tự tăng
/// tốc khi tụt lại xa để không trễ hơn ~[catchUp] so với luồng thật).
///
/// - Câu trả lời đã xong từ trước (mở lại lịch sử) ⇒ hiện ngay toàn bộ.
/// - Hệ điều hành bật "giảm chuyển động" ⇒ hiện ngay phần đã nhận.
/// - Luồng kết thúc khi chữ còn chạy ⇒ chạy nốt rồi tắt con trỏ.
class TypewriterMarkdown extends StatefulWidget {
  const new({
    required this.text,
    required this.streaming,
    this.hasCitation,
    this.onCitation,
    super.key,
  });

  final String text;
  final bool streaming;
  final bool Function(int index)? hasCitation;
  final void Function(int index)? onCitation;

  /// Tốc độ tối thiểu (ký tự/giây).
  static const double baseRate = 90;

  /// Thời gian tối đa để đuổi kịp phần đã nhận.
  static const Duration catchUp = Duration(milliseconds: 600);

  @override
  State<TypewriterMarkdown> createState() => _TypewriterMarkdownState();
}

class _TypewriterMarkdownState extends State<TypewriterMarkdown>
    with SingleTickerProviderStateMixin {
  late final Ticker _ticker = createTicker(_onTick);

  /// Số đơn vị UTF-16 đang hiện.
  late double _shown = widget.streaming ? 0 : widget.text.length.toDouble();
  Duration _last = Duration.zero;

  bool get _behind => _shown < widget.text.length;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (MediaQuery.disableAnimationsOf(context)) {
      _shown = widget.text.length.toDouble();
    }
    _sync();
  }

  @override
  void didUpdateWidget(TypewriterMarkdown old) {
    super.didUpdateWidget(old);
    // Văn bản bị thay hẳn (thử lại câu hỏi) ⇒ chạy lại từ đầu; chỉ nối thêm
    // (luồng đang tới) ⇒ giữ vị trí.
    final kept = old.text.substring(
      0,
      math.min(_shown.floor(), old.text.length),
    );
    if (!widget.text.startsWith(kept)) _shown = 0;
    if (_shown > widget.text.length) _shown = widget.text.length.toDouble();
    if (MediaQuery.disableAnimationsOf(context)) {
      _shown = widget.text.length.toDouble();
    }
    _sync();
  }

  void _sync() {
    if (_behind && !_ticker.isActive) {
      _last = Duration.zero;
      _ticker.start();
    } else if (!_behind && _ticker.isActive) {
      _ticker.stop();
    }
  }

  void _onTick(Duration elapsed) {
    final dt = (elapsed - _last).inMicroseconds / 1e6;
    _last = elapsed;
    final deficit = widget.text.length - _shown;
    if (deficit <= 0) {
      _ticker.stop();
      return;
    }
    final rate = math.max(
      TypewriterMarkdown.baseRate,
      deficit / (TypewriterMarkdown.catchUp.inMilliseconds / 1000),
    );
    setState(() {
      _shown = math.min(widget.text.length.toDouble(), _shown + rate * dt);
    });
    if (!_behind) _ticker.stop();
  }

  @override
  void dispose() {
    _ticker.dispose();
    super.dispose();
  }

  /// Cắt ở ranh giới an toàn (không tách đôi cặp surrogate của emoji/ký tự
  /// ngoài BMP).
  static String _cut(String s, int n) {
    if (n >= s.length) return s;
    if (n > 0 && _isHighSurrogate(s.codeUnitAt(n - 1))) {
      return s.substring(0, n - 1);
    }
    return s.substring(0, n);
  }

  static bool _isHighSurrogate(int unit) => unit >= 0xD800 && unit <= 0xDBFF;

  @override
  Widget build(BuildContext context) {
    final visible = _cut(widget.text, _shown.floor());
    return MarkdownText(
      text: visible,
      caret: widget.streaming || _behind,
      hasCitation: widget.hasCitation,
      onCitation: widget.onCitation,
    );
  }
}
