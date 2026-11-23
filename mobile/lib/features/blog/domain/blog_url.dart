/// URL an toàn cho nội dung blog (do quản trị nhập, lưu nguyên văn), cùng luật
/// với web (`safeUrl.ts`): liên kết chỉ `http`/`https`/`mailto` tuyệt đối; ảnh
/// chỉ `https`. Còn lại (`javascript:`, `data:`, tương đối, `//host`) ⇒ `null`.
Uri? safeBlogLink(String? raw) {
  final uri = _parse(raw);
  if (uri == null) return null;
  return switch (uri.scheme) {
    'http' || 'https' => uri.host.isEmpty ? null : uri,
    'mailto' => uri.path.isEmpty ? null : uri,
    _ => null,
  };
}

/// Ảnh blog (bìa hoặc trong bài): chỉ `https` có host.
Uri? safeBlogImage(String? raw) {
  final uri = _parse(raw);
  if (uri == null || uri.scheme != 'https' || uri.host.isEmpty) return null;
  return uri;
}

Uri? _parse(String? raw) {
  final text = raw?.trim();
  if (text == null || text.isEmpty) return null;
  final uri = Uri.tryParse(text);
  if (uri == null || !uri.hasScheme) return null;
  return uri;
}
