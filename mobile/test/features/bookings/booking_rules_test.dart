import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/domain/booking_rules.dart';
import 'package:tutorplatform/features/config/data/public_config.dart';

import '../../support/fixtures.dart';

final _start = DateTime.utc(2030, 1, 7, 12);

/// Cấu hình như `GET /api/config` trả (mặc định backend).
const PublicConfig _cfg = PublicConfig.fallback;

bool _join(Booking b, BookingSession s, DateTime now) =>
    canJoin(b, s, now, _cfg);

bool _soon(Booking b, BookingSession s, DateTime now) =>
    joinOpensSoon(b, s, now, _cfg);

Booking _booking({
  String status = 'Confirmed',
  String mode = 'Online',
  List<Map<String, Object?>>? sessions,
  bool hasReview = false,
  DateTime? cancellableUntil,
}) {
  final json = bookingJson(status: status)
    ..['mode'] = mode
    ..['hasReview'] = hasReview;
  if (sessions != null) json['sessions'] = sessions;
  // Như API: mốc huỷ miễn phí = buổi sắp tới - cửa sổ huỷ (mặc định 24 giờ).
  json['cancellableUntil'] =
      cancellableUntil?.toIso8601String() ??
      (status == 'Confirmed'
          ? _start.subtract(const Duration(hours: 24)).toIso8601String()
          : null);
  return Booking.fromJson(json);
}

Map<String, Object?> _session({
  String id = 's1',
  DateTime? start,
  int minutes = 90,
  String status = 'Scheduled',
  String payout = 'Held',
  DateTime? releaseAfter,
  num amount = 375000,
  int discount = 0,
}) {
  final s = start ?? _start;
  return {
    'id': id,
    'startsAt': s.toIso8601String(),
    'endsAt': s.add(Duration(minutes: minutes)).toIso8601String(),
    'durationMinutes': minutes,
    'amount': amount,
    'discountAmount': discount,
    'status': status,
    'payoutStatus': payout,
    'releaseAfter': releaseAfter?.toIso8601String(),
    'completedAt': null,
    'completedAutomatically': false,
  };
}

void main() {
  group('tabStatus', () {
    test('mỗi tab ứng đúng một status của API', () {
      expect(tabStatus(BookingTab.upcoming), BookingStatus.confirmed);
      expect(tabStatus(BookingTab.pending), BookingStatus.pending);
      expect(tabStatus(BookingTab.completed), BookingStatus.completed);
      expect(tabStatus(BookingTab.cancelled), BookingStatus.cancelled);
      expect(
        tabStatus(BookingTab.cancelled, EndedKind.rejected),
        BookingStatus.rejected,
      );
      expect(
        tabStatus(BookingTab.cancelled, EndedKind.expired),
        BookingStatus.expired,
      );
      expect(statusWireName(BookingStatus.awaitingPayment), 'AwaitingPayment');
    });
  });

  group('canJoin (cửa sổ -15/+30 phút)', () {
    final b = _booking(sessions: [_session()]);
    final s = b.sessions.single;

    test('trước 15 phút chưa vào được, đúng -15 phút thì vào được', () {
      expect(
        _join(b, s, _start.subtract(const Duration(minutes: 16))),
        isFalse,
      );
      expect(_join(b, s, _start.subtract(const Duration(minutes: 15))), isTrue);
    });

    test('hết giờ +30 phút thì đóng', () {
      final end = _start.add(const Duration(minutes: 90));
      expect(_join(b, s, end.add(const Duration(minutes: 30))), isTrue);
      expect(_join(b, s, end.add(const Duration(minutes: 31))), isFalse);
    });

    test('lịch học tại nhà, chưa xác nhận, buổi đã chốt: không vào lớp', () {
      final now = _start.add(const Duration(minutes: 10));
      final offline = _booking(mode: 'Offline', sessions: [_session()]);
      expect(_join(offline, offline.sessions.single, now), isFalse);
      final pending = _booking(status: 'Pending', sessions: [_session()]);
      expect(_join(pending, pending.sessions.single, now), isFalse);
      final done = _booking(sessions: [_session(status: 'Completed')]);
      expect(_join(done, done.sessions.single, now), isFalse);
    });

    test('joinOpensSoon: còn dưới 24 giờ tới lúc mở phòng', () {
      expect(_soon(b, s, _start.subtract(const Duration(hours: 5))), isTrue);
      expect(_soon(b, s, _start.subtract(const Duration(hours: 30))), isFalse);
      expect(_soon(b, s, _start.subtract(const Duration(minutes: 5))), isFalse);
    });
  });

  group('cửa sổ vào lớp lấy từ cấu hình, không hằng cứng', () {
    const custom = PublicConfig(
      paymentTimeoutMinutes: 30,
      freeCancellationHours: 12,
      disputeWindowHours: 48,
      classroomJoinBeforeMinutes: 5,
      classroomJoinAfterMinutes: 60,
      timeZone: 'Asia/Ho_Chi_Minh',
    );
    final b = _booking(sessions: [_session()]);
    final s = b.sessions.single;

    test('trước 5 phút mới vào được (cấu hình), -10 phút thì chưa', () {
      final before10 = _start.subtract(const Duration(minutes: 10));
      expect(canJoin(b, s, before10, custom), isFalse);
      expect(canJoin(b, s, before10, _cfg), isTrue);
      expect(
        canJoin(b, s, _start.subtract(const Duration(minutes: 5)), custom),
        isTrue,
      );
    });

    test('sau giờ kết thúc 60 phút (cấu hình) vẫn vào được', () {
      final end = _start.add(const Duration(minutes: 90));
      expect(
        canJoin(b, s, end.add(const Duration(minutes: 60)), custom),
        isTrue,
      );
      expect(
        canJoin(b, s, end.add(const Duration(minutes: 61)), custom),
        isFalse,
      );
    });
  });

  group('sessionPhase / nextSessionId', () {
    final b = _booking(
      sessions: [
        _session(),
        _session(id: 's2', start: _start.add(const Duration(days: 7))),
        _session(
          id: 's0',
          start: _start.subtract(const Duration(days: 7)),
          status: 'Completed',
        ),
      ],
    );

    test('buổi lên lịch sớm nhất chưa kết thúc là buổi kế tiếp', () {
      final now = _start.subtract(const Duration(days: 1));
      expect(nextSessionId(b, now), 's1');
      expect(sessionPhase(b.sessions[0], 's1', now), SessionPhase.upcoming);
      expect(sessionPhase(b.sessions[1], 's1', now), SessionPhase.scheduled);
      expect(sessionPhase(b.sessions[2], 's1', now), SessionPhase.done);
    });

    test('đang diễn ra và quá giờ chưa chốt', () {
      expect(
        sessionPhase(
          b.sessions[0],
          's1',
          _start.add(const Duration(minutes: 5)),
        ),
        SessionPhase.live,
      );
      expect(
        sessionPhase(b.sessions[0], 's2', _start.add(const Duration(hours: 3))),
        SessionPhase.awaitingClose,
      );
    });
  });

  group('cancelQuote (mốc cancellableUntil)', () {
    test('lịch xác nhận còn >= 24 giờ: huỷ được, hoàn các buổi đang giữ', () {
      final b = _booking(
        sessions: [
          _session(),
          _session(id: 's2', start: _start.add(const Duration(days: 7))),
        ],
      );
      final q = cancelQuote(b, _start.subtract(const Duration(hours: 24)));
      expect(q.allowed, isTrue);
      expect(q.refund, 750000);
      expect(q.sessions, 2);
      expect(q.windowPassed, isFalse);
    });

    test('còn dưới 24 giờ: không huỷ được, báo quá hạn', () {
      final b = _booking(sessions: [_session()]);
      final q = cancelQuote(
        b,
        _start.subtract(const Duration(hours: 23, minutes: 59)),
      );
      expect(q.allowed, isFalse);
      expect(q.windowPassed, isTrue);
    });

    test('mốc huỷ lấy từ cancellableUntil của DTO, không từ hằng 24 giờ', () {
      // Server đổi chính sách còn 12 giờ: cancellableUntil = bắt đầu - 12 giờ.
      final b = _booking(
        sessions: [_session()],
        cancellableUntil: _start.subtract(const Duration(hours: 12)),
      );
      final ok = cancelQuote(b, _start.subtract(const Duration(hours: 13)));
      expect(ok.allowed, isTrue);
      final late = cancelQuote(b, _start.subtract(const Duration(hours: 11)));
      expect(late.allowed, isFalse);
      expect(late.windowPassed, isTrue);
    });

    test('lịch chờ xác nhận huỷ lúc nào cũng được hoàn 100%', () {
      final b = _booking(status: 'Pending', sessions: [_session()]);
      final q = cancelQuote(b, _start.subtract(const Duration(hours: 1)));
      expect(q.allowed, isTrue);
      expect(q.refund, 375000);
    });

    test('chờ thanh toán: huỷ được nhưng không có khoản hoàn', () {
      final b = _booking(
        status: 'AwaitingPayment',
        sessions: [_session(payout: 'Unpaid')],
      );
      final q = cancelQuote(b, _start.subtract(const Duration(hours: 1)));
      expect(q.allowed, isTrue);
      expect(q.refund, 0);
    });

    test('đã hoàn thành / đã huỷ / không còn buổi: không huỷ', () {
      for (final status in ['Completed', 'Cancelled', 'Rejected', 'Expired']) {
        final b = _booking(status: status, sessions: [_session()]);
        expect(cancelQuote(b, _start).allowed, isFalse, reason: status);
      }
      final past = _booking(sessions: [_session(status: 'Completed')]);
      expect(cancelQuote(past, _start).allowed, isFalse);
    });
  });

  group('canReview', () {
    test('chỉ khi có buổi hoàn thành và chưa đánh giá', () {
      final done = _booking(
        status: 'Completed',
        sessions: [_session(status: 'Completed')],
      );
      expect(canReview(done), isTrue);
      final reviewed = _booking(
        status: 'Completed',
        hasReview: true,
        sessions: [_session(status: 'Completed')],
      );
      expect(canReview(reviewed), isFalse);
      final none = _booking(sessions: [_session()]);
      expect(canReview(none), isFalse);
    });
  });

  group('canDispute (24 giờ sau khi chốt)', () {
    final release = _start.add(const Duration(hours: 25));
    BookingSession s({String status = 'Completed', String? payout}) =>
        BookingSession.fromJson(
          _session(
            status: status,
            payout: payout ?? 'ReleasePending',
            releaseAfter: release,
          ),
        );

    test('trong cửa sổ thì khiếu nại được, quá releaseAfter thì không', () {
      expect(
        canDispute(s(), release.subtract(const Duration(minutes: 1))),
        isTrue,
      );
      expect(canDispute(s(), release), isFalse);
    });

    test('vắng mặt khiếu nại được; chưa chốt hoặc đã giải ngân thì không', () {
      final now = release.subtract(const Duration(hours: 1));
      expect(canDispute(s(status: 'NoShow'), now), isTrue);
      expect(canDispute(s(status: 'Scheduled'), now), isFalse);
      expect(canDispute(s(payout: 'Released'), now), isFalse);
      expect(canDispute(s(payout: 'Disputed'), now), isFalse);
    });
  });

  test('paymentBreakdown trừ giảm giá cho học viên, gia sư giữ gross', () {
    final b = _booking(
      sessions: [
        _session(discount: 25000),
        _session(id: 's2', payout: 'Refunded', discount: 25000),
      ],
    );
    final s = paymentBreakdown(b, forStudent: true);
    expect(s.held, 350000);
    expect(s.refunded, 350000);
    final t = paymentBreakdown(b, forStudent: false);
    expect(t.held, 375000);
    expect(t.total, 375000);
  });

  test('cancelQuote hoàn đúng số học viên đã trả (trừ giảm giá)', () {
    final b = _booking(sessions: [_session(discount: 25000)]);
    expect(
      cancelQuote(b, _start.subtract(const Duration(days: 3))).refund,
      350000,
    );
  });

  test('paymentBreakdown gộp theo trạng thái chi trả', () {
    final b = _booking(
      sessions: [
        _session(),
        _session(id: 's2', payout: 'ReleasePending'),
        _session(id: 's3', payout: 'Released'),
        _session(id: 's4', payout: 'Refunded'),
      ],
    );
    final m = paymentBreakdown(b, forStudent: true);
    expect(m.held, 750000);
    expect(m.released, 375000);
    expect(m.refunded, 375000);
  });
}
