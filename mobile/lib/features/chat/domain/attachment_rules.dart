import 'package:tutorplatform/features/chat/data/dto/message.dart';

/// Giới hạn của backend (`POST /api/conversations/{id}/attachments`); server
/// vẫn là nguồn sự thật (hạn mức chờ gắn 50 MB, 200 MB/24 giờ).
const int maxAttachmentBytes = 10 * 1024 * 1024;
const int maxMessageLength = 4000;

const Set<String> imageExtensions = {'jpg', 'jpeg', 'png', 'webp', 'gif'};
const Set<String> fileExtensions = {'pdf', 'docx', 'xlsx', 'pptx', 'txt'};

/// Phần mở rộng cho trình chọn tệp hệ thống (không xin quyền kho rộng).
List<String> get allowedExtensions => [...imageExtensions, ...fileExtensions];

enum AttachmentProblem { type, tooLarge, empty }

String _ext(String fileName) {
  final dot = fileName.lastIndexOf('.');
  return dot < 0 ? '' : fileName.substring(dot + 1).toLowerCase();
}

/// `null` nếu hợp lệ.
AttachmentProblem? validateAttachment(String fileName, int sizeBytes) {
  final ext = _ext(fileName);
  if (!imageExtensions.contains(ext) && !fileExtensions.contains(ext)) {
    return AttachmentProblem.type;
  }
  if (sizeBytes <= 0) return AttachmentProblem.empty;
  if (sizeBytes > maxAttachmentBytes) return AttachmentProblem.tooLarge;
  return null;
}

/// Ảnh ⇒ `Image`, còn lại ⇒ `File`.
MessageType attachmentMessageType(String fileName) =>
    imageExtensions.contains(_ext(fileName))
    ? MessageType.image
    : MessageType.file;

/// Dung lượng dễ đọc (KB/MB).
String formatBytes(int bytes) {
  if (bytes < 1024) return '$bytes B';
  if (bytes < 1024 * 1024) return '${(bytes / 1024).round()} KB';
  return '${(bytes / (1024 * 1024)).toStringAsFixed(1)} MB';
}
