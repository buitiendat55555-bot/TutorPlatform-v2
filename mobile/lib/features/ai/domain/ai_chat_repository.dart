import 'package:dio/dio.dart';

/// Chế độ trả lời của trợ giảng AI (khớp `AiMode` của backend).
enum AiMode {
  /// Chỉ gợi ý hướng làm, không đưa thẳng đáp án.
  hint('Hint'),

  /// Giải thích từng bước.
  explain('Explain'),

  /// Trả lời nhanh, đưa đáp án.
  answer('Answer');

  new(this.wire);

  /// Giá trị trên dây (JSON).
  final String wire;

  static AiMode fromWire(String? value) => AiMode.values.firstWhere(
    (m) => m.wire == value,
    orElse: () => AiMode.hint,
  );
}

/// Một nguồn trích dẫn `[index]` của câu trả lời.
class AiCitation {
  const new({
    required this.index,
    required this.documentId,
    required this.chunkId,
    required this.title,
    this.page,
    this.snippet,
  });

  final int index;
  final String documentId;
  final String chunkId;
  final String title;
  final int? page;
  final String? snippet;
}

/// Một mảnh của câu trả lời đang stream, theo thứ tự hợp đồng SSE:
/// meta -> citations -> delta... -> done | error | moderated.
sealed class AiChunk {
  const new();
}

/// Sự kiện `meta`.
class AiMetaChunk extends AiChunk {
  const new({
    required this.mode,
    this.conversationId,
    this.userMessageId,
    this.assistantMessageId,
    this.promptVersion,
    this.model,
    this.grounded = false,
  });

  final String? conversationId;
  final String? userMessageId;
  final String? assistantMessageId;
  final AiMode mode;
  final String? promptVersion;
  final String? model;
  final bool grounded;
}

/// Sự kiện `citations` (gửi trước token; rỗng nếu không dùng tài liệu).
class AiCitationChunk extends AiChunk {
  const new(this.items);

  final List<AiCitation> items;
}

/// Sự kiện `delta`: phần chữ mới của câu trả lời.
class AiTextChunk extends AiChunk {
  const new(this.text);

  final String text;
}

/// Sự kiện `done`.
class AiDoneChunk extends AiChunk {
  const new({
    this.finishReason = 'stop',
    this.citationsUsed = const [],
    this.ttftMs,
  });

  final String finishReason;
  final List<int> citationsUsed;
  final int? ttftMs;
}

/// Sự kiện `error` giữa chừng (`ai.timeout`, `ai.unavailable`, `ai.internal`).
class AiErrorChunk extends AiChunk {
  const new(this.code);

  final String code;
}

/// Sự kiện `moderated`: thay phần đã hiện bằng [replacement].
class AiModeratedChunk extends AiChunk {
  const new(this.replacement);

  final String replacement;
}

/// Hợp đồng hỏi trợ giảng AI (SSE, `docs/ai-contract.md` mục 3).
///
/// Mọi AI chạy cục bộ (Ollama) phía backend; app không gọi AI cloud.
abstract class AiChatRepository {
  /// Gửi câu hỏi vào hội thoại; kết quả stream theo thứ tự. Lỗi trước khi mở
  /// luồng (400/404/409/429/503) ném `AppException`. `cancelToken.cancel()`
  /// ngắt kết nối (server huỷ yêu cầu tới Ollama).
  Stream<AiChunk> ask({
    required String conversationId,
    required String question,
    required AiMode mode,
    List<String> documentIds = const [],

    /// Nút "Em chưa hiểu" (phòng học): server kèm 3 phút lời giảng gần nhất.
    String? lectureSessionId,
    CancelToken? cancelToken,
  });
}
