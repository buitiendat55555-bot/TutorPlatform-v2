import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

/// Nhớ những huy hiệu người dùng đã thấy mở khoá (Đợt 17), để màn Thành tích
/// chỉ chúc mừng huy hiệu MỚI một lần.
abstract class BadgeSeenStore {
  /// `null` ⇒ chưa từng ghi (lần đầu mở màn: ghi lại, không chúc mừng huy
  /// hiệu cũ). Lỗi đọc cũng trả `null`.
  Future<Set<String>?> seen();
  Future<void> save(Set<String> codes);
}

/// Lưu trong `flutter_secure_storage` như hướng dẫn lần đầu (khỏi thêm thư
/// viện). Mỗi tài khoản trên máy dùng chung khoá — đủ cho app một người dùng.
class SecureBadgeSeenStore implements BadgeSeenStore {
  new([FlutterSecureStorage? storage])
    : _storage = storage ?? const FlutterSecureStorage();

  static const key = 'tp.badges.seen.v1';

  final FlutterSecureStorage _storage;

  @override
  Future<Set<String>?> seen() async {
    try {
      final raw = await _storage.read(key: key);
      if (raw == null) return null;
      return raw.split(',').where((c) => c.isNotEmpty).toSet();
    } on Object catch (e) {
      debugPrint('BadgeSeenStore: cannot read (${e.runtimeType})');
      return null;
    }
  }

  @override
  Future<void> save(Set<String> codes) async {
    try {
      await _storage.write(key: key, value: (codes.toList()..sort()).join(','));
    } on Object catch (e) {
      debugPrint('BadgeSeenStore: cannot write (${e.runtimeType})');
    }
  }
}

/// Bản trong bộ nhớ (test). Mặc định `null` ⇒ màn Thành tích không bật hộp
/// chúc mừng trong các test cũ.
class MemoryBadgeSeenStore implements BadgeSeenStore {
  new({this.value});

  Set<String>? value;

  @override
  Future<Set<String>?> seen() async => value;

  @override
  Future<void> save(Set<String> codes) async => value = {...codes};
}

final badgeSeenStoreProvider = Provider<BadgeSeenStore>(
  (ref) => SecureBadgeSeenStore(),
);

/// Huy hiệu vừa đạt mà chưa thấy, theo thứ tự trên lưới. `seen == null` (lần
/// đầu) ⇒ không có gì mới.
List<T> newlyEarned<T>(
  Iterable<T> badges, {
  required Set<String>? seen,
  required String Function(T) code,
  required bool Function(T) earned,
}) {
  if (seen == null) return const [];
  return [
    for (final b in badges)
      if (earned(b) && !seen.contains(code(b))) b,
  ];
}
