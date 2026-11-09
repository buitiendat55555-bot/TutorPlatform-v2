import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/booking/data/dto/create_booking.dart';
import 'package:tutorplatform/features/booking/domain/booking_repository.dart';

part 'booking_api.g.dart';

/// `POST /api/bookings`, `GET /api/bookings/{id}`.
class BookingApi implements BookingRepository {
  new(this._dio);

  final Dio _dio;

  Future<Booking> _call(Future<Response<Object?>> Function() call) async {
    try {
      final response = await call();
      return Booking.fromJson((response.data! as Map).cast<String, Object?>());
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<Booking> create(CreateBooking request) =>
      _call(() => _dio.post<Object?>('/api/bookings', data: request.toJson()));

  @override
  Future<Booking> get(String id) =>
      _call(() => _dio.get<Object?>('/api/bookings/$id'));
}

@Riverpod(keepAlive: true)
BookingRepository bookingRepository(Ref ref) =>
    BookingApi(ref.watch(apiDioProvider));

/// Chi tiết một lịch (IDOR: server trả 404 nếu không thuộc người dùng).
@riverpod
Future<Booking> bookingDetail(Ref ref, String id) {
  ref.watch(currentUserIdProvider); // dữ liệu theo người dùng
  return ref.watch(bookingRepositoryProvider).get(id);
}
