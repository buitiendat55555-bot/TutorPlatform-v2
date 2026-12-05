import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/format/pretty_math.dart';

void main() {
  group('prettyMath', () {
    test('đổi số mũ viết bằng dấu mũ thành chữ số trên', () {
      expect(prettyMath('x^2 - 15x + 6 = 0'), 'x² - 15x + 6 = 0');
      expect(prettyMath('(a+b)^2 = a^2 + 2ab + b^2'), '(a+b)² = a² + 2ab + b²');
      expect(prettyMath('x^{10} và x^(-1)'), 'x¹⁰ và x⁻¹');
      expect(prettyMath('10^-3 m'), '10⁻³ m');
    });

    test('đổi chỉ số của biến x, y (Vi-ét, hệ phương trình)', () {
      expect(
        prettyMath('tổng x1 + x2 bằng -b/a, x_1·x_2 = c/a'),
        'tổng x₁ + x₂ bằng -b/a, x₁·x₂ = c/a',
      );
    });

    test('không đụng chữ thường, mã, số mũ là chữ hay biểu thức', () {
      const unchanged = [
        'Trình độ B1, nước là H2O, IELTS 8.0',
        '2^n và e^(x+1) và x^(2+1)',
        'max1 và box2 và x12',
        'Phương trình bậc hai',
        '2^1.5',
      ];
      for (final s in unchanged) {
        expect(prettyMath(s), s, reason: s);
      }
    });

    test(r'giữ nguyên đoạn LaTeX giữa hai dấu $', () {
      expect(
        prettyMath(r'x^2 và $x^2 + x_1$ rồi y1'),
        r'x² và $x^2 + x_1$ rồi y₁',
      );
      expect(prettyMath(r'giá $5 và x^2'), r'giá $5 và x²');
    });
  });
}
