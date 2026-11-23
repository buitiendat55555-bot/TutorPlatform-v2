@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh màn Blog (390x844, sáng + tối).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots
const _out = '../../../docs/screenshots/blog';

Map<String, Object?> _summary(
  String slug,
  String title,
  String summary,
  List<String> tags,
) => {
  'slug': slug,
  'title': title,
  'summary': summary,
  'coverImageUrl': null,
  'tags': tags,
  'publishedAt': '2030-01-05T10:00:00Z',
  'authorName': 'Ban biên tập',
};

const _body = '''
Chọn gia sư đúng người quan trọng hơn chọn gia sư đắt tiền. Trước buổi học đầu tiên, bạn nên chuẩn bị ba việc sau.

## Ba việc nên làm trước buổi đầu

1. Viết ra **mục tiêu cụ thể**, ví dụ "đạt 8 điểm Toán giữa kỳ".
2. Gom lại bài kiểm tra gần nhất để gia sư thấy chỗ đang hụt.
3. Chọn khung giờ bạn còn tỉnh táo, không phải giờ trống nhất.

> Một buổi học thử 30 phút cho bạn biết nhiều hơn mười lời giới thiệu.

Xem thêm cách dùng [trợ giảng AI](https://tutorplatform.example/tro-giang) để ôn bài giữa hai buổi.
''';

TestBackend _backend() => TestBackend()
  ..on(
    'GET /api/blog',
    (_) => jsonBody(
      paged([
        _summary(
          'chon-gia-su',
          'Cách chọn gia sư phù hợp ngay từ buổi đầu',
          'Ba việc nên chuẩn bị trước khi học thử để buổi đầu tiên không phí.',
          ['gia-su', 'meo-hoc'],
        ),
        _summary(
          'tro-giang-ai',
          'Dùng trợ giảng AI để ôn bài giữa hai buổi',
          'Hỏi đáp, flashcard và tóm tắt buổi học, chạy hoàn toàn trên máy.',
          ['ai'],
        ),
      ]),
    ),
  )
  ..on(
    'GET /api/blog/chon-gia-su',
    (_) => jsonBody({
      ..._summary(
        'chon-gia-su',
        'Cách chọn gia sư phù hợp ngay từ buổi đầu',
        'Ba việc nên chuẩn bị trước khi học thử để buổi đầu tiên không phí.',
        ['gia-su', 'meo-hoc'],
      ),
      'bodyMarkdown': _body,
    }),
  );

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final mode = dark ? Brightness.dark : Brightness.light;

    testApp('danh-sach $suffix', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(),
        location: '/blog',
        brightness: mode,
      );
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-danh-sach-$suffix.png'),
      );
    });

    testApp('bai-viet $suffix', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(),
        location: '/blog/chon-gia-su',
        brightness: mode,
      );
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-bai-viet-$suffix.png'),
      );
    });
  }
}
