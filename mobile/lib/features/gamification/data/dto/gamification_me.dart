// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'gamification_me.freezed.dart';
part 'gamification_me.g.dart';

/// `GamificationBadgeDto`: một huy hiệu (đạt hoặc chưa).
@freezed
abstract class GamificationBadge with _$GamificationBadge {
  const factory GamificationBadge({
    required String code,
    required String name,
    required String description,
    required bool earned,
    DateTime? awardedAt,
  }) = _GamificationBadge;

  factory GamificationBadge.fromJson(Map<String, Object?> json) =>
      _$GamificationBadgeFromJson(json);
}

/// `XpEntryDto`: một lần cộng điểm. [kind] giữ nguyên chuỗi để loại mới của
/// backend không làm hỏng việc đọc (nhãn rơi về "Cộng điểm").
@freezed
abstract class XpEntry with _$XpEntry {
  const factory XpEntry({
    required String kind,
    required int points,
    required DateTime createdAt,
  }) = _XpEntry;

  factory XpEntry.fromJson(Map<String, Object?> json) =>
      _$XpEntryFromJson(json);
}

/// `GET /api/gamification/me`. [xpForNextLevel] là ĐỘ RỘNG của cấp hiện tại
/// (không phải tổng điểm cần có), nên tiến độ = [xpIntoLevel] / [xpForNextLevel].
@freezed
abstract class GamificationMe with _$GamificationMe {
  const factory GamificationMe({
    required int totalXp,
    required int level,
    required int xpIntoLevel,
    required int xpForNextLevel,
    @Default(<GamificationBadge>[]) List<GamificationBadge> badges,
    @Default(<XpEntry>[]) List<XpEntry> recent,
  }) = _GamificationMe;

  const GamificationMe._();

  factory GamificationMe.fromJson(Map<String, Object?> json) =>
      _$GamificationMeFromJson(json);

  /// Tỉ lệ 0..1 của thanh tiến độ (an toàn khi độ rộng cấp bằng 0).
  double get progress =>
      xpForNextLevel <= 0 ? 0 : (xpIntoLevel / xpForNextLevel).clamp(0.0, 1.0);

  /// Số XP còn thiếu để lên cấp kế tiếp.
  int get xpRemaining => (xpForNextLevel - xpIntoLevel).clamp(0, 1 << 31);

  int get earnedCount => badges.where((b) => b.earned).length;
}
