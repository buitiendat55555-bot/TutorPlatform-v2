import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/booking/data/dto/create_booking.dart';

abstract class BookingRepository {
  /// Tạo lịch ở trạng thái `AwaitingPayment` (giữ chỗ 15 phút).
  Future<Booking> create(CreateBooking request);

  Future<Booking> get(String id);
}
