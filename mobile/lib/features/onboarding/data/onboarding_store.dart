import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

/// Nơi nhớ "đã xem hướng dẫn lần đầu" (Đợt 17).
abstract class OnboardingStore {
  /// `true` khi đã xem (hoặc không đọc được — không chặn người dùng).
  Future<bool> seen();
  Future<void> markSeen();
}

/// Lưu trong `flutter_secure_storage` như lựa chọn giao diện (khỏi thêm thư
/// viện). Lỗi đọc ⇒ coi như đã xem, để lỗi nền tảng không chắn app.
class SecureOnboardingStore implements OnboardingStore {
  new([FlutterSecureStorage? storage])
    : _storage = storage ?? const FlutterSecureStorage();

  static const key = 'tp.onboarding.v1';

  final FlutterSecureStorage _storage;

  @override
  Future<bool> seen() async {
    try {
      return await _storage.read(key: key) == '1';
    } on Object catch (e) {
      debugPrint('OnboardingStore: cannot read (${e.runtimeType})');
      return true;
    }
  }

  @override
  Future<void> markSeen() async {
    try {
      await _storage.write(key: key, value: '1');
    } on Object catch (e) {
      debugPrint('OnboardingStore: cannot write (${e.runtimeType})');
    }
  }
}

/// Bản trong bộ nhớ (test).
class MemoryOnboardingStore implements OnboardingStore {
  new({this.value = true});

  bool value;

  @override
  Future<bool> seen() async => value;

  @override
  Future<void> markSeen() async => value = true;
}

final onboardingStoreProvider = Provider<OnboardingStore>(
  (ref) => SecureOnboardingStore(),
);
