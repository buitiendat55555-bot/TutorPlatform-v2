import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';

/// Đích điều hướng khi bấm một thông báo (cũng dùng cho push nền ở giai đoạn
/// 8, M9). Trả `null` nếu không có nơi để đi.
String? notificationTarget(NotificationDto n, AppRole? role) {
  final d = n.data;
  String schedule() => role == AppRole.tutor
      ? AppRoutes.tutorSchedule
      : AppRoutes.studentSchedule;
  String? booking() => d.bookingId == null ? null : '/bookings/${d.bookingId}';

  return switch (n.type) {
    NotificationType.newMessage =>
      d.conversationId == null
          ? AppRoutes.messages
          : '/tin-nhan/${d.conversationId}',
    NotificationType.payoutReleased ||
    NotificationType.withdrawalPaid ||
    NotificationType.withdrawalRejected => AppRoutes.wallet,
    NotificationType.tutorProfileApproved ||
    NotificationType.tutorProfileRejected => AppRoutes.account,
    NotificationType.badgeEarned => AppRoutes.achievements,
    NotificationType.lectureSummaryReady => AppRoutes.aiStudy,
    // Mở đúng màn bài ôn của buổi: màn tự nối tiếp kết quả/lỗi để thử lại.
    NotificationType.sessionReviewReady ||
    NotificationType.sessionReviewFailed =>
      d.sessionId == null
          ? AppRoutes.aiStudy
          : AppRoutes.sessionReviewOf(d.sessionId!),
    NotificationType.assignmentAssigned ||
    NotificationType.assignmentSubmitted ||
    NotificationType.assignmentGraded =>
      d.assignmentId == null
          ? AppRoutes.assignments
          : '/bai-tap/${d.assignmentId}',
    NotificationType.disputeOpened || NotificationType.disputeResolved =>
      role == AppRole.admin ? AppRoutes.admin : booking(),
    NotificationType.bookingPaid ||
    NotificationType.bookingConfirmed ||
    NotificationType.bookingRejected ||
    NotificationType.bookingCancelled ||
    NotificationType.bookingExpired ||
    NotificationType.sessionReminder ||
    NotificationType.sessionAutoCompleted ||
    NotificationType.unknown => booking() ?? schedule(),
  };
}

/// Phần dữ liệu cần làm mới khi nhận một thông báo.
enum Refresh { bookings, wallet, conversations, gamification, assignments }

/// `NewMessage` còn làm mới lịch sử đúng hội thoại (hub chat chỉ mở ở màn tin
/// nhắn nên tin đến lúc ở trang khác không vào cache).
Set<Refresh> refreshFor(NotificationType type) => switch (type) {
  NotificationType.bookingPaid ||
  NotificationType.bookingConfirmed ||
  NotificationType.bookingRejected ||
  NotificationType.bookingCancelled ||
  NotificationType.bookingExpired ||
  NotificationType.sessionReminder ||
  NotificationType.sessionAutoCompleted ||
  NotificationType.disputeOpened ||
  NotificationType.disputeResolved ||
  NotificationType.payoutReleased => {Refresh.bookings, Refresh.wallet},
  NotificationType.withdrawalPaid ||
  NotificationType.withdrawalRejected => {Refresh.wallet},
  NotificationType.newMessage => {Refresh.conversations},
  NotificationType.badgeEarned => {Refresh.gamification},
  NotificationType.assignmentAssigned ||
  NotificationType.assignmentSubmitted => {Refresh.assignments},
  NotificationType.assignmentGraded => {
    Refresh.assignments,
    Refresh.gamification,
  },
  NotificationType.tutorProfileApproved ||
  NotificationType.tutorProfileRejected ||
  NotificationType.lectureSummaryReady ||
  NotificationType.sessionReviewReady ||
  NotificationType.sessionReviewFailed ||
  NotificationType.unknown => const {},
};
