import 'dart:convert';

/// Lặp lại ngắt quãng kiểu Leitner cho bộ thẻ (Đợt 4 B5).
///
/// Mỗi thẻ ở một "hộp" 0..[maxBox]. Nhớ ⇒ lên một hộp, hẹn ôn sau
/// [intervals] tương ứng; chưa nhớ ⇒ về hộp 0, đến hạn ngay lần mở sau.
/// Thẻ chưa từng ôn coi như đến hạn.
abstract final class Leitner {
  /// Khoảng cách ôn theo hộp (ngày).
  static const intervals = [0, 1, 3, 7, 16, 35];

  static int get maxBox => intervals.length - 1;

  static CardMemory review(
    CardMemory? before, {
    required bool known,
    required DateTime now,
  }) {
    final box = known ? ((before?.box ?? 0) + 1).clamp(0, maxBox) : 0;
    return CardMemory(
      box: box,
      due: _startOfDay(now).add(Duration(days: intervals[box])),
      reviews: (before?.reviews ?? 0) + 1,
    );
  }

  /// Đến hạn tính theo ngày (ôn lúc 21h hôm qua thì sáng nay đã đến hạn).
  static DateTime _startOfDay(DateTime t) => DateTime(t.year, t.month, t.day);

  static bool isDue(CardMemory? m, DateTime now) =>
      m == null || !m.due.isAfter(now);

  /// Thứ tự ôn: thẻ đến hạn, hộp thấp trước (chưa nhớ lên đầu), giữ thứ tự
  /// gốc khi bằng nhau. Trả về chỉ số thẻ.
  static List<int> dueQueue(
    List<String> keys,
    Map<String, CardMemory> memory,
    DateTime now,
  ) {
    final due = [
      for (var i = 0; i < keys.length; i++)
        if (isDue(memory[keys[i]], now)) i,
    ];
    int box(int i) => memory[keys[i]]?.box ?? -1;
    due.sort((a, b) {
      final c = box(a).compareTo(box(b));
      return c != 0 ? c : a.compareTo(b);
    });
    return due;
  }

  /// Lần ôn kế tiếp sớm nhất (khi không còn thẻ đến hạn).
  static DateTime? nextDue(List<String> keys, Map<String, CardMemory> memory) {
    DateTime? best;
    for (final k in keys) {
      final d = memory[k]?.due;
      if (d != null && (best == null || d.isBefore(best))) best = d;
    }
    return best;
  }
}

class CardMemory {
  const new({required this.box, required this.due, this.reviews = 0});

  factory fromJson(Map<String, Object?> j) => CardMemory(
    box: (j['b'] as num?)?.toInt().clamp(0, Leitner.maxBox) ?? 0,
    due: DateTime.tryParse(j['d'] as String? ?? '') ?? DateTime(2000),
    reviews: (j['r'] as num?)?.toInt() ?? 0,
  );

  final int box;
  final DateTime due;
  final int reviews;

  Map<String, Object?> toJson() => {
    'b': box,
    'd': due.toIso8601String(),
    'r': reviews,
  };
}

/// Khoá ổn định của một thẻ trong bộ (mặt trước; bộ thẻ AI không đổi sau
/// khi tạo, nên đổi nội dung ⇒ coi là thẻ mới).
String cardKey(String front) => front.trim();

/// Mã hoá/giải mã cả bộ ghi nhớ; dữ liệu hỏng ⇒ bộ rỗng (ôn lại từ đầu).
String encodeMemory(Map<String, CardMemory> m) =>
    jsonEncode({for (final e in m.entries) e.key: e.value.toJson()});

Map<String, CardMemory> decodeMemory(String? raw) {
  if (raw == null || raw.isEmpty) return {};
  try {
    final j = jsonDecode(raw);
    if (j is! Map) return {};
    return {
      for (final e in j.entries)
        if (e.value case final Map<Object?, Object?> v)
          '${e.key}': CardMemory.fromJson(v.cast<String, Object?>()),
    };
  } on FormatException {
    return {};
  }
}

/// Nơi lưu tiến độ ôn của từng bộ thẻ.
abstract class FlashcardMemoryStore {
  Future<Map<String, CardMemory>> read(String deckId);

  Future<void> write(String deckId, Map<String, CardMemory> memory);
}
