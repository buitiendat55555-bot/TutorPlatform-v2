import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/network/auth_interceptor.dart';
import 'package:tutorplatform/core/network/token_refresher.dart';
import 'package:tutorplatform/features/auth/data/dto/auth_response.dart';

import '../../support/fake_http.dart';
import '../../support/fake_token_store.dart';

void main() {
  late FakeTokenStore store;
  late FakeAdapter refreshAdapter;
  late FakeAdapter apiAdapter;
  late TokenRefresher refresher;
  late Dio dio;
  var rejected = 0;

  /// [validTokens]: access token mà API chấp nhận.
  void build({required Set<String> validTokens}) {
    refreshAdapter = FakeAdapter(
      (o) => jsonBody(authJson(access: 'new', refresh: 'rt-new')),
    );
    final refreshDio = Dio(BaseOptions(baseUrl: 'http://api.test'))
      ..httpClientAdapter = refreshAdapter;
    refresher = TokenRefresher(dio: refreshDio, store: store)
      ..onRejected = () => rejected++;

    apiAdapter = FakeAdapter((o) {
      final auth = o.headers['Authorization'] as String?;
      final token = auth?.replaceFirst('Bearer ', '');
      if (o.path == '/api/auth/login') {
        return problemBody(401, code: 'auth.invalid_credentials');
      }
      if (token != null && validTokens.contains(token)) {
        return jsonBody({'ok': true});
      }
      return problemBody(401);
    });
    dio = Dio(BaseOptions(baseUrl: 'http://api.test'))
      ..httpClientAdapter = apiAdapter;
    dio.interceptors.add(AuthInterceptor(dio: dio, refresher: refresher));
  }

  setUp(() {
    store = FakeTokenStore(refreshToken: 'rt-old');
    rejected = 0;
  });

  Future<void> signInWith(String access) => refresher.setSession(
    AuthResponse.fromJson(authJson(access: access, refresh: 'rt-old')),
  );

  test('gắn Bearer của access token hiện tại', () async {
    build(validTokens: {'old'});
    await signInWith('old');

    await dio.get<Object?>('/api/users/me');

    expect(apiAdapter.requests.single.headers['Authorization'], 'Bearer old');
    expect(refreshAdapter.requests, isEmpty);
  });

  test('401 => refresh rồi gửi lại ĐÚNG MỘT lần với token mới', () async {
    build(validTokens: {'new'});
    await signInWith('old');

    final response = await dio.get<Object?>('/api/users/me');

    expect(response.statusCode, 200);
    expect(apiAdapter.requests, hasLength(2));
    expect(apiAdapter.requests.last.headers['Authorization'], 'Bearer new');
    expect(refreshAdapter.count('/api/auth/refresh'), 1);
  });

  test('gửi lại vẫn 401 thì dừng, không lặp vô hạn', () async {
    build(validTokens: <String>{});
    await signInWith('old');

    await expectLater(
      dio.get<Object?>('/api/users/me'),
      throwsA(
        isA<DioException>().having(
          (e) => e.response?.statusCode,
          'status',
          401,
        ),
      ),
    );
    expect(apiAdapter.requests, hasLength(2));
    expect(refreshAdapter.count('/api/auth/refresh'), 1);
  });

  test('nhiều request cùng 401 chỉ refresh một lần', () async {
    build(validTokens: {'new'});
    await signInWith('old');

    final results = await Future.wait([
      dio.get<Object?>('/api/a'),
      dio.get<Object?>('/api/b'),
      dio.get<Object?>('/api/c'),
    ]);

    expect(results.map((r) => r.statusCode), everyElement(200));
    expect(refreshAdapter.count('/api/auth/refresh'), 1);
  });

  test(
    'endpoint công khai không gắn Bearer và 401 không kích hoạt refresh',
    () async {
      build(validTokens: {'old'});
      await signInWith('old');

      await expectLater(
        dio.post<Object?>(
          '/api/auth/login',
          options: AuthInterceptor.publicOptions(),
        ),
        throwsA(isA<DioException>()),
      );

      expect(apiAdapter.requests.single.headers['Authorization'], isNull);
      expect(refreshAdapter.requests, isEmpty);
    },
  );

  test(
    'refresh bị từ chối => báo onRejected và lỗi 401 trả về nguyên vẹn',
    () async {
      build(validTokens: {'new'});
      refreshAdapter = FakeAdapter((o) => problemBody(401));
      refresher = TokenRefresher(
        dio: Dio(BaseOptions(baseUrl: 'http://api.test'))
          ..httpClientAdapter = refreshAdapter,
        store: store,
      )..onRejected = () => rejected++;
      dio.interceptors
        ..clear()
        ..add(AuthInterceptor(dio: dio, refresher: refresher));
      await signInWith('old');

      await expectLater(
        dio.get<Object?>('/api/users/me'),
        throwsA(isA<DioException>()),
      );
      expect(rejected, 1);
      expect(store.refreshToken, isNull);
    },
  );

  test(
    '401 với FormData đã finalize => dựng bản sao và gửi lại được',
    () async {
      build(validTokens: {'new'});
      await signInWith('old');
      final uploads = FakeAdapter((o) async {
        // Dio tự finalize FormData trước mỗi lần gửi (lần 2 ném nếu dùng lại).
        final token = (o.headers['Authorization'] as String?)?.substring(7);
        return token == 'new' ? jsonBody({'ok': true}) : problemBody(401);
      });
      dio.httpClientAdapter = uploads;

      final response = await dio.post<Object?>(
        '/api/upload',
        data: FormData.fromMap({
          'file': MultipartFile.fromBytes([1, 2, 3], filename: 'a.png'),
        }),
      );

      expect(response.statusCode, 200);
      expect(uploads.requests, hasLength(2));
    },
  );
}
