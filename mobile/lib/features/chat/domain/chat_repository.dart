import 'dart:typed_data';

import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/chat/data/dto/conversation.dart';
import 'package:tutorplatform/features/chat/data/dto/message.dart';

abstract class ChatRepository {
  /// Mở (hoặc lấy lại) hội thoại: học viên gửi `tutorId` (id hồ sơ gia sư),
  /// gia sư gửi `studentId` (id tài khoản học viên).
  Future<Conversation> start({String? tutorId, String? studentId});

  Future<PagedResult<Conversation>> conversations({
    required int page,
    required int pageSize,
  });

  Future<MessagePage> messages(
    String conversationId, {
    String? before,
    int limit,
  });

  /// Gửi qua REST (dự phòng khi hub chat chưa kết nối).
  Future<ChatMessage> send(
    String conversationId, {
    required MessageType type,
    String? content,
    String? attachmentId,
    String? clientMessageId,
  });

  Future<void> markRead(String conversationId, String? upToMessageId);

  Future<ChatAttachment> upload(
    String conversationId, {
    required Uint8List bytes,
    required String fileName,
  });

  /// Tải bytes đính kèm bằng token (không đặt token lên URL).
  Future<Uint8List> download(String conversationId, String attachmentId);
}
