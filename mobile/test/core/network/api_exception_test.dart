import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/network/api_exception.dart';

Response<dynamic> _response(
  Object? data, {
  int status = 400,
  Map<String, List<String>> headers = const {},
}) => Response<dynamic>(
  requestOptions: RequestOptions(path: '/x'),
  statusCode: status,
  data: data,
  headers: Headers.fromMap(headers),
);

void main() {
  test('đọc ProblemDetails: status, code, title, traceId', () {
    final e = AppException.fromResponse(
      _response({
        'title': 'Không tìm thấy',
        'status': 404,
        'code': 'booking.not_found',
        'traceId': 'abc',
      }, status: 404),
    );
    expect(e.status, 404);
    expect(e.code, 'booking.not_found');
    expect(e.title, 'Không tìm thấy');
    expect(e.traceId, 'abc');
    expect(e.isNetworkError, isFalse);
  });

  test('ValidationProblemDetails: lỗi theo trường, khoá PascalCase', () {
    final e = AppException.fromResponse(
      _response({
        'errors': {
          'Email': ['Email không hợp lệ'],
          'Password': <String>[],
        },
      }),
    );
    expect(e.fieldError('email'), 'Email không hợp lệ');
    expect(e.fieldError('password'), isNull);
    expect(e.fieldError('fullName'), isNull);
  });

  test('body không phải JSON vẫn cho status', () {
    final e = AppException.fromResponse(
      _response('<html>Bad gateway</html>', status: 502),
    );
    expect(e.status, 502);
    expect(e.code, isNull);
  });

  test('DioException không có response (timeout/mất mạng) => status 0', () {
    final e = AppException.from(
      DioException(
        requestOptions: RequestOptions(path: '/x'),
        type: DioExceptionType.connectionTimeout,
      ),
    );
    expect(e.isNetworkError, isTrue);
  });

  test('DioException có response => đọc theo response', () {
    final e = AppException.from(
      DioException(
        requestOptions: RequestOptions(path: '/x'),
        response: _response({'code': 'x.y'}, status: 409),
      ),
    );
    expect(e.status, 409);
    expect(e.code, 'x.y');
  });

  test('lỗi lạ được bọc, AppException đi qua nguyên vẹn', () {
    expect(AppException.from(StateError('boom')).status, -1);
    const original = AppException(status: 403);
    expect(identical(AppException.from(original), original), isTrue);
  });

  group('Retry-After', () {
    test('số giây', () {
      expect(AppException.parseRetryAfter('7'), const Duration(seconds: 7));
    });

    test('ngày HTTP', () {
      final now = DateTime.utc(2026, 11, 8, 10);
      expect(
        AppException.parseRetryAfter('Sun, 08 Nov 2026 10:00:30 GMT', now: now),
        const Duration(seconds: 30),
      );
    });

    test('không hợp lệ => null', () {
      expect(AppException.parseRetryAfter('abc'), isNull);
      expect(AppException.parseRetryAfter(null), isNull);
    });

    test('đọc từ header của response', () {
      final e = AppException.fromResponse(
        _response(
          null,
          status: 429,
          headers: {
            'retry-after': ['3'],
          },
        ),
      );
      expect(e.retryAfter, const Duration(seconds: 3));
    });
  });
}
