import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

/// Nơi lưu lựa chọn giao diện sáng/tối (bền qua lần mở app).
abstract class ThemePreferenceStore {
  Future<ThemeMode?> read();
  Future<void> write(ThemeMode mode);
}

/// Lưu trong `flutter_secure_storage` (đã có sẵn trong app, khỏi thêm thư
/// viện chỉ để giữ một giá trị). Lỗi đọc/ghi ⇒ theo hệ thống.
class SecureThemePreferenceStore implements ThemePreferenceStore {
  new([FlutterSecureStorage? storage])
    : _storage = storage ?? const FlutterSecureStorage();

  static const key = 'tp.theme';

  final FlutterSecureStorage _storage;

  @override
  Future<ThemeMode?> read() async {
    try {
      final raw = await _storage.read(key: key);
      return ThemeMode.values.where((m) => m.name == raw).firstOrNull;
    } on Object catch (e) {
      debugPrint('ThemePreferenceStore: cannot read (${e.runtimeType})');
      return null;
    }
  }

  @override
  Future<void> write(ThemeMode mode) async {
    try {
      await _storage.write(key: key, value: mode.name);
    } on Object catch (e) {
      debugPrint('ThemePreferenceStore: cannot write (${e.runtimeType})');
    }
  }
}

final themePreferenceStoreProvider = Provider<ThemePreferenceStore>(
  (ref) => SecureThemePreferenceStore(),
);

/// Chế độ giao diện: theo hệ thống (mặc định), sáng hoặc tối.
class ThemeModeController extends Notifier<ThemeMode> {
  bool _chosen = false;

  @override
  ThemeMode build() {
    unawaited(_load());
    return ThemeMode.system;
  }

  Future<void> _load() async {
    final saved = await ref.read(themePreferenceStoreProvider).read();
    // Người dùng đã chọn trong lúc đang đọc ⇒ giữ lựa chọn mới.
    if (saved != null && !_chosen) state = saved;
  }

  Future<void> set(ThemeMode mode) async {
    _chosen = true;
    state = mode;
    await ref.read(themePreferenceStoreProvider).write(mode);
  }
}

final NotifierProvider<ThemeModeController, ThemeMode> themeModeProvider =
    NotifierProvider<ThemeModeController, ThemeMode>(ThemeModeController.new);
