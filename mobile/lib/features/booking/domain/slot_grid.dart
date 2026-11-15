import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/features/tutors/data/dto/availability_slot.dart';
import 'package:tutorplatform/features/tutors/data/dto/busy_slot.dart';

/// Lưới tuần đặt lịch (bản Dart của `web/src/features/booking/slots.ts`).
///
/// Lịch rảnh của gia sư lưu theo **giờ Việt Nam** (thứ + giờ trong ngày), còn
/// khung bận và `startsAt` gửi API là **UTC**. Mọi phép đổi ngày đi qua
/// [toVn]/[fromVn] (UTC+7 cố định) nên không phụ thuộc múi giờ máy. Quy tắc
/// khớp backend (`BookingPolicy`): bước 30 phút, đặt trước ≥ 2 giờ và ≤ 60
/// ngày, thời lượng 60-180 phút, cả buổi nằm trọn trong một khung rảnh.
///
/// Hạn giữ chỗ KHÔNG nằm ở đây: lấy từ `paymentExpiresAt` của DTO. Đặt trước
/// tối thiểu/tối đa lấy từ `GET /api/config` (`minLeadTimeHours`,
/// `maxAdvanceDays`, có giá trị dự phòng khi offline); API vẫn kiểm lại khi
/// đặt.
const int stepMinutes = 30;
const List<int> durations = [60, 90, 120, 150, 180];
const int maxWeeks = 12;

enum CellState { free, busy, locked }

class SlotCell {
  const new({
    required this.startsAt,
    required this.minute,
    required this.state,
  });

  /// Thời điểm thật (UTC) của ô.
  final DateTime startsAt;

  /// Phút trong ngày theo giờ VN.
  final int minute;
  final CellState state;
}

class DayColumn {
  const new({
    required this.date,
    required this.weekday,
    required this.cells,
    required this.hasFree,
  });

  /// 00:00 giờ VN của ngày (UTC).
  final DateTime date;

  /// 0 = Chủ nhật … 6 = Thứ bảy.
  final int weekday;
  final Map<int, SlotCell> cells;
  final bool hasFree;
}

class WeekGrid {
  const new({required this.days, required this.rows});

  final List<DayColumn> days;

  /// Các mốc phút có ít nhất một khung rảnh trong tuần, tăng dần.
  final List<int> rows;
}

/// 0 = Chủ nhật … 6 (Dart: 1 = Thứ hai … 7 = Chủ nhật).
int vnWeekday(DateTime time) => toVn(time).weekday % 7;

/// 00:00 thứ Hai (giờ VN) của tuần chứa [date], dạng UTC.
DateTime vnWeekStart(DateTime date) {
  final p = toVn(date);
  final offset = p.weekday - 1;
  return fromVn(DateTime.utc(p.year, p.month, p.day - offset));
}

DateTime addDays(DateTime date, int days) => date.add(Duration(days: days));

/// Các buổi của lịch lặp hằng tuần (cùng giờ VN mỗi tuần).
List<DateTime> sessionStarts(DateTime first, int weeks) => [
  for (var i = 0; i < weeks; i++) first.add(Duration(days: 7 * i)),
];

/// Tiền một buổi = round(học phí/giờ × phút / 60), làm tròn như backend.
int sessionAmount(int hourlyRate, int durationMinutes) =>
    (hourlyRate * durationMinutes / 60).round();

/// Tổng tiền của cả lịch (đơn lẻ hoặc [weeks] tuần).
int bookingTotal(int hourlyRate, int durationMinutes, int weeks) =>
    sessionAmount(hourlyRate, durationMinutes) * weeks;

WeekGrid buildWeekGrid({
  required DateTime weekStart,
  required List<AvailabilitySlot> availability,
  required List<BusySlot> busy,
  required int durationMinutes,
  required DateTime now,
  required Duration minLead,
  required Duration maxAdvance,
}) {
  final ranges = <int, List<(int, int)>>{};
  for (final s in availability) {
    ranges.putIfAbsent(s.dayOfWeek.index, () => []).add((
      s.startMinute,
      s.endMinute,
    ));
  }
  bool overlapsBusy(DateTime start, DateTime end) =>
      busy.any((b) => b.startsAt.isBefore(end) && b.endsAt.isAfter(start));

  final earliest = now.add(minLead);
  final latest = now.add(maxAdvance);
  final duration = Duration(minutes: durationMinutes);
  const step = Duration(minutes: stepMinutes);

  final rowSet = <int>{};
  for (final list in ranges.values) {
    for (final (start, end) in list) {
      for (var m = start; m + stepMinutes <= end; m += stepMinutes) {
        rowSet.add(m);
      }
    }
  }
  final rows = rowSet.toList()..sort();

  final days = <DayColumn>[];
  for (var i = 0; i < 7; i++) {
    final date = addDays(weekStart, i);
    final weekday = vnWeekday(date);
    final dayRanges = ranges[weekday] ?? const <(int, int)>[];
    final cells = <int, SlotCell>{};
    var hasFree = false;
    for (final minute in rows) {
      if (!dayRanges.any(
        (r) => r.$1 <= minute && minute + stepMinutes <= r.$2,
      )) {
        continue;
      }
      final start = date.add(Duration(minutes: minute));
      CellState state;
      if (overlapsBusy(start, start.add(step))) {
        state = CellState.busy;
      } else {
        final fits = dayRanges.any(
          (r) => r.$1 <= minute && minute + durationMinutes <= r.$2,
        );
        final startable =
            fits &&
            !start.isBefore(earliest) &&
            !start.isAfter(latest) &&
            !overlapsBusy(start, start.add(duration));
        state = startable ? CellState.free : CellState.locked;
      }
      if (state == CellState.free) hasFree = true;
      cells[minute] = SlotCell(startsAt: start, minute: minute, state: state);
    }
    days.add(
      DayColumn(date: date, weekday: weekday, cells: cells, hasFree: hasFree),
    );
  }
  return WeekGrid(days: days, rows: rows);
}

/// Ô có thuộc khối đã chọn [selected, selected + thời lượng) không.
bool isInSelection(SlotCell cell, DateTime? selected, int durationMinutes) {
  if (selected == null) return false;
  final end = selected.add(Duration(minutes: durationMinutes));
  return !cell.startsAt.isBefore(selected) && cell.startsAt.isBefore(end);
}

DateTime firstBookableWeek(DateTime now, Duration minLead) =>
    vnWeekStart(now.add(minLead));

DateTime lastBookableWeek(DateTime now, Duration maxAdvance) =>
    vnWeekStart(now.add(maxAdvance));

/// `"18:30"` từ số phút trong ngày.
String formatMinutes(int total) {
  final h = (total ~/ 60).toString().padLeft(2, '0');
  final m = (total % 60).toString().padLeft(2, '0');
  return '$h:$m';
}
