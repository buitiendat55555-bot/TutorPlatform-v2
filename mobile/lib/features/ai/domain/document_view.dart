import 'package:flutter/foundation.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_document.dart';

/// Một khối nội dung trong trình xem tài liệu: đoạn văn của ghi chú hoặc một
/// đoạn (chunk) đã trích dẫn của PDF/DOCX.
class ViewerBlock {
  const new({
    required this.text,
    this.page,
    this.section,
    this.chunkId,
    this.cited = false,
  });

  final String text;
  final int? page;
  final String? section;
  final String? chunkId;

  /// Đoạn được trích dẫn `[n]` đang mở: cuộn tới và tô sáng.
  final bool cited;

  ViewerBlock withCited({required bool value}) => ViewerBlock(
    text: text,
    page: page,
    section: section,
    chunkId: chunkId,
    cited: value,
  );
}

/// Tham số mở trình xem: tài liệu, các chunk đã biết (từ trích dẫn) và chunk
/// cần nhảy tới.
@immutable
class DocumentViewArgs {
  const new({
    required this.documentId,
    this.chunkIds = const [],
    this.focusChunkId,
  });

  final String documentId;
  final List<String> chunkIds;
  final String? focusChunkId;

  @override
  bool operator ==(Object other) =>
      other is DocumentViewArgs &&
      other.documentId == documentId &&
      other.focusChunkId == focusChunkId &&
      other.chunkIds.length == chunkIds.length &&
      Iterable<int>.generate(chunkIds.length)
          .every((i) => chunkIds[i] == other.chunkIds[i]);

  @override
  int get hashCode =>
      Object.hash(documentId, focusChunkId, Object.hashAll(chunkIds));
}

/// Dữ liệu đã dựng cho trình xem.
class DocumentViewData {
  const new({
    required this.document,
    required this.blocks,
    this.partial = false,
    this.focusMissing = false,
  });

  final LearningDocument document;
  final List<ViewerBlock> blocks;

  /// Chỉ có các đoạn đã trích dẫn (PDF/DOCX: backend chưa có API đọc toàn văn).
  final bool partial;

  /// Có yêu cầu nhảy tới một đoạn nhưng không tải/định vị được.
  final bool focusMissing;

  int? get focusIndex {
    final i = blocks.indexWhere((b) => b.cited);
    return i < 0 ? null : i;
  }
}

String _norm(String s) =>
    s.replaceAll(RegExp(r'\s+'), ' ').trim().toLowerCase();

/// Chia văn bản thành các đoạn: theo dòng trống, đoạn quá dài cắt ở khoảng
/// trắng gần [maxLen] ký tự.
List<String> splitParagraphs(String text, {int maxLen = 1200}) {
  final out = <String>[];
  for (final raw in text.split(RegExp(r'\r?\n\s*\r?\n'))) {
    var p = raw.trim();
    while (p.length > maxLen) {
      var cut = p.lastIndexOf(' ', maxLen);
      if (cut < maxLen ~/ 2) cut = maxLen;
      out.add(p.substring(0, cut).trim());
      p = p.substring(cut).trim();
    }
    if (p.isNotEmpty) out.add(p);
  }
  return out;
}

/// Dựng các khối từ toàn văn ghi chú; khối thuộc [chunkContent] được đánh dấu
/// `cited`. Khớp theo nội dung vì API chỉ trả chunk, không trả vị trí.
List<ViewerBlock> blocksFromText(String text, {String? chunkContent}) {
  final paragraphs = splitParagraphs(text);
  final chunk = chunkContent == null ? '' : _norm(chunkContent);
  final head = chunk.length > 60 ? chunk.substring(0, 60) : chunk;
  return [
    for (final p in paragraphs)
      ViewerBlock(
        text: p,
        cited: chunk.isNotEmpty && _inChunk(_norm(p), chunk, head),
      ),
  ];
}

bool _inChunk(String block, String chunk, String head) {
  if (block.length >= 8 && chunk.contains(block)) return true;
  return head.length >= 8 && block.contains(head);
}

/// Vị trí (chỉ số khối) của từng lần xuất hiện [query], theo thứ tự đọc.
List<int> searchMatches(List<ViewerBlock> blocks, String query) {
  final q = query.trim().toLowerCase();
  if (q.isEmpty) return const [];
  final hits = <int>[];
  for (var i = 0; i < blocks.length; i++) {
    final t = blocks[i].text.toLowerCase();
    var from = 0;
    while (true) {
      final at = t.indexOf(q, from);
      if (at < 0) break;
      hits.add(i);
      from = at + q.length;
    }
  }
  return hits;
}
