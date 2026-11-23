/// Bỏ HTML thô khỏi Markdown của blog (như `skipHtml` ở web): thẻ mở/đóng và
/// chú thích `<!-- -->` bị xoá, phần chữ giữa các thẻ giữ lại. KHÔNG đụng vào
/// khối mã (``` / ~~~), đoạn mã dòng (`...`) và liên kết tự động
/// (`<https://...>`, `<a@b.vn>`).
String stripRawHtml(String markdown) {
  final out = StringBuffer();
  var last = 0;
  for (final m in _fence.allMatches(markdown)) {
    out
      ..write(_stripOutsideInlineCode(markdown.substring(last, m.start)))
      ..write(m.group(0));
    last = m.end;
  }
  out.write(_stripOutsideInlineCode(markdown.substring(last)));
  return out.toString();
}

final _fence = RegExp(
  r'^[ ]{0,3}(`{3,}|~{3,})[^\n]*\n[\s\S]*?(?:^[ ]{0,3}\1[`~]*[ \t]*$|(?![\s\S]))',
  multiLine: true,
);

final _inlineCode = RegExp(r'(`+)[^`][\s\S]*?\1(?!`)');

final _tag = RegExp(
  r'<!--[\s\S]*?-->|<(?![A-Za-z][A-Za-z0-9+.\-]*:[^\s>]*>)(?![^\s<>@]+@[^\s<>]+>)/?[A-Za-z!?][^<>]*>',
);

String _stripOutsideInlineCode(String text) {
  final out = StringBuffer();
  var last = 0;
  for (final m in _inlineCode.allMatches(text)) {
    out
      ..write(text.substring(last, m.start).replaceAll(_tag, ''))
      ..write(m.group(0));
    last = m.end;
  }
  out.write(text.substring(last).replaceAll(_tag, ''));
  return out.toString();
}
