// Provider thủ công (notifier có tham số); kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/booking/data/booking_api.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/bookings_api.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';
import 'package:tutorplatform/features/wallet/presentation/wallet_controllers.dart';

const int bookingsPageSize = 10;

/// Lịch học của học viên theo một trạng thái (mỗi tab ⇒ một `status`).
class MyBookingsController extends PagedNotifier<BookingSummary> {
  new(this.status);

  final BookingStatus status;

  @override
  Future<PagedResult<BookingSummary>> fetch(int page) => ref
      .read(bookingsRepositoryProvider)
      .list(status: status, page: page, pageSize: bookingsPageSize);
}

final myBookingsProvider = AsyncNotifierProvider.autoDispose
    .family<MyBookingsController, PagedState<BookingSummary>, BookingStatus>(
      MyBookingsController.new,
    );

/// Thao tác của học viên trên lịch học; sau mỗi thao tác làm mới danh sách,
/// chi tiết và ví (huỷ có thể hoàn tiền).
class BookingActions {
  const new(this._ref);

  final Ref _ref;

  void _changed(String id) {
    _ref
      ..invalidate(myBookingsProvider)
      ..invalidate(bookingDetailProvider(id));
    _ref.read(walletRefresherProvider)();
  }

  Future<Booking> cancel(String id, {String? reason}) async {
    final booking = await _ref
        .read(bookingsRepositoryProvider)
        .cancel(id, reason: reason);
    _changed(id);
    return booking;
  }

  Future<void> review(String id, {required int rating, String? comment}) async {
    await _ref
        .read(bookingsRepositoryProvider)
        .review(id, rating: rating, comment: comment);
    _changed(id);
  }

  Future<void> dispute(
    String id, {
    required String sessionId,
    required String reason,
  }) async {
    await _ref
        .read(bookingsRepositoryProvider)
        .dispute(id, sessionId: sessionId, reason: reason);
    _changed(id);
  }
}

final bookingActionsProvider = Provider<BookingActions>(BookingActions.new);
