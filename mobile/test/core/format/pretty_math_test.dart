import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/format/pretty_math.dart';

/// Dấu cách không ngắt quanh toán tử (Đợt 12).
const _n = '\u00A0';

void main() {
  group('prettyMath', () {
    test('đổi số mũ viết bằng dấu mũ thành chữ số trên', () {
      expect(
        prettyMath('x^2 - 15x + 6 = 0'),
        'x²$_n-${_n}15x$_n+${_n}6$_n=${_n}0',
      );
      expect(
        prettyMath('(a+b)^2 = a^2 + 2ab + b^2'),
        '(a+b)²$_n=${_n}a²$_n+${_n}2ab$_n+${_n}b²',
      );
      expect(prettyMath('x^{10} và x^(-1)'), 'x¹⁰ và x⁻¹');
      expect(prettyMath('10^-3 m'), '10⁻³ m');
    });

    test('đổi chỉ số của biến x, y (Vi-ét, hệ phương trình)', () {
      expect(
        prettyMath('tổng x1 + x2 bằng -b/a, x_1·x_2 = c/a'),
        'tổng x₁$_n+${_n}x₂ bằng -b/a, x₁·x₂$_n=${_n}c/a',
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

    test(
      'Đợt 12: toán tử dính với hai vế, biểu thức không gãy dòng giữa chừng',
      () {
        expect(
          prettyMath('Có nghiệm khi Δ ≥ 0.'),
          'Có nghiệm khi Δ$_n≥${_n}0.',
        );
        expect(
          prettyMath('x = (-b ± √Δ) / (2a)'),
          'x$_n=$_n(-b$_n±$_n√Δ)$_n/$_n(2a)',
        );
        // Gạch nối trong chữ (Vi-ét) và dấu không có cách hai bên: giữ nguyên.
        expect(prettyMath('Hệ thức Vi-ét, a+b'), 'Hệ thức Vi-ét, a+b');
        // Đoạn LaTeX giữ nguyên.
        expect(prettyMath(r'$a + b$'), r'$a + b$');
      },
    );

    test(r'giữ nguyên đoạn LaTeX giữa hai dấu $', () {
      expect(
        prettyMath(r'x^2 và $x^2 + x_1$ rồi y1'),
        r'x² và $x^2 + x_1$ rồi y₁',
      );
      expect(prettyMath(r'giá $5 và x^2'), r'giá $5 và x²');
    });

    test('Đợt 21: dấu * làm phép nhân hiện thành ×, chỉ lúc hiển thị', () {
      expect(
        prettyMath('Điều kiện: (x + y) * 2 = 30'),
        'Điều kiện: (x$_n+${_n}y)$_n×${_n}2$_n=${_n}30',
      );
      expect(
        prettyMath('Diện tích 6 * 9 = 54'),
        'Diện tích 6$_n×${_n}9$_n=${_n}54',
      );
      expect(prettyMath('a * b'), 'a$_n×${_n}b');
      expect(prettyMath('x² * 3'), 'x²$_n×${_n}3');
      expect(prettyMath('2 * -3'), '2$_n×$_n-3');
      // Viết liền: vế trái là số hoặc ngoặc đóng.
      expect(
        prettyMath('2*3 và 3*x và (a+b)*(a-b)'),
        '2×3 và 3×x và (a+b)×(a-b)',
      );
      // Đoạn LaTeX giữ nguyên.
      expect(prettyMath(r'$2 * 3$'), r'$2 * 3$');
    });

    test('Đợt 21: dấu * không phải phép nhân giữ nguyên', () {
      const unchanged = [
        '* gạch đầu dòng',
        '**in đậm**',
        'a**b',
        'Lưu ý *',
        'mật khẩu a*b',
        'ghi chú (*) ở dưới',
        '5 ** 2',
      ];
      for (final s in unchanged) {
        expect(prettyMath(s), s, reason: s);
      }
    });
  });
}
