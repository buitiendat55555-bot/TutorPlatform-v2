import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';
import 'package:tutorplatform/features/tutor_home/domain/tutor_rules.dart';

import '../../support/fixtures.dart';

Booking _booking({String status = 'Confirmed', String session = 'Scheduled'}) {
  final json = bookingJson(status: status);
  ((json['sessions']! as List<Object?>)[0]! as Map<String, Object?>)['status'] =
      session;
  return Booking.fromJson(json);
}

void main() {
  // Buổi 2030-01-07 12:00Z - 13:30Z.
  final start = DateTime.utc(2030, 1, 7, 12);
  final end = DateTime.utc(2030, 1, 7, 13, 30);

  group('canCloseSession', () {
    test('chỉ từ giờ kết thúc trở đi', () {
      final b = _booking();
      final s = b.sessions.first;
      expect(
        canCloseSession(b, s, end.subtract(const Duration(seconds: 1))),
        isFalse,
      );
      expect(canCloseSession(b, s, end), isTrue);
      expect(canCloseSession(b, s, end.add(const Duration(days: 1))), isTrue);
    });

    test('lịch đã huỷ vẫn chốt được buổi đã tới giờ', () {
      final b = _booking(status: 'Cancelled');
      expect(canCloseSession(b, b.sessions.first, end), isTrue);
    });

    test('lịch chờ / buổi đã chốt thì không', () {
      final pending = _booking(status: 'Pending');
      expect(canCloseSession(pending, pending.sessions.first, end), isFalse);
      final done = _booking(session: 'Completed');
      expect(canCloseSession(done, done.sessions.first, end), isFalse);
    });

    test('gợi ý chỉ trong lúc buổi đang diễn ra', () {
      final b = _booking();
      final s = b.sessions.first;
      expect(
        showCloseHint(b, s, start.subtract(const Duration(minutes: 1))),
        isFalse,
      );
      expect(
        showCloseHint(b, s, start.add(const Duration(minutes: 30))),
        isTrue,
      );
      expect(showCloseHint(b, s, end), isFalse);
    });
  });

  test('splitConfirmed tách cần chốt / sắp tới theo giờ tăng dần', () {
    BookingSummary s(String id, DateTime next) =>
        BookingSummary.fromJson(bookingSummaryJson(id: id, next: next));
    final now = DateTime.utc(2030, 1, 7, 12);
    final r = splitConfirmed([
      s('late', DateTime.utc(2030, 1, 9)),
      s('past2', DateTime.utc(2030, 1, 7, 11)),
      s('soon', DateTime.utc(2030, 1, 8)),
      s('past1', DateTime.utc(2030, 1, 6)),
    ], now);
    expect(r.toClose.map((b) => b.id), ['past1', 'past2']);
    expect(r.upcoming.map((b) => b.id), ['soon', 'late']);
  });

  group('validateWithdraw', () {
    Map<WithdrawField, WithdrawIssue> run({
      String amount = '100.000',
      String bank = 'Vietcombank',
      String account = '0123456789',
      String holder = 'NGUYEN THI LAN',
      int available = 500000,
    }) => validateWithdraw(
      amount: amount,
      bankName: bank,
      bankAccount: account,
      accountHolder: holder,
      available: available,
    );

    test('hợp lệ', () => expect(run(), isEmpty));
    test('dưới mức tối thiểu / không phải số', () {
      expect(
        run(amount: '49.999')[WithdrawField.amount],
        WithdrawIssue.amountInvalid,
      );
      expect(
        run(amount: 'abc')[WithdrawField.amount],
        WithdrawIssue.amountInvalid,
      );
      expect(
        run(amount: '')[WithdrawField.amount],
        WithdrawIssue.amountInvalid,
      );
    });
    test('vượt số dư dùng được', () {
      expect(
        run(amount: '500.001')[WithdrawField.amount],
        WithdrawIssue.amountTooHigh,
      );
      expect(run(amount: '500.000'), isEmpty);
    });
    test('ngân hàng, số tài khoản, chủ tài khoản', () {
      final e = run(bank: ' ', account: '12345', holder: '');
      expect(e[WithdrawField.bankName], WithdrawIssue.bankNameInvalid);
      expect(e[WithdrawField.bankAccount], WithdrawIssue.bankAccountInvalid);
      expect(
        e[WithdrawField.accountHolder],
        WithdrawIssue.accountHolderInvalid,
      );
      expect(run(account: '1234567890123456789012'), isNotEmpty);
    });
  });
}
