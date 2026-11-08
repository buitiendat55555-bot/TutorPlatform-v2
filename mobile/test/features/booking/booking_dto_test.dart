import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/booking/data/dto/create_booking.dart';
import 'package:tutorplatform/features/payments/data/dto/payment.dart';

import '../../support/fixtures.dart';

void main() {
  test('Booking: parse đủ trường, tiền double thành int, thời gian UTC', () {
    final b = Booking.fromJson(bookingJson(sessions: 2, total: 750000));
    expect(b.status, BookingStatus.awaitingPayment);
    expect(b.type, BookingType.recurring);
    expect(b.totalAmount, 750000);
    expect(b.sessions, hasLength(2));
    expect(b.sessions.first.startsAt.isUtc, isTrue);
    expect(b.sessions.first.payoutStatus, PayoutStatus.unpaid);
  });

  test('Booking: trạng thái lạ rơi về unknown thay vì ném lỗi', () {
    final b = Booking.fromJson({
      ...bookingJson(),
      'status': 'SomethingNew',
      'mode': 'Hybrid',
    });
    expect(b.status, BookingStatus.unknown);
    expect(b.mode, BookingMode.unknown);
  });

  test('CreateBooking.toJson: UTC, weeks null cho lịch đơn lẻ', () {
    final json = CreateBooking(
      tutorId: 't',
      subjectId: 's',
      gradeLevelId: 'g',
      mode: 'Online',
      startsAt: DateTime.utc(2030, 1, 7, 12),
      durationMinutes: 90,
    ).toJson();
    expect(json['startsAt'], '2030-01-07T12:00:00.000Z');
    expect(json['weeks'], isNull);
  });

  test('Payment: isExpiredAt chỉ đúng khi còn Pending', () {
    final now = DateTime.utc(2030);
    final pending = Payment.fromJson(
      paymentJson(expiresAt: now.subtract(const Duration(seconds: 1))),
    );
    expect(pending.isExpiredAt(now), isTrue);
    final done = Payment.fromJson(
      paymentJson(
        status: 'Succeeded',
        expiresAt: now.subtract(const Duration(seconds: 1)),
      ),
    );
    expect(done.isExpiredAt(now), isFalse);
    expect(
      Payment.fromJson({...paymentJson(), 'status': 'Cancelled'}).status,
      PaymentStatus.unknown,
    );
  });
}
