/// Một đoạn của văn bản thuần: chữ hoặc đường dẫn http/https.
sealed class TextSegment {
  const new(this.text);

  final String text;
}

class PlainSegment extends TextSegment {
  const new(super.text);
}

class LinkSegment extends TextSegment {
  const new(super.text, this.uri);

  final Uri uri;
}

final RegExp _urlRe = RegExp(r'''https?://[^\s<>"'`]+''', caseSensitive: false);
final RegExp _trailing = RegExp(r'''[.,!?;:)\]}>'"]+$''');

/// Chỉ nhận http/https: `javascript:`, `data:`... không bao giờ thành link.
Uri? safeHttpUri(String raw) {
  final uri = Uri.tryParse(raw);
  if (uri == null || !uri.hasAuthority || uri.host.isEmpty) return null;
  final scheme = uri.scheme.toLowerCase();
  return scheme == 'http' || scheme == 'https' ? uri : null;
}

/// Tách văn bản thuần thành đoạn chữ + link `http(s)://` để render bằng
/// `TextSpan` (không HTML). Dấu câu cuối link (`.`, `)`...) trả lại phần chữ.
List<TextSegment> linkify(String text) {
  final out = <TextSegment>[];
  var last = 0;
  for (final match in _urlRe.allMatches(text)) {
    var raw = match.group(0)!;
    final trailing = _trailing.stringMatch(raw) ?? '';
    if (trailing.isNotEmpty) {
      raw = raw.substring(0, raw.length - trailing.length);
    }
    final uri = safeHttpUri(raw);
    if (uri == null) continue;
    if (match.start > last) {
      out.add(PlainSegment(text.substring(last, match.start)));
    }
    out.add(LinkSegment(raw, uri));
    last = match.start + raw.length;
  }
  if (last < text.length) out.add(PlainSegment(text.substring(last)));
  return out;
}
