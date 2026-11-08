import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';

/// Quy tắc hiển thị cho gia sư; bản Dart của
/// `web/src/features/tutor-dashboard/rules.ts`. Chỉ để ẩn/hiện nút: API vẫn
/// kiểm (`booking.session_not_ended`).

bool _closable(Booking booking) =>
    booking.status == BookingStatus.confirmed ||
    booking.status == BookingStatus.cancelled;

/// Chốt buổi (hoàn thành / vắng mặt): lịch đã xác nhận (hoặc đã huỷ nhưng còn
/// buổi đã tới giờ), buổi còn `scheduled` và đã qua giờ kết thúc.
bool canCloseSession(Booking booking, BookingSession session, DateTime now) =>
    _closable(booking) &&
    session.status == SessionStatus.scheduled &&
    !now.isBefore(session.endsAt);

/// Buổi đã bắt đầu nhưng chưa tới giờ chốt ⇒ hiện "Chốt được sau HH:mm".
bool showCloseHint(Booking booking, BookingSession session, DateTime now) =>
    _closable(booking) &&
    session.status == SessionStatus.scheduled &&
    !now.isBefore(session.startsAt) &&
    now.isBefore(session.endsAt);

/// Lịch đã xác nhận tách thành "cần chốt" (buổi chờ học sớm nhất đã bắt đầu) và
/// "sắp tới", đều theo giờ bắt đầu tăng dần.
({List<BookingSummary> toClose, List<BookingSummary> upcoming}) splitConfirmed(
  List<BookingSummary> items,
  DateTime now,
) {
  final withNext = items.where((b) => b.nextSessionStartsAt != null).toList()
    ..sort((a, b) => a.nextSessionStartsAt!.compareTo(b.nextSessionStartsAt!));
  return (
    toClose: [
      for (final b in withNext)
        if (!b.nextSessionStartsAt!.isAfter(now)) b,
    ],
    upcoming: [
      for (final b in withNext)
        if (b.nextSessionStartsAt!.isAfter(now)) b,
    ],
  );
}

/// Mức rút tối thiểu mặc định của backend (`Payments:MinWithdrawal`).
const int minWithdrawal = 50000;

enum WithdrawField { amount, bankName, bankAccount, accountHolder }

enum WithdrawIssue {
  amountInvalid,
  amountTooHigh,
  bankNameInvalid,
  bankAccountInvalid,
  accountHolderInvalid,
}

/// Số tiền nhập (chấp nhận dấu chấm/phẩy/khoảng trắng phân cách); null nếu sai.
int? parseAmount(String raw) {
  final digits = raw.replaceAll(RegExp(r'[.\s,]'), '');
  if (!RegExp(r'^\d+$').hasMatch(digits)) return null;
  return int.tryParse(digits);
}

/// Kiểm form rút tiền; trả các lỗi theo trường (rỗng = hợp lệ).
Map<WithdrawField, WithdrawIssue> validateWithdraw({
  required String amount,
  required String bankName,
  required String bankAccount,
  required String accountHolder,
  required int available,
}) {
  final errors = <WithdrawField, WithdrawIssue>{};
  final value = parseAmount(amount);
  if (value == null || value < minWithdrawal) {
    errors[WithdrawField.amount] = WithdrawIssue.amountInvalid;
  } else if (value > available) {
    errors[WithdrawField.amount] = WithdrawIssue.amountTooHigh;
  }
  final bank = bankName.trim();
  if (bank.isEmpty || bank.length > 100) {
    errors[WithdrawField.bankName] = WithdrawIssue.bankNameInvalid;
  }
  if (!RegExp(r'^\d{6,20}$').hasMatch(bankAccount.trim())) {
    errors[WithdrawField.bankAccount] = WithdrawIssue.bankAccountInvalid;
  }
  final holder = accountHolder.trim();
  if (holder.isEmpty || holder.length > 100) {
    errors[WithdrawField.accountHolder] = WithdrawIssue.accountHolderInvalid;
  }
  return errors;
}
