/// Chỉ nhận `next` là đường dẫn nội bộ (chống open redirect, như web W8):
/// bắt đầu bằng `/`, không phải `//` hay `/\`, không có ký tự điều khiển hay
/// dấu `\`. Trả `null` nếu không an toàn.
String? safeNext(String? next) {
  if (next == null || !next.startsWith('/')) return null;
  if (next.startsWith('//') || next.startsWith(r'/\')) return null;
  if (RegExp(r'[\u0000-\u001f\u007f\\]').hasMatch(next)) return null;
  return next;
}

/// `/dang-nhap?next=<đường dẫn hiện tại>`.
String loginLocation([String? next]) {
  final target = safeNext(next);
  return target == null
      ? '/dang-nhap'
      : '/dang-nhap?next=${Uri.encodeQueryComponent(target)}';
}
