import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:url_launcher/url_launcher.dart';

/// Mở một URL ngoài ứng dụng. Chỉ nhận `http`/`https`/`mailto`; trả `false` nếu không
/// mở được. Tách thành provider để test thay bằng bản giả.
typedef UrlOpener = Future<bool> Function(Uri uri);

Future<bool> _openExternal(Uri uri) async {
  if (!const {'https', 'http', 'mailto'}.contains(uri.scheme)) return false;
  try {
    return await launchUrl(uri, mode: LaunchMode.externalApplication);
  } on Object {
    return false;
  }
}

final urlOpenerProvider = Provider<UrlOpener>((ref) => _openExternal);
