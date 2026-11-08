import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';

/// Danh sách lịch học và các thao tác của học viên trên một lịch.
abstract class BookingsRepository {
  /// `GET /api/bookings?as=student&status=&page=&pageSize=`.
  Future<PagedResult<BookingSummary>> list({
    required BookingStatus status,
    required int page,
    required int pageSize,
    String as = 'student',
  });

  Future<Booking> cancel(String id, {String? reason});

  Future<void> review(String id, {required int rating, String? comment});

  Future<void> dispute(
    String id, {
    required String sessionId,
    required String reason,
  });
}
