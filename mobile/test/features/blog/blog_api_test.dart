import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/blog/data/blog_api.dart';

import '../../support/fake_http.dart';

Map<String, Object?> _summary(int n) => {
  'slug': 'bai-$n',
  'title': 'Bài viết số $n',
  'summary': 'Tóm tắt $n.',
  'coverImageUrl': null,
  'tags': <String>[],
  'publishedAt': '2030-01-05T10:00:00Z',
  'authorName': 'Ban biên tập',
};

BlogApi _api(FakeAdapter adapter) => BlogApi(
  Dio(BaseOptions(baseUrl: 'http://api.test'))..httpClientAdapter = adapter,
);

Map<String, Object?> _page(List<Object?> items, {int page = 1}) => {
  'items': items,
  'page': page,
  'pageSize': 10,
  'totalCount': 25,
};

void main() {
  group('BlogApi.list', () {
    test('chỉ gửi page/pageSize khi không lọc; tag/q rỗng bị bỏ', () async {
      final adapter = FakeAdapter((_) => jsonBody(_page([_summary(1)])));
      final result = await _api(adapter)
          .list(page: 1, pageSize: 10, tag: '', q: '');
      expect(adapter.requests.single.queryParameters, {
        'page': 1,
        'pageSize': 10,
      });
      expect(result.items.single.slug, 'bai-1');
    });

    test(
      'gửi tag và q khi có, tính totalPages từ totalCount khi thiếu',
      () async {
        final adapter = FakeAdapter((_) => jsonBody(_page([], page: 2)));
        final result = await _api(adapter)
            .list(page: 2, pageSize: 10, tag: 'ai', q: 'toán');
        expect(adapter.requests.single.queryParameters, {
          'tag': 'ai',
          'q': 'toán',
          'page': 2,
          'pageSize': 10,
        });
        expect(result.totalPages, 3);
        expect(result.hasMore, isTrue);
        expect(result.items, isEmpty);
      },
    );

    test(
      'lỗi 500 => AppException có status; mất mạng => isNetworkError',
      () async {
        await expectLater(
          _api(FakeAdapter((_) => problemBody(500)))
              .list(page: 1, pageSize: 10),
          throwsA(isA<AppException>().having((e) => e.status, 'status', 500)),
        );
        await expectLater(
          _api(FakeAdapter((o) => throw connectionError(o)))
              .list(page: 1, pageSize: 10),
          throwsA(
            isA<AppException>().having((e) => e.isNetworkError, 'net', true),
          ),
        );
      },
    );
  });

  group('BlogApi.get', () {
    test('mã hoá slug trong đường dẫn (không cho chèn / hay ?)', () async {
      final adapter = FakeAdapter(
        (_) => jsonBody({..._summary(1), 'bodyMarkdown': '# x'}),
      );
      await _api(adapter).get('a/b?x=1');
      expect(adapter.requests.single.path, '/api/blog/a%2Fb%3Fx%3D1');
    });

    test('404 blog.not_found => AppException giữ code và status', () async {
      final api = _api(
        FakeAdapter((_) => problemBody(404, code: 'blog.not_found')),
      );
      await expectLater(
        api.get('khong-co'),
        throwsA(
          isA<AppException>()
              .having((e) => e.status, 'status', 404)
              .having((e) => e.code, 'code', 'blog.not_found'),
        ),
      );
    });
  });
}
