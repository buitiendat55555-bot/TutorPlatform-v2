// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/booking/data/booking_api.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/booking/data/dto/create_booking.dart';
import 'package:tutorplatform/features/booking/domain/slot_grid.dart';
import 'package:tutorplatform/features/coupons/data/coupons_api.dart';
import 'package:tutorplatform/features/coupons/data/dto/coupon_check.dart';
import 'package:tutorplatform/features/tutors/data/dto/teaching_mode.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_detail.dart';
import 'package:tutorplatform/features/tutors/data/tutors_api.dart';

part 'booking_wizard_controller.freezed.dart';
part 'booking_wizard_controller.g.dart';

/// Mã lỗi coi là "giờ không còn dùng được": tải lại lưới giờ, chọn lại.
const Set<String> slotConflictCodes = {
  'booking.slot_taken',
  'booking.student_conflict',
  'booking.outside_availability',
  'booking.invalid_start',
};

/// Trạng thái đặt lịch 3 bước (môn + hình thức → giờ → xem lại).
@freezed
abstract class WizardState with _$WizardState {
  const factory WizardState({
    @Default(1) int step,

    /// `subjectId:gradeLevelId`.
    String? subjectKey,
    BookingMode? mode,
    @Default(90) int durationMinutes,

    /// 1 = lịch đơn lẻ; ≥ 2 = lặp hằng tuần.
    @Default(1) int weeks,

    /// Giờ bắt đầu buổi đầu (UTC).
    DateTime? startsAt,
    @Default(false) bool submitting,
    Object? error,
    @Default(false) bool slotConflict,

    /// Mã đang gõ ở ô "Mã giảm giá".
    @Default('') String couponInput,

    /// Kết quả áp mã hợp lệ (đúng với tổng tiền lúc kiểm tra); null = chưa áp.
    CouponCheck? coupon,
    @Default(false) bool couponChecking,

    /// Lý do mã không dùng được (câu tiếng Việt), hoặc lỗi gọi API.
    String? couponMessage,
    Object? couponError,
  }) = _WizardState;

  const WizardState._();

  bool get hasCouponProblem => couponMessage != null || couponError != null;

  bool get isRecurring => weeks > 1;
  bool get canContinueFromSubject => subjectKey != null && mode != null;
  bool get canContinueFromTime => startsAt != null;

  String? get subjectId => subjectKey?.split(':').first;
  String? get gradeLevelId => subjectKey?.split(':').last;
}

/// Hình thức học mà gia sư nhận.
List<BookingMode> allowedModes(TutorDetail tutor) =>
    switch (tutor.teachingMode) {
      TeachingMode.both => [BookingMode.online, BookingMode.offline],
      TeachingMode.online => [BookingMode.online],
      TeachingMode.offline => [BookingMode.offline],
    };

@riverpod
class BookingWizard extends _$BookingWizard {
  @override
  WizardState build(String tutorId) {
    // Gia sư chỉ có một môn/một hình thức thì chọn sẵn.
    final tutor = ref.watch(tutorDetailProvider(tutorId)).value;
    if (tutor == null) return const WizardState();
    final single = tutor.subjects.length == 1 ? tutor.subjects.single : null;
    final modes = allowedModes(tutor);
    return WizardState(
      subjectKey: single == null
          ? null
          : '${single.subjectId}:${single.gradeLevelId}',
      mode: modes.length == 1 ? modes.single : null,
    );
  }

  void selectSubject(String key) =>
      state = state.copyWith(subjectKey: key, error: null);

  void selectMode(BookingMode mode) =>
      state = state.copyWith(mode: mode, error: null);

  /// Đổi thời lượng thì khối giờ đã chọn có thể không còn vừa: chọn lại.
  void setDuration(int minutes) => state = _clearCoupon(
    state.copyWith(durationMinutes: minutes, startsAt: null, error: null),
  );

  /// Đổi lịch/thời lượng làm tổng tiền đổi: kết quả mã cũ không còn đúng.
  WizardState _clearCoupon(WizardState s) {
    _couponSeq++;
    return s.copyWith(
      coupon: null,
      couponChecking: false,
      couponMessage: null,
      couponError: null,
    );
  }

  int _couponSeq = 0;

  void setCouponInput(String value) => state = state.copyWith(
    couponInput: value,
    couponMessage: null,
    couponError: null,
  );

  /// Gỡ mã đã áp (và xoá ô nhập).
  void removeCoupon() {
    _couponSeq++;
    state = state.copyWith(
      coupon: null,
      couponInput: '',
      couponChecking: false,
      couponMessage: null,
      couponError: null,
    );
  }

  /// Kiểm tra mã với tổng tiền [amount]; chỉ giữ kết quả nếu lịch không đổi
  /// trong lúc chờ.
  Future<void> applyCoupon(int amount) async {
    final code = state.couponInput.trim();
    if (code.isEmpty || state.couponChecking) return;
    final seq = ++_couponSeq;
    state = state.copyWith(
      couponChecking: true,
      coupon: null,
      couponMessage: null,
      couponError: null,
    );
    try {
      final result = await ref
          .read(couponRepositoryProvider)
          .validate(code, amount: amount);
      if (seq != _couponSeq) return;
      state = result.valid
          ? state.copyWith(coupon: result, couponChecking: false)
          : state.copyWith(
              couponChecking: false,
              couponMessage:
                  result.message ??
                  errorCodeMessages[result.reason] ??
                  ErrorMessages.generic,
            );
    } on Object catch (e) {
      if (seq != _couponSeq) return;
      state = state.copyWith(couponChecking: false, couponError: e);
    }
  }

  void setRecurring({required bool on}) =>
      state = _clearCoupon(state.copyWith(weeks: on ? 4 : 1));

  void setWeeks(int weeks) =>
      state = _clearCoupon(state.copyWith(weeks: weeks.clamp(2, maxWeeks)));

  void pickSlot(DateTime startsAt) =>
      state = _clearCoupon(state.copyWith(startsAt: startsAt, error: null));

  /// Sang bước sau nếu bước hiện tại đủ dữ liệu.
  void next() {
    final ok = switch (state.step) {
      1 => state.canContinueFromSubject,
      2 => state.canContinueFromTime,
      _ => false,
    };
    if (ok) state = state.copyWith(step: state.step + 1, error: null);
  }

  void goTo(int step) {
    if (step >= 1 && step < state.step) {
      state = state.copyWith(step: step, error: null);
    }
  }

  /// Tạo lịch; trả `null` nếu lỗi (đã ghi vào `state.error`).
  Future<Booking?> submit() async {
    if (state.submitting ||
        !state.canContinueFromSubject ||
        !state.canContinueFromTime) {
      return null;
    }
    state = state.copyWith(submitting: true, error: null, slotConflict: false);
    final request = CreateBooking(
      tutorId: tutorId,
      subjectId: state.subjectId!,
      gradeLevelId: state.gradeLevelId!,
      mode: state.mode == BookingMode.offline ? 'Offline' : 'Online',
      startsAt: state.startsAt!.toUtc(),
      durationMinutes: state.durationMinutes,
      weeks: state.isRecurring ? state.weeks : null,
      couponCode: state.coupon?.code,
    );
    try {
      final booking = await ref.read(bookingRepositoryProvider).create(request);
      state = state.copyWith(submitting: false);
      return booking;
    } on Object catch (e) {
      final conflict = slotConflictCodes.contains(AppException.from(e).code);
      final couponFailed =
          AppException.from(e).code?.startsWith('coupon.') ?? false;
      if (conflict) {
        // Lưới giờ cũ đã sai: tải lại và bắt chọn lại giờ.
        ref.invalidate(tutorBusyProvider);
      }
      state = state.copyWith(
        submitting: false,
        // Lỗi mã hiện ở ô mã; các lựa chọn khác giữ nguyên.
        error: couponFailed ? null : e,
        couponMessage: couponFailed ? errorMessage(e) : null,
        coupon: couponFailed ? null : state.coupon,
        slotConflict: conflict,
        startsAt: conflict ? null : state.startsAt,
        step: conflict ? 2 : state.step,
      );
      return null;
    }
  }
}
