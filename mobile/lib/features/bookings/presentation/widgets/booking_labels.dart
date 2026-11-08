import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Nhãn + tông màu hiển thị cho trạng thái lịch / buổi / chi trả.
extension BookingLabels on AppStrings {
  String bookingStatusLabel(BookingStatus s) => switch (s) {
    BookingStatus.awaitingPayment => bookingStatusAwaitingPayment,
    BookingStatus.pending => bookingStatusPending,
    BookingStatus.confirmed => bookingStatusConfirmed,
    BookingStatus.completed => bookingStatusCompleted,
    BookingStatus.cancelled => bookingStatusCancelled,
    BookingStatus.rejected => bookingStatusRejected,
    BookingStatus.expired => bookingStatusExpired,
    BookingStatus.unknown => bookingStatusUnknown,
  };

  String sessionStatusLabel(SessionStatus s) => switch (s) {
    SessionStatus.scheduled => sessionStatusScheduled,
    SessionStatus.completed => sessionStatusCompleted,
    SessionStatus.cancelled => sessionStatusCancelled,
    SessionStatus.noShow => sessionStatusNoShow,
    SessionStatus.unknown => sessionStatusScheduled,
  };

  String payoutLabel(PayoutStatus s) => switch (s) {
    PayoutStatus.unpaid => payoutUnpaid,
    PayoutStatus.held => payoutHeld,
    PayoutStatus.releasePending => payoutReleasePending,
    PayoutStatus.released => payoutReleased,
    PayoutStatus.refunded => payoutRefunded,
    PayoutStatus.disputed => payoutDisputed,
    PayoutStatus.unknown => payoutUnpaid,
  };

  String bookingModeLabel(BookingMode m) =>
      m == BookingMode.offline ? detailModeOffline : detailModeOnline;

  String bookingTypeLabel(BookingType t) =>
      t == BookingType.recurring ? detailTypeRecurring : detailTypeSingle;
}

BadgeTone bookingTone(BookingStatus s) => switch (s) {
  BookingStatus.awaitingPayment || BookingStatus.pending => BadgeTone.warning,
  BookingStatus.confirmed => BadgeTone.info,
  BookingStatus.completed => BadgeTone.success,
  _ => BadgeTone.neutral,
};
