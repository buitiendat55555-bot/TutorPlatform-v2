/// Markdown tối giản an toàn cho câu trả lời (A24): đoạn, danh sách `-`/`*`/
/// `1.`, **đậm**, `code`, khối code, chỉ số trích dẫn `[n]` và công thức toán
/// LaTeX (`$…$`, `(…)` trong dòng; `$$…$$`, `[…]` thành khối). Không HTML,
/// không ảnh, không liên kết. Đầu ra là cây dữ liệu để dựng `TextSpan`.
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

/// Công thức LaTeX trong dòng.
class MdMath extends MdInline {
  const new(this.tex);

  final String tex;
}

sealed class MdBlock {
  const new();
}

class MdParagraph extends MdBlock {
  const new(this.spans);

  final List<MdInline> spans;
}

class MdList extends MdBlock {
  const new({required this.ordered, required this.items});

  final bool ordered;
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
final _numbered = RegExp(r'^\s*\d+[.)]\s+(.*)$');
// Toán trong dòng: `\(…\)` hoặc `$…$` (không bắt đầu/kết thúc bằng khoảng
// trắng, để "giá $5 và $10" không bị hiểu nhầm là công thức).
final _inline = RegExp(
  r'\*\*(.+?)\*\*|`([^`\n]+)`|\[(\d{1,2})\]'
  r'|\\\((.+?)\\\)|(?<![\\$])\$(?![\s$])([^$\n]+?)(?<!\s)\$(?!\d)',
);

/// Một dòng là công thức khối: `$$…$$` hoặc `\[…\]`.
final _mathBlockLine = RegExp(r'^\s*(?:\$\$(.+)\$\$|\\\[(.+)\\\])\s*$');

/// Mở/đóng công thức khối nhiều dòng.
bool _isMathFence(String line) {
  final t = line.trim();
  return t == r'$$' || t == r'\[' || t == r'\]';
}

/// Tách phần inline: **đậm**, `code`, `[n]`, công thức. Dấu chưa đóng (đang
/// stream) giữ nguyên là chữ thường.
List<MdInline> parseInline(String text) {
  final out = <MdInline>[];
  var last = 0;
  for (final m in _inline.allMatches(text)) {
    if (m.start > last) out.add(MdText(text.substring(last, m.start)));
    if (m.group(1) != null) {
      out.add(MdBold(m.group(1)!));
    } else if (m.group(2) != null) {
      out.add(MdCode(m.group(2)!));
    } else if (m.group(3) != null) {
      out.add(MdCite(int.parse(m.group(3)!)));
    } else {
      out.add(MdMath((m.group(4) ?? m.group(5)!).trim()));
    }
    last = m.end;
  }
  if (last < text.length) out.add(MdText(text.substring(last)));
  return out;
}

List<MdBlock> parseMarkdown(String source) {
  final blocks = <MdBlock>[];
  final lines = source.replaceAll('\r\n', '\n').split('\n');
  final para = <String>[];
  List<List<MdInline>>? list;
  var listOrdered = false;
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
    blocks.add(MdList(ordered: listOrdered, items: list!));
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
      list ??= [];
      listOrdered = ordered;
      list!.add(parseInline((b ?? n)!.group(1)!));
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
