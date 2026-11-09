/// Video giới thiệu: chỉ mở YouTube/Vimeo qua `https`. Đường dẫn được **dựng
/// lại từ ID** (không mở nguyên văn chuỗi người dùng nhập), giống
/// `web/src/features/tutors/videoEmbed.ts`.
const _youtubeHosts = {'youtube.com', 'www.youtube.com', 'm.youtube.com'};
const _vimeoHosts = {'vimeo.com', 'www.vimeo.com', 'player.vimeo.com'};
final _youtubeId = RegExp(r'^[A-Za-z0-9_-]{6,64}$');
final _vimeoId = RegExp(r'^\d{3,15}$');

Uri? safeVideoUri(String? raw) {
  if (raw == null || raw.trim().isEmpty) return null;
  final Uri url;
  try {
    url = Uri.parse(raw.trim());
  } on FormatException {
    return null;
  }
  if (url.scheme != 'https' || url.userInfo.isNotEmpty || url.hasPort) {
    return null;
  }
  final host = url.host.toLowerCase();
  final parts = url.pathSegments.where((s) => s.isNotEmpty).toList();

  String? youtubeId;
  if (host == 'youtu.be') {
    youtubeId = parts.firstOrNull;
  } else if (_youtubeHosts.contains(host) && parts.isNotEmpty) {
    if (parts[0] == 'watch') {
      youtubeId = url.queryParameters['v'];
    } else if (const {'embed', 'shorts', 'live'}.contains(parts[0])) {
      youtubeId = parts.length > 1 ? parts[1] : null;
    }
  }
  if (youtubeId != null) {
    return _youtubeId.hasMatch(youtubeId)
        ? Uri.https('www.youtube.com', '/watch', {'v': youtubeId})
        : null;
  }

  if (_vimeoHosts.contains(host)) {
    final id = host == 'player.vimeo.com'
        ? (parts.length > 1 && parts[0] == 'video' ? parts[1] : null)
        : parts.firstOrNull;
    return id != null && _vimeoId.hasMatch(id)
        ? Uri.https('vimeo.com', '/$id')
        : null;
  }
  return null;
}
