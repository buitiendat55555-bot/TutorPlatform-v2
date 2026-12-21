import 'package:flutter/foundation.dart';

/// Hỏi đáp ẩn danh kiểu Slido (Đợt 17) — khớp `ClassroomQna.cs`. Không có tên
/// người hỏi.
@immutable
class QnaQuestion {
  const new({
    required this.id,
    required this.text,
    required this.likes,
    required this.answered,
    required this.fromGuest,
  });

  final String id;
  final String text;
  final int likes;
  final bool answered;
  final bool fromGuest;

  static QnaQuestion? tryParse(Object? json) {
    if (json is! Map) return null;
    final id = json['id'];
    final text = json['text'];
    if (id is! String || text is! String) return null;
    final likes = json['likes'];
    return QnaQuestion(
      id: id,
      text: text,
      likes: likes is num ? likes.toInt() : 0,
      answered: json['answered'] == true,
      fromGuest: json['fromGuest'] == true,
    );
  }
}

/// Đọc `QnaDto {sessionId, questions[]}`; sai dạng ⇒ `null`.
List<QnaQuestion>? parseQnaQuestions(Object? json) {
  if (json is! Map) return null;
  final list = json['questions'];
  if (list is! List) return null;
  return [for (final q in list) ?QnaQuestion.tryParse(q)];
}

/// Ký tự điều khiển/định dạng ẩn (chặn như backend).
final RegExp _hiddenChars = RegExp(
  r'[\x00-\x1f\x7f-\x9f\u200b-\u200f\u202a-\u202e\u2060-\u2064\ufeff]',
);

/// Câu hỏi như backend: gộp khoảng trắng, 3–200 ký tự; sai ⇒ `null`.
String? normalizeQnaText(String text) {
  final collapsed = text.trim().split(RegExp(r'\s+')).join(' ');
  if (collapsed.length < 3 || collapsed.length > 200) return null;
  if (_hiddenChars.hasMatch(collapsed)) return null;
  return collapsed;
}

/// Gia sư xử lý một câu hỏi.
enum QnaAction {
  answered('answered'),
  unanswered('unanswered'),
  hidden('hidden');

  new(this.wire);
  final String wire;
}
