/// Chế độ trả lời của trợ giảng AI.
enum AiMode {
  /// Chỉ gợi ý hướng làm, không đưa thẳng đáp án.
  hint,

  /// Giải thích từng bước.
  explain,
}

/// Một mảnh của câu trả lời đang stream.
sealed class AiChunk {
  const new();
}

/// Phần chữ mới của câu trả lời.
class AiTextChunk extends AiChunk {
  const new(this.text);

  final String text;
}

/// Nguồn trích dẫn (tài liệu buổi học) kèm câu trả lời.
class AiCitationChunk extends AiChunk {
  const new({required this.title, this.snippet});

  final String title;
  final String? snippet;
}

/// Hợp đồng gọi trợ giảng AI; **chưa có bản cài** ở giai đoạn 6.
///
/// Giai đoạn 7 sẽ cài bản thật:
/// - Streaming: SSE qua `dio` (`ResponseType.stream`) hoặc hub SignalR dùng
///   chung (`core/realtime`), mỗi token là một [AiTextChunk].
/// - Giọng nói (Whisper STT): ghi âm bằng gói `record`, tải tệp lên API
///   chuyển giọng nói thành chữ rồi gọi [ask] với văn bản nhận được.
/// - Mọi AI chạy cục bộ (Ollama) phía backend; app không gọi AI cloud.
abstract class AiChatRepository {
  /// Hỏi trợ giảng; kết quả stream theo thứ tự.
  Stream<AiChunk> ask({
    required String question,
    required AiMode mode,
    String? bookingId,
  });
}
