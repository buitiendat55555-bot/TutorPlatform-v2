import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/network/token_refresher.dart';
import 'package:tutorplatform/features/auth/data/dto/auth_response.dart';

import '../../support/fake_http.dart';
import '../../support/fake_token_store.dart';

void main() {
  late FakeTokenStore store;
  late FakeAdapter adapter;
  late TokenRefresher refresher;
  late DateTime now;
  var rejected = 0;
  final refreshed = <AuthResponse>[];

  TokenRefresher build(FutureOr<ResponseBody> Function(RequestOptions) h) {
    adapter = FakeAdapter(h);
    final dio = Dio(BaseOptions(baseUrl: 'http://api.test'))
      ..httpClientAdapter = adapter;
    return TokenRefresher(dio: dio, store: store, clock: () => now)
      ..onRejected = () {
        rejected++;
      }
      ..onRefreshed = refreshed.add;
  }

  setUp(() {
    store = FakeTokenStore(refreshToken: 'rt-old');
    now = DateTime.utc(2026, 11, 8, 10);
    rejected = 0;
    refreshed.clear();
  });

  test('hai lần refresh đồng thời chỉ gọi server đúng 1 lần', () async {
    final gate = Completer<void>();
    refresher = build((o) async {
      await gate.future;
      return jsonBody(authJson(access: 'a2', refresh: 'rt-new', now: now));
    });

    final a = refresher.refresh();
    final b = refresher.refresh();
    gate.complete();

    expect(await a, 'a2');
    expect(await b, 'a2');
    expect(adapter.count('/api/auth/refresh'), 1);
    expect(store.refreshToken, 'rt-new');
    expect(refreshed, hasLength(1));
  });

  test('gửi refresh token trong body', () async {
    refresher = build((o) => jsonBody(authJson(now: now)));
    await refresher.refresh();
    expect(adapter.requests.single.data, {'refreshToken': 'rt-old'});
  });

  test('bị từ chối 401 => xoá token, gọi onRejected, trả null', () async {
    refresher = build(
      (o) => problemBody(401, code: 'auth.invalid_refresh_token'),
    );

    expect(await refresher.refresh(), isNull);
    expect(store.refreshToken, isNull);
    expect(rejected, 1);
    expect(refresher.accessToken, isNull);
  });

  test('lỗi mạng => ném AppException status 0 và GIỮ refresh token', () async {
    refresher = build((o) => throw connectionError(o));

    await expectLater(
      refresher.refresh(),
      throwsA(isA<AppException>().having((e) => e.status, 'status', 0)),
    );
    expect(store.refreshToken, 'rt-old');
    expect(rejected, 0);
  });

  test('lỗi 500 => giữ token, không đăng xuất', () async {
    refresher = build((o) => problemBody(500));
    await expectLater(refresher.refresh(), throwsA(isA<AppException>()));
    expect(store.refreshToken, 'rt-old');
    expect(rejected, 0);
  });

  test('thất bại xong thì lần refresh sau được thử lại (không kẹt)', () async {
    var fail = true;
    refresher = build(
      (o) => fail ? problemBody(503) : jsonBody(authJson(now: now)),
    );
    await expectLater(refresher.refresh(), throwsA(isA<AppException>()));
    fail = false;
    expect(await refresher.refresh(), 'access-1');
  });

  test('không có refresh token => null, không gọi server', () async {
    store.refreshToken = null;
    refresher = build((o) => jsonBody(authJson(now: now)));
    expect(await refresher.validAccessToken(), isNull);
    expect(adapter.requests, isEmpty);
  });

  group('refresh chủ động', () {
    test('token còn > 60s thì dùng luôn', () async {
      refresher = build((o) => jsonBody(authJson(now: now)));
      await refresher.setSession(
        AuthResponse.fromJson(authJson(access: 'cur', now: now)),
      );
      expect(await refresher.validAccessToken(), 'cur');
      expect(adapter.requests, isEmpty);
    });

    test('token còn < 60s thì refresh trước khi dùng', () async {
      refresher = build((o) => jsonBody(authJson(access: 'fresh', now: now)));
      await refresher.setSession(
        AuthResponse.fromJson(
          authJson(
            access: 'cur',
            now: now,
            expiresIn: const Duration(seconds: 30),
          ),
        ),
      );
      expect(await refresher.validAccessToken(), 'fresh');
      expect(adapter.count('/api/auth/refresh'), 1);
    });
  });

  test(
    'refreshIfStale: token đã được request khác làm mới thì dùng lại',
    () async {
      refresher = build((o) => jsonBody(authJson(access: 'fresh', now: now)));
      await refresher.setSession(
        AuthResponse.fromJson(authJson(access: 'fresh', now: now)),
      );
      expect(await refresher.refreshIfStale('stale'), 'fresh');
      expect(adapter.requests, isEmpty);
    },
  );
}
