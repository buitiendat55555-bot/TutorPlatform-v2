import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';
import 'package:tutorplatform/features/bookings/domain/booking_rules.dart';
import 'package:tutorplatform/features/bookings/domain/bookings_repository.dart';

part 'bookings_api.g.dart';

/// `/api/bookings*` (danh sách, huỷ, đánh giá, khiếu nại).
class BookingsApi implements BookingsRepository {
  new(this._dio);

  final Dio _dio;

  Future<T> _call<T>(
    Future<Response<Object?>> Function() call,
    T Function(Object? data) parse,
  ) async {
    try {
      return parse((await call()).data);
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<PagedResult<BookingSummary>> list({
    required BookingStatus status,
    required int page,
    required int pageSize,
    String as = 'student',
  }) => _call(
    () => _dio.get<Object?>(
      '/api/bookings',
      queryParameters: {
        'as': as,
        'status': statusWireName(status),
        'page': page,
        'pageSize': pageSize,
      },
    ),
    (data) => PagedResult.fromJson(data, BookingSummary.fromJson),
  );

  @override
  Future<Booking> cancel(String id, {String? reason}) => _call(
    () => _dio.post<Object?>(
      '/api/bookings/$id/cancel',
      data: {'reason': reason},
    ),
    (data) => Booking.fromJson((data! as Map).cast<String, Object?>()),
  );

  Future<Booking> _post(String path, [Object? data]) => _call(
    () => _dio.post<Object?>(path, data: data),
    (data) => Booking.fromJson((data! as Map).cast<String, Object?>()),
  );

  @override
  Future<Booking> confirm(String id) => _post('/api/bookings/$id/confirm');

  @override
  Future<Booking> reject(String id, {required String reason}) =>
      _post('/api/bookings/$id/reject', {'reason': reason});

  @override
  Future<Booking> completeSession(String id, String sessionId) =>
      _post('/api/bookings/$id/sessions/$sessionId/complete');

  @override
  Future<Booking> noShowSession(String id, String sessionId) =>
      _post('/api/bookings/$id/sessions/$sessionId/no-show');

  @override
  Future<void> review(String id, {required int rating, String? comment}) =>
      _call(
        () => _dio.post<Object?>(
          '/api/bookings/$id/review',
          data: {'rating': rating, 'comment': comment},
        ),
        (_) {},
      );

  @override
  Future<void> dispute(
    String id, {
    required String sessionId,
    required String reason,
  }) => _call(
    () => _dio.post<Object?>(
      '/api/bookings/$id/sessions/$sessionId/dispute',
      data: {'reason': reason},
    ),
    (_) {},
  );
}

@Riverpod(keepAlive: true)
BookingsRepository bookingsRepository(Ref ref) =>
    BookingsApi(ref.watch(apiDioProvider));
