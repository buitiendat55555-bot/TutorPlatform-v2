import 'dart:convert';

import 'package:flutter/foundation.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

/// Ghi nhớ học viên đã xác nhận biết lớp đang ghi lời giảng (theo buổi học)
/// để hộp xác nhận chỉ hiện lần đầu vào phòng.
abstract class LectureConsentStore {
  Future<bool> acknowledged(String sessionId);
  Future<void> acknowledge(String sessionId);
}

/// Lưu danh sách id buổi (tối đa [maxEntries], bỏ cũ nhất) trong
/// `flutter_secure_storage` sẵn có. Lỗi đọc/ghi ⇒ coi như chưa xác nhận.
class SecureLectureConsentStore implements LectureConsentStore {
  new([FlutterSecureStorage? storage])
    : _storage = storage ?? const FlutterSecureStorage();

  static const key = 'tp.lecture.ack';
  static const maxEntries = 50;

  final FlutterSecureStorage _storage;

  Future<List<String>> _read() async {
    try {
      final raw = await _storage.read(key: key);
      if (raw == null) return [];
      return (jsonDecode(raw) as List).whereType<String>().toList();
    } on Object catch (e) {
      debugPrint('LectureConsentStore: cannot read (${e.runtimeType})');
      return [];
    }
  }

  @override
  Future<bool> acknowledged(String sessionId) async =>
      (await _read()).contains(sessionId);

  @override
  Future<void> acknowledge(String sessionId) async {
    final ids = (await _read())
      ..remove(sessionId)
      ..add(sessionId);
    final kept = ids.length > maxEntries
        ? ids.sublist(ids.length - maxEntries)
        : ids;
    try {
      await _storage.write(key: key, value: jsonEncode(kept));
    } on Object catch (e) {
      debugPrint('LectureConsentStore: cannot write (${e.runtimeType})');
    }
  }
}
