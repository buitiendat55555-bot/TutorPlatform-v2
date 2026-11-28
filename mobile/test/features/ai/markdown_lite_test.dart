import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/ai/domain/markdown_lite.dart';

void main() {
  test('đoạn, đậm, code và chỉ số trích dẫn', () {
    final blocks = parseMarkdown('Đạo hàm là **tốc độ** của `f(x)` [1].');
    final p = blocks.single as MdParagraph;
    expect(p.spans.whereType<MdBold>().single.text, 'tốc độ');
    expect(p.spans.whereType<MdCode>().single.text, 'f(x)');
    expect(p.spans.whereType<MdCite>().single.index, 1);
  });

  test('danh sách gạch đầu dòng và đánh số', () {
    final blocks = parseMarkdown('- một\n- hai\n\n1. a\n2. b');
    final bullets = blocks[0] as MdList;
    final numbered = blocks[1] as MdList;
    expect(bullets.ordered, isFalse);
    expect(bullets.items, hasLength(2));
    expect(numbered.ordered, isTrue);
    expect(numbered.items, hasLength(2));
  });

  test('khối code, kể cả chưa đóng khi đang stream', () {
    expect(
      (parseMarkdown('```\nx = 1\n```').single as MdCodeBlock).code,
      'x = 1',
    );
    expect((parseMarkdown('```\nx = 1').single as MdCodeBlock).code, 'x = 1');
  });

  test('dấu chưa đóng giữ nguyên là chữ, HTML không được diễn giải', () {
    final p = parseMarkdown('**dang viet <b>x</b>').single as MdParagraph;
    expect(p.spans.every((s) => s is MdText), isTrue);
    expect((p.spans.single as MdText).text, contains('<b>'));
  });

  group('công thức toán', () {
    List<MdInline> spans(String s) =>
        (parseMarkdown(s).single as MdParagraph).spans;

    test(r'$…$ và \(…\) trong dòng', () {
      final s = spans(r"Đạo hàm $(x^n)' = nx^{n-1}$ và \(\frac{a}{b}\).");
      final maths = s.whereType<MdMath>().map((m) => m.tex).toList();
      expect(maths, ["(x^n)' = nx^{n-1}", r'\frac{a}{b}']);
      expect((s.first as MdText).text, 'Đạo hàm ');
    });

    test(r'tiền "$5 và $10" và dấu $ đơn lẻ không bị hiểu là công thức', () {
      expect(spans(r'Giá $5 và $10 nhé').whereType<MdMath>(), isEmpty);
      expect(spans(r'Chỉ có một dấu $ ở đây').whereType<MdMath>(), isEmpty);
    });

    test(r'$$…$$ và \[…\] một dòng thành khối', () {
      final blocks = parseMarkdown(
        'Ta có:\n'
        r'$$x = \frac{-b}{2a}$$'
        '\nVậy',
      );
      expect(blocks, hasLength(3));
      expect((blocks[1] as MdMathBlock).tex, r'x = \frac{-b}{2a}');
      expect(
        (parseMarkdown(r'\[ a^2 + b^2 = c^2 \]').single as MdMathBlock).tex,
        'a^2 + b^2 = c^2',
      );
    });

    test('khối nhiều dòng; chưa đóng (đang stream) hiện như chữ', () {
      final done = parseMarkdown(
        [r'$$', r'\int_0^1 x\,dx', r'= \frac12', r'$$'].join('\n'),
      );
      expect(
        (done.single as MdMathBlock).tex,
        [r'\int_0^1 x\,dx', r'= \frac12'].join('\n'),
      );
      final open = parseMarkdown([r'$$', r'\int_0^1 x'].join('\n'));
      expect(open.single, isA<MdParagraph>());
    });

    test(r'$ chưa đóng khi đang stream giữ là chữ', () {
      expect(spans(r'Ta có $x^2 + ').whereType<MdMath>(), isEmpty);
    });
  });
}
