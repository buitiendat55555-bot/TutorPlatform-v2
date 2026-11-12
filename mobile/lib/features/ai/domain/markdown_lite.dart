/// Markdown tối giản an toàn cho câu trả lời (A24): đoạn, danh sách `-`/`*`/
/// `1.`, **đậm**, `code`, khối code và chỉ số trích dẫn `[n]`. Không HTML,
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

final _bullet = RegExp(r'^\s*[-*]\s+(.*)$');
final _numbered = RegExp(r'^\s*\d+[.)]\s+(.*)$');
final _inline = RegExp(r'\*\*(.+?)\*\*|`([^`\n]+)`|\[(\d{1,2})\]');

/// Tách phần inline: **đậm**, `code`, `[n]`. Dấu chưa đóng (đang stream) giữ
/// nguyên là chữ thường.
List<MdInline> parseInline(String text) {
  final out = <MdInline>[];
  var last = 0;
  for (final m in _inline.allMatches(text)) {
    if (m.start > last) out.add(MdText(text.substring(last, m.start)));
    if (m.group(1) != null) {
      out.add(MdBold(m.group(1)!));
    } else if (m.group(2) != null) {
      out.add(MdCode(m.group(2)!));
    } else {
      out.add(MdCite(int.parse(m.group(3)!)));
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
  flushPara();
  flushList();
  return blocks;
}
