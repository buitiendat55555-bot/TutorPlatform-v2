// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'notification.freezed.dart';
part 'notification.g.dart';

/// `NotificationType`; giá trị lạ từ server rơi về [unknown].
@JsonEnum(fieldRename: FieldRename.pascal)
enum NotificationType {
  bookingPaid,
  bookingConfirmed,
  bookingRejected,
  bookingCancelled,
  bookingExpired,
  sessionReminder,
  sessionAutoCompleted,
  payoutReleased,
  disputeOpened,
  disputeResolved,
  withdrawalPaid,
  withdrawalRejected,
  tutorProfileApproved,
  tutorProfileRejected,
  newMessage,
  badgeEarned,
  assignmentAssigned,
  assignmentSubmitted,
  assignmentGraded,

  /// Tóm tắt buổi học tự động từ lời giảng đã sẵn sàng (Đợt 2).
  lectureSummaryReady,

  /// Bài ôn từ buổi học (soạn nền) đã xong / không soạn được (Đợt 8).
  sessionReviewReady,
  sessionReviewFailed,
  unknown,
}

/// `NotificationDataDto`: id điều hướng (trường không liên quan vắng mặt).
@freezed
abstract class NotificationData with _$NotificationData {
  const factory NotificationData({
    String? bookingId,
    String? sessionId,
    String? conversationId,
    String? messageId,
    String? withdrawalId,
    String? disputeId,
    String? tutorProfileId,
    String? assignmentId,
    int? count,
  }) = _NotificationData;

  factory NotificationData.fromJson(Map<String, Object?> json) =>
      _$NotificationDataFromJson(json);
}

/// `NotificationDto`. Thông báo gộp (`NewMessage`) giữ nguyên [id] nhưng tăng
/// [updatedAt]; client thay bản cùng [id] khi [updatedAt] mới hơn hoặc bằng.
@freezed
abstract class NotificationDto with _$NotificationDto {
  const factory NotificationDto({
    required String id,
    @JsonKey(unknownEnumValue: NotificationType.unknown)
    required NotificationType type,
    required String title,
    required String body,
    required DateTime createdAt,
    required DateTime updatedAt,
    @Default(NotificationData()) NotificationData data,
    DateTime? readAt,
    bool? isRead,
  }) = _NotificationDto;

  const NotificationDto._();

  factory NotificationDto.fromJson(Map<String, Object?> json) =>
      _$NotificationDtoFromJson(json);

  /// Đã đọc: ưu tiên `isRead`, không có thì theo `readAt`.
  bool get read => isRead ?? readAt != null;
}
