import 'package:flutter/foundation.dart';

/// Bình chọn nhanh (Đợt 17) — khớp `ClassroomPoll.cs`. Ẩn danh: chỉ có số
/// phiếu, không có ai chọn gì.
@immutable
class PollOption {
  const new({required this.index, required this.text, required this.votes});

  final int index;
  final String text;
  final int votes;

  /// Phần trăm làm tròn trên tổng phiếu (0 khi chưa ai chọn).
  int percentOf(int total) => total == 0 ? 0 : (votes * 100 / total).round();
}

@immutable
class ClassPoll {
  const new({
    required this.pollId,
    required this.question,
    required this.options,
    required this.totalVotes,
    required this.closed,
  });

  final String pollId;
  final String question;
  final List<PollOption> options;
  final int totalVotes;
  final bool closed;

  /// Đọc `PollDto`; sai dạng ⇒ `null`.
  static ClassPoll? tryParse(Object? json) {
    if (json is! Map) return null;
    final id = json['pollId'];
    final question = json['question'];
    final options = json['options'];
    if (id is! String || question is! String || options is! List) return null;
    final parsed = <PollOption>[];
    for (final o in options) {
      if (o is! Map) return null;
      final index = o['index'];
      final text = o['text'];
      final votes = o['votes'];
      if (index is! num || text is! String) return null;
      parsed.add(
        PollOption(
          index: index.toInt(),
          text: text,
          votes: votes is num ? votes.toInt() : 0,
        ),
      );
    }
    final total = json['totalVotes'];
    return ClassPoll(
      pollId: id,
      question: question,
      options: parsed,
      totalVotes: total is num ? total.toInt() : 0,
      closed: json['closed'] == true,
    );
  }
}

/// Giới hạn như backend (`PollRules`).
abstract final class PollLimits {
  static const int questionMin = 3;
  static const int questionMax = 120;
  static const int optionMax = 60;
  static const int minOptions = 2;
  static const int maxOptions = 4;
}

String _collapse(String s) => s.trim().split(RegExp(r'\s+')).join(' ');

/// Chuẩn hoá như backend: gộp khoảng trắng, bỏ ô lựa chọn trống; sai ⇒ `null`.
({String question, List<String> options})? normalizePoll(
  String question,
  List<String> options,
) {
  final q = _collapse(question);
  if (q.length < PollLimits.questionMin || q.length > PollLimits.questionMax) {
    return null;
  }
  final opts = [
    for (final o in options)
      if (_collapse(o).isNotEmpty) _collapse(o),
  ];
  if (opts.length < PollLimits.minOptions ||
      opts.length > PollLimits.maxOptions ||
      opts.any((o) => o.length > PollLimits.optionMax) ||
      opts.map((o) => o.toLowerCase()).toSet().length != opts.length) {
    return null;
  }
  return (question: q, options: opts);
}
