/// Làm đẹp ký hiệu toán viết trơn trong nội dung AI soạn (thẻ ôn, quiz):
/// `x^2` → `x²`, `(a+b)^-1` → `(a+b)⁻¹`, `x^{10}` → `x¹⁰`, `x1`/`y2` → `x₁`/`y₂`.
///
/// Model cục bộ hay viết luỹ thừa bằng dấu mũ thay vì LaTeX; chỗ hiển thị là
/// `Text` thường nên học sinh thấy `x^2` thô (phát hiện khi chụp máy ảo Đợt 7).
/// Đoạn LaTeX `$…$` giữ nguyên (đã có widget vẽ công thức riêng). Chỉ đổi số
/// mũ là chữ số (có thể âm) — `2^n` hay `e^(x+1)` để nguyên vì không có ký tự
/// mũ Unicode đầy đủ cho chữ cái.
String prettyMath(String text) {
  if (!text.contains('^') &&
      !_subscript.hasMatch(text) &&
      !_operator.hasMatch(text)) {
    return text;
  }
  final parts = text.split(r'$');
  // Phần lẻ (giữa hai dấu $) là LaTeX ⇒ giữ nguyên; thiếu $ đóng thì phần cuối
  // vẫn là chữ thường.
  for (var i = 0; i < parts.length; i++) {
    if (i.isOdd && i != parts.length - 1) continue;
    parts[i] = parts[i]
        .replaceAllMapped(
          _power,
          (m) => '${m[1]}${_sup(m[2] ?? m[3] ?? m[4]!)}',
        )
        .replaceAllMapped(_subscript, (m) => '${m[1]}${_sub(m[2]!)}')
        .replaceAllMapped(_operator, (m) => '\u00A0${m[1]}\u00A0');
  }
  return parts.join(r'$');
}

final _power = RegExp(
  r'([\p{L}\d)\]])\^(?:\{(-?\d{1,3})\}|\((-?\d{1,3})\)|(-?\d{1,3})(?![\d.,]\d))',
  unicode: true,
);

/// `x1`, `y2`, `x_1` (chỉ biến x, y và chỉ số 1–3, đứng riêng) — đủ cho Vi-ét,
/// hệ phương trình; tránh đụng mã như "B1", "H2O", "IELTS 8".
final _subscript = RegExp(
  r'(?<![\p{L}\d])([xy])_?([1-3])(?![\p{L}\d])',
  unicode: true,
);

/// Toán tử đứng giữa hai dấu cách (`Δ ≥ 0`, `x = 3`, `b² - 4ac`): đổi hai dấu
/// cách thành dấu cách không ngắt để biểu thức không gãy dòng ngay sau toán
/// tử ("Δ ≥" cuối dòng, "0." đầu dòng sau — thấy trên máy ảo Đợt 12).
final _operator = RegExp(r' ([=≠<>≤≥≈±+\-−×÷/]) ');

const _supDigits = '⁰¹²³⁴⁵⁶⁷⁸⁹';
const _subDigits = '₀₁₂₃₄₅₆₇₈₉';

String _sup(String n) =>
    n.split('').map((c) => c == '-' ? '⁻' : _supDigits[int.parse(c)]).join();

String _sub(String n) =>
    n.split('').map((c) => _subDigits[int.parse(c)]).join();
