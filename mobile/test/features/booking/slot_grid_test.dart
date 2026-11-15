import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/features/booking/domain/slot_grid.dart';
import 'package:tutorplatform/features/config/data/public_config.dart';
import 'package:tutorplatform/features/tutors/data/dto/availability_slot.dart';
import 'package:tutorplatform/features/tutors/data/dto/busy_slot.dart';

AvailabilitySlot _slot(ApiDayOfWeek d, String from, String to) =>
    AvailabilitySlot(dayOfWeek: d, startTime: from, endTime: to);

void main() {
  final minLead = PublicConfig.fallback.minLead;
  // Thứ hai 2030-01-07, 00:00 giờ VN = 2030-01-06T17:00Z.
  final weekStart = DateTime.utc(2030, 1, 6, 17);
  final now = DateTime.utc(2029, 12);

  test('vnWeekStart: Chủ nhật tối UTC vẫn thuộc tuần của thứ Hai VN', () {
    // 2030-01-06T20:00Z = 03:00 Thứ hai 07/01 giờ VN.
    expect(vnWeekStart(DateTime.utc(2030, 1, 6, 20)), weekStart);
    // 2030-01-13T16:59Z = 23:59 Chủ nhật 13/01 giờ VN, vẫn tuần cũ.
    expect(vnWeekStart(DateTime.utc(2030, 1, 13, 16, 59)), weekStart);
    expect(
      vnWeekStart(DateTime.utc(2030, 1, 13, 17)),
      DateTime.utc(2030, 1, 13, 17),
    );
  });

  test('19:00 giờ VN thứ Hai ⇒ 12:00Z', () {
    final grid = buildWeekGrid(
      weekStart: weekStart,
      availability: [_slot(ApiDayOfWeek.monday, '18:00:00', '21:00:00')],
      busy: const [],
      durationMinutes: 60,
      now: now,
      minLead: PublicConfig.fallback.minLead,
      maxAdvance: PublicConfig.fallback.maxAdvance,
    );
    final monday = grid.days.first;
    expect(monday.weekday, 1);
    expect(monday.cells[19 * 60]!.startsAt, DateTime.utc(2030, 1, 7, 12));
    expect(monday.cells[19 * 60]!.state, CellState.free);
    expect(grid.days[1].cells, isEmpty);
    expect(grid.rows.first, 18 * 60);
    expect(grid.rows.last, 20 * 60 + 30);
  });

  test('ô không đủ chỗ cho cả buổi bị khoá, ô trùng khung bận là busy', () {
    final grid = buildWeekGrid(
      weekStart: weekStart,
      availability: [_slot(ApiDayOfWeek.monday, '18:00:00', '21:00:00')],
      busy: [
        BusySlot(
          startsAt: DateTime.utc(2030, 1, 7, 12),
          endsAt: DateTime.utc(2030, 1, 7, 13),
        ),
      ],
      durationMinutes: 90,
      now: now,
      minLead: PublicConfig.fallback.minLead,
      maxAdvance: PublicConfig.fallback.maxAdvance,
    );
    final cells = grid.days.first.cells;
    expect(cells[19 * 60]!.state, CellState.busy);
    expect(cells[19 * 60 + 30]!.state, CellState.busy);
    // 18:00-19:30 đè lên khung bận 19:00-20:00 ⇒ khoá.
    expect(cells[18 * 60]!.state, CellState.locked);
    // 20:00 + 90 phút = 21:30 > 21:00 ⇒ khoá.
    expect(cells[20 * 60]!.state, CellState.locked);
    expect(cells[20 * 60 + 30]!.state, CellState.locked);
  });

  test('quá khứ và dưới 2 giờ bị khoá; trước 2 giờ thì mở', () {
    final nowClose = DateTime.utc(2030, 1, 7, 10, 30); // 17:30 VN
    final grid = buildWeekGrid(
      weekStart: weekStart,
      availability: [_slot(ApiDayOfWeek.monday, '17:00:00', '22:00:00')],
      busy: const [],
      durationMinutes: 60,
      now: nowClose,
      minLead: minLead,
      maxAdvance: PublicConfig.fallback.maxAdvance,
    );
    final cells = grid.days.first.cells;
    expect(cells[17 * 60]!.state, CellState.locked);
    expect(cells[19 * 60]!.state, CellState.locked); // 19:00 = +1.5h
    expect(cells[19 * 60 + 30]!.state, CellState.free);
    // 19:30 VN = now + 2h: vừa đủ.
    expect(cells[19 * 60 + 30]!.startsAt, nowClose.add(minLead));
  });

  test('sessionStarts: lặp mỗi 7 ngày, giờ VN giữ nguyên', () {
    final starts = sessionStarts(DateTime.utc(2030, 1, 7, 12), 3);
    expect(starts, [
      DateTime.utc(2030, 1, 7, 12),
      DateTime.utc(2030, 1, 14, 12),
      DateTime.utc(2030, 1, 21, 12),
    ]);
    expect(toVn(starts.last).hour, 19);
  });

  test('sessionAmount làm tròn, bookingTotal nhân số buổi', () {
    expect(sessionAmount(250000, 90), 375000);
    expect(sessionAmount(100001, 90), 150002); // 150001.5 làm tròn lên
    expect(bookingTotal(250000, 60, 4), 1000000);
  });

  test('isInSelection nửa mở [start, start+thời lượng)', () {
    final start = DateTime.utc(2030, 1, 7, 12);
    SlotCell cell(int addMin) => SlotCell(
      startsAt: start.add(Duration(minutes: addMin)),
      minute: 0,
      state: CellState.free,
    );
    expect(isInSelection(cell(0), start, 60), isTrue);
    expect(isInSelection(cell(30), start, 60), isTrue);
    expect(isInSelection(cell(60), start, 60), isFalse);
    expect(isInSelection(cell(-30), start, 60), isFalse);
    expect(isInSelection(cell(0), null, 60), isFalse);
  });

  test('mốc đặt trước lấy từ cấu hình, không phải hằng', () {
    final now = DateTime.utc(2030, 1, 7, 10, 30); // 17:30 VN
    final grid = buildWeekGrid(
      weekStart: weekStart,
      availability: [_slot(ApiDayOfWeek.monday, '17:00:00', '23:30:00')],
      busy: const [],
      durationMinutes: 60,
      now: now,
      minLead: const Duration(hours: 4),
      maxAdvance: PublicConfig.fallback.maxAdvance,
    );
    final cells = grid.days.first.cells;
    expect(cells[21 * 60]!.state, CellState.locked); // +3,5h < 4h
    expect(cells[21 * 60 + 30]!.state, CellState.free); // +4h
  });

  test('tuần đặt được đầu/cuối theo cấu hình', () {
    final now = DateTime.utc(2030, 1, 7, 10);
    expect(
      firstBookableWeek(now, const Duration(days: 8)),
      vnWeekStart(now.add(const Duration(days: 8))),
    );
    expect(
      lastBookableWeek(now, const Duration(days: 30)),
      vnWeekStart(now.add(const Duration(days: 30))),
    );
  });

  test('PublicConfig đọc mốc đặt lịch, thiếu thì dùng mặc định', () {
    final json = <String, Object?>{
      'paymentTimeoutMinutes': 15,
      'freeCancellationHours': 24,
      'disputeWindowHours': 24,
      'classroomJoinBeforeMinutes': 15,
      'classroomJoinAfterMinutes': 30,
      'timeZone': 'Asia/Ho_Chi_Minh',
    };
    expect(PublicConfig.fromJson(json).minLead, const Duration(hours: 2));
    final c = PublicConfig.fromJson({
      ...json,
      'minLeadTimeHours': 3,
      'maxAdvanceDays': 45,
    });
    expect(c.minLead, const Duration(hours: 3));
    expect(c.maxAdvance, const Duration(days: 45));
  });
}
