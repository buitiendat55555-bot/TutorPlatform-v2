/// Markdown tối giản an toàn cho câu trả lời (A24): đoạn, danh sách `-`/`*`/
/// `1.`, **đậm**, `code`, khối code, chỉ số trích dẫn `[n]` và công thức toán
/// LaTeX (`$…$`, `\(…\)`, `$$…$$`, `\[…\]` cả giữa dòng lẫn khối riêng). Không
/// HTML, không ảnh, không liên kết. Đầu ra là cây dữ liệu để dựng `TextSpan`.
sealed class MdInline {
  const new();
}

class MdText extends MdInline {
  const new(this.text);

  final String text;
}

class MdBold extends MdInline {
  const new(this.text);

  final String text;
}

class MdCode extends MdInline {
  const new(this.text);

  final String text;
}

/// `[n]` ⇒ chip trích dẫn.
class MdCite extends MdInline {
  const new(this.index);

  final int index;
}

/// Công thức LaTeX trong dòng. [display]: viết bằng `$$…$$` hoặc `[…]` giữa
/// câu ⇒ vẽ cỡ "display" nhưng vẫn nằm trong dòng chữ.
class MdMath extends MdInline {
  const new(this.tex, {this.display = false});

  final String tex;
  final bool display;
}

sealed class MdBlock {
  const new();
}

class MdParagraph extends MdBlock {
  const new(this.spans);

  final List<MdInline> spans;
}

class MdList extends MdBlock {
  const new({required this.ordered, required this.items, this.start = 1});

  final bool ordered;

  /// Số của mục đầu (danh sách có số). Đợt 12: model hay chen gạch đầu dòng
  /// giữa "1." và "2." ⇒ danh sách bị tách; giữ số thật để không hiện "1." mãi.
  final int start;
  final List<List<MdInline>> items;
}

class MdCodeBlock extends MdBlock {
  const new(this.code);

  final String code;
}

/// Công thức LaTeX dạng khối (một dòng riêng).
class MdMathBlock extends MdBlock {
  const new(this.tex);

  final String tex;
}

final _bullet = RegExp(r'^\s*[-*]\s+(.*)$');
final _numbered = RegExp(r'^\s*(\d+)[.)]\s+(.*)$');

/// Một dòng là công thức khối: `$$…$$` hoặc `\[…\]`.
final _mathBlockLine = RegExp(r'^\s*(?:\$\$(.+)\$\$|\\\[(.+)\\\])\s*$');

/// Mở/đóng công thức khối nhiều dòng.
bool _isMathFence(String line) {
  final t = line.trim();
  return t == r'$$' || t == r'\[' || t == r'\]';
}

final _cite = RegExp(r'\[(\d{1,2})\]');
final _digit = RegExp(r'\d');
final _space = RegExp(r'\s');

/// Tách phần inline (Đợt 10 viết lại thành bộ quét tay): **đậm**, `code`,
/// `[n]`, và công thức ở MỌI vị trí trong dòng:
/// - `$…$`, `\(…\)`: công thức trong dòng;
/// - `$$…$$`, `\[…\]`: công thức "display" nằm giữa câu (trước đây hiện thô
///   `$$x_1 + x_2$$` ở màn Chụp bài tập); được phép xuống dòng bên trong.
/// `$` đơn chỉ là công thức khi ký tự sau không phải khoảng trắng, ký tự trước
/// dấu đóng không phải khoảng trắng và sau dấu đóng không phải chữ số — để
/// "giá $5 và $10" vẫn là chữ. `\$` là dấu đô la. Dấu chưa đóng (đang stream)
/// giữ nguyên là chữ thường.
List<MdInline> parseInline(String text) {
  final out = <MdInline>[];
  final plain = StringBuffer();
  void flush() {
    if (plain.isEmpty) return;
    out.add(MdText(plain.toString()));
    plain.clear();
  }

  void emit(MdInline node) {
    flush();
    out.add(node);
  }

  bool isSpace(int i) => i < text.length && _space.hasMatch(text[i]);

  var i = 0;
  while (i < text.length) {
    // `\$` ⇒ dấu đô la thường.
    if (text.startsWith(r'\$', i)) {
      plain.write(r'$');
      i += 2;
      continue;
    }
    if (text.startsWith('**', i)) {
      final end = text.indexOf('**', i + 2);
      if (end > i + 2) {
        emit(MdBold(text.substring(i + 2, end)));
        i = end + 2;
        continue;
      }
    }
    if (text.startsWith('`', i)) {
      final end = text.indexOf('`', i + 1);
      if (end > i + 1 && !text.substring(i + 1, end).contains('\n')) {
        emit(MdCode(text.substring(i + 1, end)));
        i = end + 1;
        continue;
      }
    }
    if (text.startsWith(r'\(', i) || text.startsWith(r'\[', i)) {
      final display = text[i + 1] == '[';
      final close = display ? r'\]' : r'\)';
      final end = text.indexOf(close, i + 2);
      if (end > i + 2) {
        final tex = text.substring(i + 2, end).trim();
        if (tex.isNotEmpty) {
          emit(MdMath(tex, display: display));
          i = end + 2;
          continue;
        }
      }
    }
    if (text.startsWith(r'$$', i)) {
      final end = text.indexOf(r'$$', i + 2);
      if (end > i + 2) {
        final tex = text.substring(i + 2, end).trim();
        if (tex.isNotEmpty) {
          emit(MdMath(tex, display: true));
          i = end + 2;
          continue;
        }
      }
      // `$$` chưa đóng (đang stream) ⇒ chữ thường, không thử như `$` đơn.
      plain.write(r'$$');
      i += 2;
      continue;
    }
    if (text.startsWith(r'$', i) && !isSpace(i + 1) && i + 1 < text.length) {
      final end = _closingDollar(text, i + 1);
      if (end != null) {
        emit(MdMath(text.substring(i + 1, end).trim()));
        i = end + 1;
        continue;
      }
    }
    if (text.startsWith('[', i)) {
      final m = _cite.matchAsPrefix(text, i);
      if (m != null) {
        emit(MdCite(int.parse(m.group(1)!)));
        i = m.end;
        continue;
      }
    }
    plain.write(text[i]);
    i++;
  }
  flush();
  return out;
}

/// Vị trí `$` đóng hợp lệ cho `$` mở ở [from] - 1, cùng dòng; `null` nếu không.
int? _closingDollar(String text, int from) {
  for (var j = from; j < text.length; j++) {
    final c = text[j];
    if (c == '\n') return null;
    if (c != r'$') continue;
    if (text[j - 1] == r'\') continue;
    // `$$` ở giữa ⇒ không phải dấu đóng của `$` đơn.
    if (j + 1 < text.length && text[j + 1] == r'$') return null;
    if (j == from || _space.hasMatch(text[j - 1])) return null;
    if (j + 1 < text.length && _digit.hasMatch(text[j + 1])) return null;
    return j;
  }
  return null;
}

List<MdBlock> parseMarkdown(String source) {
  final blocks = <MdBlock>[];
  final lines = source.replaceAll('\r\n', '\n').split('\n');
  final para = <String>[];
  List<List<MdInline>>? list;
  var listOrdered = false;
  var listStart = 1;
  var inCode = false;
  final code = <String>[];
  // Công thức khối nhiều dòng đang mở (`$$` hoặc `[` trên dòng riêng).
  List<String>? math;

  void flushPara() {
    if (para.isEmpty) return;
    blocks.add(MdParagraph(parseInline(para.join('\n'))));
    para.clear();
  }

  void flushList() {
    if (list == null) return;
    blocks.add(MdList(ordered: listOrdered, items: list!, start: listStart));
    list = null;
  }

  for (final line in lines) {
    if (line.trimLeft().startsWith('```')) {
      if (inCode) {
        blocks.add(MdCodeBlock(code.join('\n')));
        code.clear();
        inCode = false;
      } else {
        flushPara();
        flushList();
        inCode = true;
      }
      continue;
    }
    if (inCode) {
      code.add(line);
      continue;
    }
    if (math != null) {
      if (_isMathFence(line)) {
        blocks.add(MdMathBlock(math.join('\n').trim()));
        math = null;
      } else {
        math.add(line);
      }
      continue;
    }
    final single = _mathBlockLine.firstMatch(line);
    if (single != null) {
      flushPara();
      flushList();
      blocks.add(MdMathBlock((single.group(1) ?? single.group(2)!).trim()));
      continue;
    }
    // `\]` đứng một mình khi không có khối đang mở: coi là chữ thường.
    if (_isMathFence(line) && line.trim() != r'\]') {
      flushPara();
      flushList();
      math = [];
      continue;
    }
    if (line.trim().isEmpty) {
      flushPara();
      flushList();
      continue;
    }
    final b = _bullet.firstMatch(line);
    final n = _numbered.firstMatch(line);
    if (b != null || n != null) {
      flushPara();
      final ordered = n != null && b == null;
      if (list != null && listOrdered != ordered) flushList();
      if (list == null) {
        list = [];
        listStart = ordered ? (int.tryParse(n.group(1)!) ?? 1) : 1;
      }
      listOrdered = ordered;
      list!.add(parseInline(b != null ? b.group(1)! : n!.group(2)!));
      continue;
    }
    flushList();
    para.add(line);
  }
  // Khối code chưa đóng (đang stream) vẫn hiển thị.
  if (inCode) blocks.add(MdCodeBlock(code.join('\n')));
  // Công thức khối chưa đóng (đang stream): hiện như chữ, chờ dấu đóng.
  final open = math;
  if (open != null && open.isNotEmpty) {
    blocks.add(MdParagraph([MdText(open.join('\n'))]));
  }
  flushPara();
  flushList();
  return blocks;
}
