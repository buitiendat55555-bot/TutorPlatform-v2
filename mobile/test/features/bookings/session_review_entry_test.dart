import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/session_review_entry.dart';

import '../../support/fixtures.dart';

/// Đợt 7: nút "Tạo bài ôn từ buổi này" chỉ hiện với buổi trực tuyến đã hết
/// giờ và không bị huỷ.
void main() {
  final booking = Booking.fromJson(bookingJson(status: 'Confirmed'));
  final session = booking.sessions.single;
  final end = session.endsAt;

  test('trước giờ kết thúc thì chưa ôn được', () {
    expect(
      canReviewSession(
        booking,
        session,
        end.subtract(const Duration(minutes: 1)),
      ),
      isFalse,
    );
  });

  test('đúng/sau giờ kết thúc thì ôn được', () {
    expect(canReviewSession(booking, session, end), isTrue);
    expect(
      canReviewSession(booking, session, end.add(const Duration(days: 3))),
      isTrue,
    );
  });

  test('buổi bị huỷ hoặc học trực tiếp (offline) thì không', () {
    final later = end.add(const Duration(hours: 1));
    expect(
      canReviewSession(
        booking,
        session.copyWith(status: SessionStatus.cancelled),
        later,
      ),
      isFalse,
    );
    expect(
      canReviewSession(
        booking.copyWith(mode: BookingMode.offline),
        session,
        later,
      ),
      isFalse,
    );
  });
}
