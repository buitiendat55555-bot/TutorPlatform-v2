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

    group('Đợt 10: công thức giữa dòng', () {
      ({String tex, bool display}) one(String s) {
        final m = spans(s).whereType<MdMath>().single;
        return (tex: m.tex, display: m.display);
      }

      test(r'$$…$$ giữa câu (lỗi màn Chụp bài tập)', () {
        final s = spans(r'b) Tính tổng hai nghiệm $$x_1 + x_2$$');
        expect((s.first as MdText).text, 'b) Tính tổng hai nghiệm ');
        expect(one(r'b) Tính tổng hai nghiệm $$x_1 + x_2$$'), (
          tex: 'x_1 + x_2',
          display: true,
        ));
        expect(s.whereType<MdText>().any((t) => t.text.contains(r'$')), false);
      });

      test(r'\[…\] giữa câu và \(…\) sát chữ', () {
        expect(one(r'Ta có \[\Delta = b^2 - 4ac\] nên'), (
          tex: r'\Delta = b^2 - 4ac',
          display: true,
        ));
        expect(one(r'nghiệm\(x=3\)là'), (tex: 'x=3', display: false));
      });

      test('nhiều công thức trộn trong một dòng', () {
        final maths = spans(
          r'Với $a=2$, $$b=-7$$ và \(c=3\) thì \[x_1 x_2 = \frac{3}{2}\].',
        ).whereType<MdMath>().map((m) => m.tex);
        expect(maths, ['a=2', 'b=-7', 'c=3', r'x_1 x_2 = \frac{3}{2}']);
      });

      test(r'$$ xuống dòng bên trong một đoạn', () {
        final s = spans('Ta có \$\$x =\n1\$\$ nhé');
        expect(s.whereType<MdMath>().single.tex, 'x =\n1');
      });

      test(r'\$ là dấu đô la; $$ chưa đóng giữ là chữ', () {
        expect(spans(r'Giá \$5').whereType<MdMath>(), isEmpty);
        expect((spans(r'Giá \$5').single as MdText).text, r'Giá $5');
        final open = spans(r'Ta có $$x^2 + ');
        expect(open.whereType<MdMath>(), isEmpty);
        expect((open.single as MdText).text, r'Ta có $$x^2 + ');
      });

      test('đậm, code, trích dẫn vẫn đúng quanh công thức', () {
        final s = spans(r'**Bước 1** dùng `delta` [2] với $\Delta>0$');
        expect(s.whereType<MdBold>().single.text, 'Bước 1');
        expect(s.whereType<MdCode>().single.text, 'delta');
        expect(s.whereType<MdCite>().single.index, 2);
        expect(s.whereType<MdMath>().single.tex, r'\Delta>0');
      });
    });
  });

  test('Đợt 12: danh sách số bị gạch đầu dòng chen giữa giữ số thật', () {
    final blocks = parseMarkdown(
      '1. Phân tích\n- ý phụ\n2. Đặt từng thừa số bằng 0\n3. Kết luận',
    );
    final lists = blocks.whereType<MdList>().toList();
    expect(lists, hasLength(3));
    expect(lists[0].start, 1);
    expect(lists[1].ordered, isFalse);
    expect(lists[2].start, 2);
    expect(lists[2].items, hasLength(2));
  });
}
