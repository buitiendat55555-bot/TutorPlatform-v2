import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/features/ai/domain/spaced_repetition.dart';

/// Lưu tiến độ ôn ngay trên máy (theo người dùng + bộ thẻ) trong
/// `flutter_secure_storage` có sẵn — không thêm thư viện, không gửi đi đâu.
/// Lỗi đọc/ghi ⇒ coi như chưa ôn, không chặn người học.
class SecureFlashcardMemoryStore implements FlashcardMemoryStore {
  new(this._userId, [FlutterSecureStorage? storage])
    : _storage = storage ?? const FlutterSecureStorage();

  final String _userId;
  final FlutterSecureStorage _storage;

  String _key(String deckId) => 'tp.srs.$_userId.$deckId';

  @override
  Future<Map<String, CardMemory>> read(String deckId) async {
    try {
      return decodeMemory(await _storage.read(key: _key(deckId)));
    } on Object catch (e) {
      debugPrint('FlashcardMemoryStore: cannot read (${e.runtimeType})');
      return {};
    }
  }

  @override
  Future<void> write(String deckId, Map<String, CardMemory> memory) async {
    try {
      await _storage.write(key: _key(deckId), value: encodeMemory(memory));
    } on Object catch (e) {
      debugPrint('FlashcardMemoryStore: cannot write (${e.runtimeType})');
    }
  }
}

final flashcardMemoryStoreProvider = Provider<FlashcardMemoryStore>(
  (ref) => SecureFlashcardMemoryStore(ref.watch(currentUserIdProvider) ?? '-'),
);

final flashcardClockProvider = Provider<DateTime Function()>(
  (ref) => DateTime.now,
);

/// Rung khi vuốt: `threshold` lúc kéo qua ngưỡng, `commit` lúc chốt thẻ.
enum SwipeHaptic { threshold, commit }

final flashcardHapticProvider = Provider<Future<void> Function(SwipeHaptic)>(
  (ref) =>
      (k) => switch (k) {
        SwipeHaptic.threshold => HapticFeedback.selectionClick(),
        SwipeHaptic.commit => HapticFeedback.lightImpact(),
      },
);
