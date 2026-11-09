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
}
