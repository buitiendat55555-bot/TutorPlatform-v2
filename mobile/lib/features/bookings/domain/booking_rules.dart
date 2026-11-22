import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/config/data/public_config.dart';

/// Quy tắc hiển thị hành động trên lịch học: khớp chính sách backend nhưng
/// **chỉ để ẩn/hiện nút**; quyền và điều kiện thật do API kiểm (lỗi trả về vẫn
/// được hiển thị). Bản Dart của `web/src/features/student/rules.ts`.
///
/// - Vào lớp: cửa sổ trước/sau buổi lấy từ `GET /api/config`.
/// - Huỷ (học viên): lịch đã xác nhận huỷ được tới `cancellableUntil` của DTO.
/// - Khiếu nại: buổi đã chốt đang chờ giải ngân, trước `releaseAfter`.

/// Ngưỡng giao diện "sắp mở lớp" (hiện "Mở lúc HH:mm"); KHÔNG phải chính sách.
const Duration joinSoonWindow = Duration(hours: 24);

/// Bốn tab của màn Lịch học; mỗi tab ứng với đúng một `status` của API.
enum BookingTab { upcoming, pending, completed, cancelled }

/// Loại lịch đã kết thúc trong tab "Đã huỷ".
enum EndedKind { cancelled, rejected, expired }

BookingStatus tabStatus(
  BookingTab tab, [
  EndedKind ended = EndedKind.cancelled,
]) => switch (tab) {
  BookingTab.upcoming => BookingStatus.confirmed,
  BookingTab.pending => BookingStatus.pending,
  BookingTab.completed => BookingStatus.completed,
  BookingTab.cancelled => switch (ended) {
    EndedKind.cancelled => BookingStatus.cancelled,
    EndedKind.rejected => BookingStatus.rejected,
    EndedKind.expired => BookingStatus.expired,
  },
};

/// Giá trị `status` gửi lên query string (PascalCase như enum backend).
String statusWireName(BookingStatus status) => switch (status) {
  BookingStatus.pending => 'Pending',
  BookingStatus.confirmed => 'Confirmed',
  BookingStatus.rejected => 'Rejected',
  BookingStatus.cancelled => 'Cancelled',
  BookingStatus.completed => 'Completed',
  BookingStatus.expired => 'Expired',
  BookingStatus.awaitingPayment => 'AwaitingPayment',
  BookingStatus.unknown => 'Unknown',
};

/// Khoảng thời gian cho phép vào lớp của một buổi.
({DateTime from, DateTime until}) joinWindow(
  BookingSession session,
  PublicConfig policy,
) => (
  from: session.startsAt.subtract(policy.joinBefore),
  until: session.endsAt.add(policy.joinAfter),
);

/// Nút "Vào lớp": lịch online đã xác nhận, buổi còn lên lịch và đang trong
/// cửa sổ vào lớp (học tại nhà không cần phòng học trực tuyến).
bool canJoin(
  Booking booking,
  BookingSession session,
  DateTime now,
  PublicConfig policy,
) {
  if (booking.mode != BookingMode.online) return false;
  if (booking.status != BookingStatus.confirmed ||
      session.status != SessionStatus.scheduled) {
    return false;
  }
  final w = joinWindow(session, policy);
  return !now.isBefore(w.from) && !now.isAfter(w.until);
}

/// Mở phòng học chưa tới giờ nhưng trong vòng 24 giờ: hiện "Mở lúc HH:mm".
bool joinOpensSoon(
  Booking booking,
  BookingSession session,
  DateTime now,
  PublicConfig policy,
) {
  if (booking.mode != BookingMode.online ||
      booking.status != BookingStatus.confirmed ||
      session.status != SessionStatus.scheduled) {
    return false;
  }
  final opensAt = joinWindow(session, policy).from;
  return opensAt.isAfter(now) && opensAt.difference(now) < joinSoonWindow;
}

enum SessionPhase { upcoming, scheduled, live, awaitingClose, done }

/// Pha của buổi trên timeline: buổi kế tiếp = "Sắp tới", qua giờ mà chưa chốt
/// = chờ gia sư chốt.
SessionPhase sessionPhase(
  BookingSession session,
  String? nextId,
  DateTime now,
) {
  if (session.status != SessionStatus.scheduled) return SessionPhase.done;
  if (now.isAfter(session.endsAt)) return SessionPhase.awaitingClose;
  if (!now.isBefore(session.startsAt)) return SessionPhase.live;
  return session.id == nextId ? SessionPhase.upcoming : SessionPhase.scheduled;
}

/// Buổi lên lịch sớm nhất chưa kết thúc.
String? nextSessionId(Booking booking, DateTime now) {
  final open =
      booking.sessions
          .where(
            (s) =>
                s.status == SessionStatus.scheduled && !s.endsAt.isBefore(now),
          )
          .toList()
        ..sort((a, b) => a.startsAt.compareTo(b.startsAt));
  return open.firstOrNull?.id;
}

/// Báo giá huỷ cho học viên, hiện trong hộp thoại trước khi xác nhận.
class CancelQuote {
  const new({
    required this.allowed,
    required this.refund,
    required this.sessions,
    required this.windowPassed,
  });

  final bool allowed;

  /// Tiền hoàn về ví (VND): tổng các buổi chưa học đang được giữ.
  final int refund;

  /// Số buổi sẽ bị huỷ.
  final int sessions;
  final bool windowPassed;
}

CancelQuote cancelQuote(Booking booking, DateTime now) {
  const none = CancelQuote(
    allowed: false,
    refund: 0,
    sessions: 0,
    windowPassed: false,
  );
  const cancellable = {
    BookingStatus.awaitingPayment,
    BookingStatus.pending,
    BookingStatus.confirmed,
  };
  if (!cancellable.contains(booking.status)) return none;
  final scheduled = booking.sessions.where(
    (s) => s.status == SessionStatus.scheduled,
  );
  final affected = booking.status == BookingStatus.confirmed
      ? scheduled.where((s) => s.startsAt.isAfter(now)).toList()
      : scheduled.toList();
  if (affected.isEmpty) return none;
  final refund = affected
      .where((s) => s.payoutStatus == PayoutStatus.held)
      .fold<int>(0, (sum, s) => sum + s.amount - s.discountAmount);
  if (booking.status == BookingStatus.confirmed) {
    final until = booking.cancellableUntil;
    if (until != null && now.isAfter(until)) {
      return CancelQuote(
        allowed: false,
        refund: refund,
        sessions: affected.length,
        windowPassed: true,
      );
    }
  }
  return CancelQuote(
    allowed: true,
    refund: refund,
    sessions: affected.length,
    windowPassed: false,
  );
}

bool hasCompletedSession(Booking booking) =>
    booking.sessions.any((s) => s.status == SessionStatus.completed);

/// Đánh giá: có >= 1 buổi hoàn thành và chưa đánh giá.
bool canReview(Booking booking) =>
    !booking.hasReview && hasCompletedSession(booking);

/// Khiếu nại buổi: đã chốt (hoàn thành/vắng mặt), tiền đang chờ giải ngân và
/// còn trong cửa sổ `releaseAfter`.
bool canDispute(BookingSession session, DateTime now) {
  final release = session.releaseAfter;
  return (session.status == SessionStatus.completed ||
          session.status == SessionStatus.noShow) &&
      session.payoutStatus == PayoutStatus.releasePending &&
      release != null &&
      release.isAfter(now);
}

class PaymentBreakdown {
  const new({
    required this.total,
    required this.held,
    required this.released,
    required this.refunded,
  });

  final int total;
  final int held;
  final int released;
  final int refunded;
}

/// Học viên thấy số đã trả (trừ giảm giá); gia sư thấy số tiền buổi như cũ.
PaymentBreakdown paymentBreakdown(Booking booking, {required bool forStudent}) {
  int sum(bool Function(BookingSession s) test) => booking.sessions
      .where(test)
      .fold<int>(
        0,
        (acc, s) => acc + s.amount - (forStudent ? s.discountAmount : 0),
      );
  return PaymentBreakdown(
    total: forStudent ? booking.payableAmount : booking.totalAmount,
    held: sum(
      (s) => const {
        PayoutStatus.held,
        PayoutStatus.releasePending,
        PayoutStatus.disputed,
      }.contains(s.payoutStatus),
    ),
    released: sum((s) => s.payoutStatus == PayoutStatus.released),
    refunded: sum((s) => s.payoutStatus == PayoutStatus.refunded),
  );
}
