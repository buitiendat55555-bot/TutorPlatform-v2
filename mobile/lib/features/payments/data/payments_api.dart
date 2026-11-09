import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/config/env.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/payments/data/dto/payment.dart';
import 'package:tutorplatform/features/payments/domain/payments_repository.dart';

part 'payments_api.g.dart';

/// `POST /api/bookings/{id}/payments`, `.../pay-with-wallet`,
/// `GET /api/payments/{txnRef}`.
class PaymentsApi implements PaymentsRepository {
  new(this._dio);

  final Dio _dio;

  Future<T> _call<T>(
    Future<Response<Object?>> Function() call,
    T Function(Map<String, Object?> json) parse,
  ) async {
    try {
      final response = await call();
      return parse((response.data! as Map).cast<String, Object?>());
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<PaymentUrl> createPayment(String bookingId) => _call(
    () => _dio.post<Object?>('/api/bookings/$bookingId/payments'),
    PaymentUrl.fromJson,
  );

  @override
  Future<Booking> payWithWallet(String bookingId) => _call(
    () => _dio.post<Object?>('/api/bookings/$bookingId/pay-with-wallet'),
    Booking.fromJson,
  );

  @override
  Future<Payment> status(String txnRef) => _call(
    () => _dio.get<Object?>('/api/payments/${Uri.encodeComponent(txnRef)}'),
    Payment.fromJson,
  );
}

@Riverpod(keepAlive: true)
PaymentsRepository paymentsRepository(Ref ref) =>
    PaymentsApi(ref.watch(apiDioProvider));

/// Gốc API dùng để kiểm URL thanh toán cùng-origin (test ghi đè).
@Riverpod(keepAlive: true)
Uri paymentApiBase(Ref ref) => Uri.parse(apiBaseUrl);
