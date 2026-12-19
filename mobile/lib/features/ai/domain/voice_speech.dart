/// Chuyển câu trả lời (markdown + LaTeX) thành lời đọc cho TTS, và tách câu
/// dần khi câu trả lời đang stream để đọc sớm (Đợt 4 B3). Cách đọc từng ký
/// hiệu nằm trong [SpeechLexicon] (chuỗi `speechLexicon` của ARB), ở đây chỉ
/// có quy tắc.
library;

/// Bảng phát âm: `khoá=cách đọc;…`. Khoá là tên lệnh LaTeX (`Delta`, `pm`,
/// `leq`…), ký hiệu (`eq`, `plus`, `minus`, `lt`, `gt`, `mul`, `div`) hoặc
/// mẫu (`frac` = "%a phần %b", `sqrt`, `root` có `%n`, `pow` có `%e`,
/// `pow2`, `pow3`).
class SpeechLexicon {
  const new(this._words);

  factory parse(String source) => SpeechLexicon({
    for (final pair in source.split(';'))
      if (pair.indexOf('=') case final i when i > 0)
        pair.substring(0, i).trim(): pair.substring(i + 1).trim(),
  });

  final Map<String, String> _words;

  /// Cách đọc của [key]; rỗng nếu không có (ký hiệu bị bỏ qua khi đọc).
  String operator [](String key) => _words[key] ?? '';

  String template(String key, Map<String, String> values) {
    var s = this[key];
    values.forEach((k, v) => s = s.replaceAll('%$k', v));
    return s;
  }
}

final RegExp _fence = RegExp(r'```[\s\S]*?```');
final RegExp _display = RegExp(r'\$\$([\s\S]+?)\$\$');
final RegExp _inline = RegExp(r'\$([^$\n]+?)\$');
final RegExp _citation = RegExp(r'\[\d+(?:\s*,\s*\d+)*\]');
final RegExp _heading = RegExp(r'^\s{0,3}#{1,6}\s*', multiLine: true);
final RegExp _bullet = RegExp(r'^\s*[-*•]\s+', multiLine: true);
final RegExp _quote = RegExp(r'^\s*>\s?', multiLine: true);
final RegExp _emphasis = RegExp(r'(\*\*|__|\*|`)');
final RegExp _spaces = RegExp(r'[ \t]+');

/// Lời đọc của cả câu trả lời: bỏ định dạng, trích dẫn `[1]`, đọc công thức.
String spokenText(String markdown, SpeechLexicon lexicon) {
  var s = markdown.replaceAll(_fence, ' ');
  s = s.replaceAllMapped(_display, (m) => ' ${spokenMath(m[1]!, lexicon)} ');
  s = s.replaceAllMapped(_inline, (m) => spokenMath(m[1]!, lexicon));
  s = s
      .replaceAll(_citation, '')
      .replaceAll(_heading, '')
      .replaceAll(_bullet, '')
      .replaceAll(_quote, '')
      .replaceAll(_emphasis, '');
  return s
      .split('\n')
      .map((l) => l.replaceAll(_spaces, ' ').trim())
      .where((l) => l.isNotEmpty)
      .join('\n')
      .replaceAllMapped(RegExp(' ([,.;:!?])'), (m) => m[1]!);
}

final RegExp _frac = RegExp(r'\\[dt]?frac\s*\{([^{}]*)\}\s*\{([^{}]*)\}');
final RegExp _sqrtN = RegExp(r'\\sqrt\s*\[([^\]]*)\]\s*\{([^{}]*)\}');
final RegExp _sqrt = RegExp(r'\\sqrt\s*\{([^{}]*)\}');
final RegExp _pow = RegExp(r'\^\s*(?:\{([^{}]*)\}|(\w))');
final RegExp _sub = RegExp(r'_\s*(?:\{([^{}]*)\}|(\w))');
final RegExp _command = RegExp(r'\\([A-Za-z]+)');

/// Ký hiệu một ký tự → khoá trong bảng phát âm.
const Map<String, String> _symbols = {
  '≤': 'leq',
  '≥': 'geq',
  '<': 'lt',
  '>': 'gt',
  '=': 'eq',
  '+': 'plus',
  '-': 'minus',
  '−': 'minus',
  '*': 'mul',
  '/': 'div',
};

/// Lời đọc của một công thức LaTeX đơn giản (`2x^2 - 7x + 3 = 0`).
String spokenMath(String tex, SpeechLexicon lexicon) {
  var s = tex;
  // Lồng nhau: thay từ trong ra ngoài.
  for (var i = 0; i < 6; i++) {
    final before = s;
    s = s
        .replaceAllMapped(
          _frac,
          (m) => ' ${lexicon.template('frac', {'a': m[1]!, 'b': m[2]!})} ',
        )
        .replaceAllMapped(
          _sqrtN,
          (m) => ' ${lexicon.template('root', {'n': m[1]!, 'a': m[2]!})} ',
        )
        .replaceAllMapped(
          _sqrt,
          (m) => ' ${lexicon.template('sqrt', {'a': m[1]!})} ',
        );
    if (s == before) break;
  }
  s = s.replaceAllMapped(_pow, (m) {
    final e = (m[1] ?? m[2]!).trim();
    return switch (e) {
      '2' => ' ${lexicon['pow2']} ',
      '3' => ' ${lexicon['pow3']} ',
      r'\circ' => ' ${lexicon['circ']} ',
      _ => ' ${lexicon.template('pow', {'e': e})} ',
    };
  });
  s = s.replaceAllMapped(_sub, (m) => ' ${(m[1] ?? m[2]!).trim()} ');
  s = s.replaceAllMapped(_command, (m) => ' ${lexicon[m[1]!]} ');
  final out = StringBuffer();
  for (final ch in s.split('')) {
    if (ch == '{' || ch == '}') {
      out.write(' ');
    } else if (_symbols[ch] case final key?) {
      out.write(' ${lexicon[key]} ');
    } else {
      out.write(ch);
    }
  }
  return out.toString().replaceAll(RegExp(r'\s+'), ' ').trim();
}

/// Gom các mảnh `delta` và nhả ra từng câu trọn vẹn (không cắt giữa công
/// thức `$…$`, không coi "1." đầu dòng là hết câu).
class SentenceSplitter {
  final StringBuffer _buffer = StringBuffer();

  /// Câu ngắn hơn ngưỡng này được gộp với câu sau cho giọng đọc liền mạch.
  static const int minLength = 12;

  /// Thêm phần chữ mới; trả các câu đã trọn.
  List<String> add(String delta) {
    _buffer.write(delta);
    final text = _buffer.toString();
    final out = <String>[];
    var start = 0;
    var inMath = false;
    var i = 0;
    while (i < text.length) {
      final c = text[i];
      if (c == r'$') {
        // `$$` mở/đóng khối công thức như một dấu.
        if (i + 1 < text.length && text[i + 1] == r'$') i++;
        inMath = !inMath;
        i++;
        continue;
      }
      if (!inMath && _isBoundary(text, i)) {
        final piece = text.substring(start, i + 1).trim();
        if (piece.length >= minLength || c == '\n') {
          if (piece.isNotEmpty) out.add(piece);
          start = i + 1;
        }
      }
      i++;
    }
    _buffer
      ..clear()
      ..write(text.substring(start));
    return out;
  }

  /// Phần còn lại khi luồng kết thúc.
  String flush() {
    final rest = _buffer.toString().trim();
    _buffer.clear();
    return rest;
  }

  static bool _isBoundary(String s, int i) {
    final c = s[i];
    if (c == '\n') return true;
    if (!'.!?…:;'.contains(c)) return false;
    // Cần thấy ký tự sau (khoảng trắng) mới chắc là hết câu.
    if (i + 1 >= s.length || !RegExp(r'\s').hasMatch(s[i + 1])) return false;
    if (c == '.') {
      // "1. " / "a. " đầu dòng là số thứ tự, không phải hết câu.
      final lineStart = s.lastIndexOf('\n', i) + 1;
      final head = s.substring(lineStart, i).trim();
      if (RegExp(r'^(\d{1,2}|[a-zA-Z])$').hasMatch(head)) return false;
    }
    return true;
  }
}
