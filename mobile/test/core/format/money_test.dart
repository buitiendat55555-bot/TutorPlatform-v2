import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/format/money.dart';

void main() {
  group('formatVnd', () {
    test('dấu chấm ngăn nghìn, ký hiệu ₫ sau số', () {
      expect(formatVnd(1250000), '1.250.000 ₫');
    });

    test('số nhỏ và bằng 0', () {
      expect(formatVnd(0), '0 ₫');
      expect(formatVnd(999), '999 ₫');
    });

    test('số âm (hoàn tiền/trừ)', () {
      expect(formatVnd(-50000), '-50.000 ₫');
    });
  });

  group('parseVnd', () {
    test('nhận số nguyên, số thực nguyên và chuỗi', () {
      expect(parseVnd(150000), 150000);
      expect(parseVnd(150000.0), 150000);
      expect(parseVnd('150000'), 150000);
      expect(parseVnd(' 150000.00 '), 150000);
    });

    test('số lẻ hoặc rác bị từ chối (không âm thầm làm tròn tiền)', () {
      expect(() => parseVnd(1.5), throwsFormatException);
      expect(() => parseVnd('abc'), throwsFormatException);
      expect(() => parseVnd(null), throwsFormatException);
    });
  });
}
