import 'package:tutorplatform/features/chat/data/dto/message.dart';

enum PendingStatus { uploading, sending, failed }

/// Tin đang chờ gửi trong một hội thoại (chưa có bản server).
class PendingMessage {
  const new({
    required this.clientMessageId,
    required this.type,
    required this.sentAt,
    required this.status,
    this.content,
    this.fileName,
    this.fileSize,
    this.attachmentId,
    this.error,
  });

  final String clientMessageId;
  final MessageType type;
  final String? content;
  final String? fileName;
  final int? fileSize;
  final String? attachmentId;
  final DateTime sentAt;
  final PendingStatus status;
  final String? error;

  PendingMessage copyWith({
    PendingStatus? status,
    String? attachmentId,
    String? error,
    bool clearError = false,
  }) => PendingMessage(
    clientMessageId: clientMessageId,
    type: type,
    content: content,
    fileName: fileName,
    fileSize: fileSize,
    attachmentId: attachmentId ?? this.attachmentId,
    sentAt: sentAt,
    status: status ?? this.status,
    error: clearError ? null : (error ?? this.error),
  );
}

/// Cửa sổ ghép tin "Chưa gửi được" với bản server cùng nội dung.
const Duration orphanMatchWindow = Duration(seconds: 60);

/// Tin chờ còn hiển thị (như web `visiblePendingOf`). Bỏ tin đã có bản server
/// theo `clientMessageId`; ngoài ra tin văn bản "Chưa gửi được" mà lịch sử đã
/// có tin **của mình**, cùng nội dung, gửi trong ±60 giây (và chưa ghép với
/// tin chờ khác) cũng bị ẩn: lời gọi hub có thể lỗi (rớt kết nối) sau khi
/// server đã lưu, còn lịch sử tải lại qua REST không mang `clientMessageId`
/// ⇒ tránh hiện trùng và bấm "Gửi lại" gửi đôi.
List<PendingMessage> visiblePending(
  List<PendingMessage> pending,
  List<ChatMessage> confirmed,
  String myId,
) {
  final confirmedClientIds = {
    for (final m in confirmed)
      if (m.clientMessageId != null) m.clientMessageId,
  };
  final claimed = <String>{};
  return [
    for (final p in pending)
      if (_isVisible(p, confirmed, confirmedClientIds, claimed, myId)) p,
  ];
}

bool _isVisible(
  PendingMessage p,
  List<ChatMessage> confirmed,
  Set<String?> confirmedClientIds,
  Set<String> claimed,
  String myId,
) {
  if (confirmedClientIds.contains(p.clientMessageId)) return false;
  if (p.status != PendingStatus.failed ||
      p.type != MessageType.text ||
      p.content == null ||
      p.content!.isEmpty) {
    return true;
  }
  for (final m in confirmed) {
    if (claimed.contains(m.id) ||
        m.clientMessageId != null ||
        m.senderId != myId ||
        m.type != MessageType.text ||
        m.content != p.content) {
      continue;
    }
    if (m.sentAt.difference(p.sentAt).abs() <= orphanMatchWindow) {
      claimed.add(m.id);
      return false;
    }
  }
  return true;
}
