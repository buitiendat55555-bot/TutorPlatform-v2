import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/payments/data/dto/payment.dart';

abstract class PaymentsRepository {
  /// Tạo URL cổng thanh toán (VNPay hoặc giả lập) cho lịch đang giữ chỗ.
  Future<PaymentUrl> createPayment(String bookingId);

  /// Trả bằng ví: thành công ⇒ lịch sang `Pending`.
  Future<Booking> payWithWallet(String bookingId);

  Future<Payment> status(String txnRef);
}
