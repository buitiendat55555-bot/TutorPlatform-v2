import 'package:flutter/material.dart';
import 'package:flutter_markdown_plus/flutter_markdown_plus.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/platform/url_opener.dart';
import 'package:tutorplatform/features/blog/data/dto/blog_post.dart';
import 'package:tutorplatform/features/blog/domain/blog_url.dart';
import 'package:tutorplatform/features/blog/domain/strip_html.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

Map<String, Object?> _summary(
  int n, {
  List<String> tags = const ['meo-hoc'],
  String? cover,
}) => {
  'slug': 'bai-$n',
  'title': 'Bài viết số $n',
  'summary': 'Tóm tắt bài số $n.',
  'coverImageUrl': cover,
  'tags': tags,
  'publishedAt': '2030-01-05T10:00:00Z',
  'authorName': 'Ban biên tập',
};

Map<String, Object?> _post(String body, {String? cover}) => {
  ..._summary(1, cover: cover),
  'bodyMarkdown': body,
};

TestBackend _backend({
  List<Map<String, Object?>>? list,
  Map<String, Object?>? post,
  int postStatus = 200,
  bool listFails = false,
  List<Map<String, String?>>? calls,
}) => TestBackend()
  ..on('GET /api/blog', (o) {
    calls?.add({
      'q': o.queryParameters['q'] as String?,
      'tag': o.queryParameters['tag'] as String?,
      'page': '${o.queryParameters['page']}',
    });
    if (listFails) return problemBody(500, title: 'boom');
    final all = list ?? [for (var i = 1; i <= 3; i++) _summary(i)];
    final page = o.queryParameters['page'] as int;
    final q = (o.queryParameters['q'] as String?) ?? '';
    final tag = (o.queryParameters['tag'] as String?) ?? '';
    final filtered = [
      for (final p in all)
        if ((q.isEmpty || (p['title']! as String).contains(q)) &&
            (tag.isEmpty || (p['tags']! as List).contains(tag)))
          p,
    ];
    const size = 10;
    final from = (page - 1) * size;
    final slice = filtered.skip(from).take(size).toList();
    return jsonBody(paged(slice, page: page, totalCount: filtered.length));
  })
  ..on('GET /api/blog/bai-1', (_) {
    if (postStatus == 404) {
      return problemBody(404, code: 'blog.not_found', title: 'Không tìm thấy');
    }
    if (postStatus == 500) return problemBody(500, title: 'boom');
    return jsonBody(post ?? _post('Nội dung **đậm** bài một.'));
  });

String _allText(WidgetTester tester) => tester
    .widgetList<RichText>(find.byType(RichText))
    .map((r) => r.text.toPlainText())
    .join('\n');

void main() {
  group('DTO và URL an toàn', () {
    test('đọc đủ trường; tags/ảnh vắng mặt ⇒ rỗng/null', () {
      final s = BlogPostSummary.fromJson(_summary(1, cover: 'https://x.vn/a'));
      expect(s.slug, 'bai-1');
      expect(s.tags, ['meo-hoc']);
      expect(s.coverImageUrl, 'https://x.vn/a');
      expect(s.publishedAt.isUtc, isTrue);
      final p = BlogPost.fromJson({
        'slug': 's',
        'title': 't',
        'summary': 'm',
        'publishedAt': '2030-01-05T10:00:00Z',
        'authorName': 'a',
        'bodyMarkdown': '# x',
      });
      expect(p.tags, isEmpty);
      expect(p.coverImageUrl, isNull);
      expect(p.bodyMarkdown, '# x');
    });

    test('liên kết: chỉ http/https/mailto tuyệt đối', () {
      expect(safeBlogLink('https://a.vn/x'), isNotNull);
      expect(safeBlogLink('http://a.vn'), isNotNull);
      expect(safeBlogLink('mailto:a@b.vn'), isNotNull);
      for (final bad in [
        'javascript:alert(1)',
        ' JavaScript:alert(1)',
        'data:text/html,x',
        'vbscript:x',
        '/tuong-doi',
        '//evil.com',
        'file:///etc/passwd',
        '',
        null,
      ]) {
        expect(safeBlogLink(bad), isNull, reason: '$bad');
      }
    });

    test('ảnh: chỉ https', () {
      expect(safeBlogImage('https://a.vn/a.png'), isNotNull);
      expect(safeBlogImage('http://a.vn/a.png'), isNull);
      expect(safeBlogImage('data:image/png;base64,AA'), isNull);
      expect(safeBlogImage('javascript:x'), isNull);
    });

    test('stripRawHtml bỏ thẻ, giữ chữ, mã và liên kết tự động', () {
      expect(stripRawHtml('a <script>alert(1)</script> b'), 'a alert(1) b');
      expect(stripRawHtml('<img src=x onerror=alert(1)>ok'), 'ok');
      expect(stripRawHtml('x <!-- ẩn --> y'), 'x  y');
      expect(stripRawHtml('dùng `<div>` nhé'), 'dùng `<div>` nhé');
      expect(
        stripRawHtml('\n```html\n<script>x</script>\n```\n'),
        '\n```html\n<script>x</script>\n```\n',
      );
      expect(
        stripRawHtml('<https://a.vn> và <a@b.vn>'),
        '<https://a.vn> và <a@b.vn>',
      );
      expect(stripRawHtml('1 < 2 và 3 > 2'), '1 < 2 và 3 > 2');
    });
  });

  group('Danh sách', () {
    testWidgets('khách vào được /blog; thẻ có tiêu đề, tóm tắt, tag, tác giả', (
      tester,
    ) async {
      await pumpApp(tester, backend: _backend(), location: '/blog');
      expect(find.text('Bài viết số 1'), findsOneWidget);
      expect(find.text('Tóm tắt bài số 2.'), findsOneWidget);
      expect(find.text('meo-hoc'), findsWidgets);
      expect(find.text('Ban biên tập · 05/01/2030'), findsWidgets);
    });

    testWidgets('lối vào từ tab Khám phá (khách)', (tester) async {
      await pumpApp(tester, backend: _backend());
      await tester.scrollUntilVisible(
        find.text('Mẹo học và cách chọn gia sư'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      // Cuộn thêm để thẻ không nằm dưới thanh điều hướng dưới.
      await tester.drag(find.byType(Scrollable).first, const Offset(0, -120));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Mẹo học và cách chọn gia sư'));
      await tester.pumpAndSettle();
      expect(find.text('Bài viết số 1'), findsOneWidget);
    });

    testWidgets('tìm kiếm gửi q; lọc chủ đề gửi tag', (tester) async {
      final calls = <Map<String, String?>>[];
      final list = [
        _summary(1, tags: ['meo-hoc']),
        _summary(2, tags: ['ai']),
        _summary(3, tags: ['ai']),
      ];
      await pumpApp(
        tester,
        backend: _backend(list: list, calls: calls),
        location: '/blog',
      );
      await tester.tap(find.text('ai').first);
      await tester.pumpAndSettle();
      expect(calls.last['tag'], 'ai');
      expect(find.text('Bài viết số 1'), findsNothing);
      expect(find.text('Bài viết số 2'), findsOneWidget);

      await tester.tap(find.text('Tất cả'));
      await tester.pumpAndSettle();
      await tester.enterText(find.byType(TextField), 'số 3');
      await tester.testTextInput.receiveAction(TextInputAction.search);
      await tester.pumpAndSettle();
      expect(calls.last['q'], 'số 3');
      expect(find.text('Bài viết số 3'), findsOneWidget);
      expect(find.text('Bài viết số 2'), findsNothing);
    });

    testWidgets('không khớp ⇒ trạng thái rỗng có nút xem tất cả', (
      tester,
    ) async {
      await pumpApp(tester, backend: _backend(), location: '/blog');
      await tester.enterText(find.byType(TextField), 'không-có-gì');
      await tester.testTextInput.receiveAction(TextInputAction.search);
      await tester.pumpAndSettle();
      expect(find.text('Không có bài khớp tìm kiếm'), findsOneWidget);
      await tester.tap(find.text('Xem tất cả bài viết'));
      await tester.pumpAndSettle();
      expect(find.text('Bài viết số 1'), findsOneWidget);
    });

    testWidgets('chưa có bài nào ⇒ rỗng', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(list: const []),
        location: '/blog',
      );
      expect(find.text('Chưa có bài viết nào'), findsOneWidget);
    });

    testWidgets('lỗi ⇒ Thử lại tải lại được', (tester) async {
      final calls = <Map<String, String?>>[];
      await pumpApp(
        tester,
        backend: _backend(listFails: true, calls: calls),
        location: '/blog',
      );
      expect(find.text('Thử lại'), findsOneWidget);
      await tester.tap(find.text('Thử lại'));
      await tester.pumpAndSettle();
      expect(calls.length, 2);
    });

    testWidgets('cuộn xuống cuối tải trang 2', (tester) async {
      final calls = <Map<String, String?>>[];
      final list = [for (var i = 1; i <= 14; i++) _summary(i)];
      await pumpApp(
        tester,
        backend: _backend(list: list, calls: calls),
        location: '/blog',
      );
      expect(calls.map((c) => c['page']), ['1']);
      await tester.dragUntilVisible(
        find.text('Bài viết số 14'),
        find.byType(Scrollable).last,
        const Offset(0, -300),
      );
      await tester.pumpAndSettle();
      expect(calls.map((c) => c['page']), ['1', '2']);
      expect(find.text('Bài viết số 14'), findsOneWidget);
    });

    testWidgets('chữ 1.3x không tràn', (tester) async {
      tester.platformDispatcher.textScaleFactorTestValue = 1.3;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      await pumpApp(tester, backend: _backend(), location: '/blog');
      expect(tester.takeException(), isNull);
    });
  });

  group('Chi tiết', () {
    testWidgets('khách mở bài từ danh sách; hiện tiêu đề và Markdown', (
      tester,
    ) async {
      await pumpApp(tester, backend: _backend(), location: '/blog');
      await tester.tap(find.text('Bài viết số 1'));
      await tester.pumpAndSettle();
      expect(find.text('Bài viết số 1'), findsOneWidget);
      expect(find.textContaining('Nội dung'), findsOneWidget);
      expect(find.byType(MarkdownBody), findsOneWidget);
    });

    testWidgets('404 ⇒ thông điệp thân thiện + về danh sách', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(postStatus: 404),
        location: '/blog/bai-1',
      );
      expect(
        find.text('Bài viết này không còn hoặc chưa được đăng'),
        findsOneWidget,
      );
      await tester.tap(find.text('Tất cả bài viết'));
      await tester.pumpAndSettle();
      expect(find.text('Bài viết số 1'), findsOneWidget);
    });

    testWidgets('Markdown KHÔNG render script/onerror/javascript:', (
      tester,
    ) async {
      const body =
          'Đoạn mở đầu.\n\n<script>alert(1)</script>\n\n'
          '<img src="https://a.vn/x.png" onerror="alert(2)">\n\n'
          '[bấm đây](javascript:alert(3)) và [an toàn](https://a.vn/ok)\n\n'
          '![ảnh http](http://a.vn/x.png)\n\n'
          '<div onclick="x()">trong div</div>';
      final opened = <Uri>[];
      await pumpApp(
        tester,
        backend: _backend(post: _post(body)),
        extra: [
          urlOpenerProvider.overrideWithValue((uri) async {
            opened.add(uri);
            return true;
          }),
        ],
        location: '/blog/bai-1',
      );
      final text = _allText(tester);
      expect(text, contains('Đoạn mở đầu.'));
      expect(text, contains('trong div'));
      expect(text, isNot(contains('<script')));
      expect(text, isNot(contains('onerror')));
      expect(text, isNot(contains('<img')));
      expect(text, isNot(contains('onclick')));
      expect(find.byType(Image), findsNothing);
      expect(
        find.textContaining('Ảnh không hiển thị vì không dùng địa chỉ https'),
        findsOneWidget,
      );

      // Liên kết javascript: không mở được; liên kết https mở ngoài app.
      final links = tester
          .widgetList<RichText>(find.byType(RichText))
          .expand(
            (r) => (r.text as TextSpan).toPlainText().contains('bấm đây')
                ? [r]
                : <RichText>[],
          );
      expect(links, isNotEmpty);
      final body0 = tester.widget<MarkdownBody>(find.byType(MarkdownBody));
      body0.onTapLink!('bấm đây', 'javascript:alert(3)', '');
      body0.onTapLink!('x', 'data:text/html,x', '');
      expect(opened, isEmpty);
      body0.onTapLink!('an toàn', 'https://a.vn/ok', '');
      expect(opened.single.toString(), 'https://a.vn/ok');
    });

    testWidgets('ảnh https trong bài được dựng bằng Image', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(post: _post('![bìa](https://img.example.vn/a.png)')),
        location: '/blog/bai-1',
      );
      await tester.pumpAndSettle();
      expect(find.byType(Image), findsOneWidget);
    });

    testWidgets('lỗi tải bài ⇒ Thử lại', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(postStatus: 500),
        location: '/blog/bai-1',
      );
      expect(find.text('Thử lại'), findsOneWidget);
    });
  });
}
