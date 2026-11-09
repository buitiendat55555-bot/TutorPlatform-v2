import 'package:flutter_test/flutter_test.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/l10n/generated/app_strings_vi.dart';

void main() {
  setUpAll(() => initializeDateFormatting('vi'));

  test('23:30Z => 06:30 VN hôm sau', () {
    final vn = toVn(DateTime.utc(2026, 11, 7, 23, 30));
    expect(
      [vn.year, vn.month, vn.day, vn.hour, vn.minute],
      [2026, 11, 8, 6, 30],
    );
  });

  test('19:00 VN => 12:00Z (lưới chọn giờ)', () {
    final utc = fromVn(DateTime(2026, 11, 8, 19));
    expect(utc, DateTime.utc(2026, 11, 8, 12));
    expect(utc.isUtc, isTrue);
  });

  test('fromVn là nghịch đảo của toVn', () {
    final t = DateTime.utc(2026, 1, 1, 17, 45);
    expect(fromVn(toVn(t)), t);
  });

  test('định dạng hiển thị theo giờ VN', () {
    final t = DateTime.utc(2026, 11, 7, 23, 30);
    expect(formatDate(t), '08/11/2026');
    expect(formatTime(t), '06:30');
    expect(formatDateTime(t), '06:30, 08/11/2026');
  });

  test('DateTime cục bộ cũng được đổi đúng (không phụ thuộc múi giờ máy)', () {
    final local = DateTime.utc(2026, 11, 8, 5).toLocal();
    expect(formatTime(local), '12:00');
  });

  group('formatRelative', () {
    final now = DateTime.utc(2026, 11, 8, 5); // 12:00 VN ngày 8

    test('hôm nay / hôm qua / ngày mai', () {
      expect(
        formatRelative(DateTime.utc(2026, 11, 8, 1), AppStringsVi(), now: now),
        'Hôm nay, 08:00',
      );
      expect(
        formatRelative(DateTime.utc(2026, 11, 7, 3), AppStringsVi(), now: now),
        'Hôm qua, 10:00',
      );
      expect(
        formatRelative(DateTime.utc(2026, 11, 9, 3), AppStringsVi(), now: now),
        'Ngày mai, 10:00',
      );
    });

    test('sát nửa đêm VN tính theo ngày VN, không theo UTC', () {
      // 17:30Z ngày 8 = 00:30 VN ngày 9 => "Ngày mai".
      expect(
        formatRelative(
          DateTime.utc(2026, 11, 8, 17, 30),
          AppStringsVi(),
          now: now,
        ),
        'Ngày mai, 00:30',
      );
    });

    test('xa hơn => ngày đầy đủ', () {
      expect(
        formatRelative(DateTime.utc(2026, 10, 1, 3), AppStringsVi(), now: now),
        '01/10/2026',
      );
    });
  });
}
