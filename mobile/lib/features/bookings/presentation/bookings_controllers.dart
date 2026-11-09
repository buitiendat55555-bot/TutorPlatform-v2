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

  @override
  Object? keyOf(BookingSummary item) => item.id;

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

/// Lịch dạy của gia sư (`as=tutor`) theo một trạng thái.
class TeachingBookingsController extends PagedNotifier<BookingSummary> {
  new(this.status);

  @override
  Object? keyOf(BookingSummary item) => item.id;

  final BookingStatus status;

  @override
  Future<PagedResult<BookingSummary>> fetch(int page) => ref
      .read(bookingsRepositoryProvider)
      .list(
        status: status,
        page: page,
        pageSize: bookingsPageSize,
        as: 'tutor',
      );
}

final teachingBookingsProvider = AsyncNotifierProvider.autoDispose
    .family<
      TeachingBookingsController,
      PagedState<BookingSummary>,
      BookingStatus
    >(TeachingBookingsController.new);

/// Thao tác trên lịch (học viên và gia sư); sau mỗi thao tác làm mới danh sách,
/// chi tiết và ví (huỷ có thể hoàn tiền).
class BookingActions {
  const new(this._ref);

  final Ref _ref;

  void _changed(String id) {
    _ref
      ..invalidate(myBookingsProvider)
      ..invalidate(teachingBookingsProvider)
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

  /// Gia sư xác nhận lịch chờ.
  Future<Booking> confirm(String id) async {
    final booking = await _ref.read(bookingsRepositoryProvider).confirm(id);
    _changed(id);
    return booking;
  }

  /// Gia sư từ chối lịch chờ (lý do bắt buộc ở UI).
  Future<Booking> reject(String id, {required String reason}) async {
    final booking = await _ref
        .read(bookingsRepositoryProvider)
        .reject(id, reason: reason);
    _changed(id);
    return booking;
  }

  /// Gia sư chốt buổi: `noShow` = học viên vắng, ngược lại hoàn thành.
  Future<Booking> closeSession(
    String id,
    String sessionId, {
    required bool noShow,
  }) async {
    final repo = _ref.read(bookingsRepositoryProvider);
    final booking = noShow
        ? await repo.noShowSession(id, sessionId)
        : await repo.completeSession(id, sessionId);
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
