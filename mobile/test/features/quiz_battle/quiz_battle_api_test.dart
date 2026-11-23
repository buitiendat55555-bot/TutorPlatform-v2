import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/quiz_battle/data/quiz_battle_api.dart';

import '../../support/battle_harness.dart';
import '../../support/fake_http.dart';

QuizBattleApi _api(FakeAdapter adapter) => QuizBattleApi(
  Dio(BaseOptions(baseUrl: 'http://api.test'))..httpClientAdapter = adapter,
);

void main() {
  group('QuizBattleApi: yêu cầu gửi đi', () {
    test('create/quick gửi subjectKey null khi trộn mọi môn', () async {
      final adapter = FakeAdapter((_) => jsonBody(ticketJson()));
      final api = _api(adapter);
      await api.create();
      await api.quick(subjectKey: 'toan');
      expect(adapter.requests[0].path, '/api/quiz-battle/matches');
      expect(adapter.requests[0].data, {'subjectKey': null});
      expect(adapter.requests[1].path, '/api/quiz-battle/matches/quick');
      expect(adapter.requests[1].data, {'subjectKey': 'toan'});
    });

    test('join gửi đúng mã; mine/leaderboard gửi tham số phân trang', () async {
      final adapter = FakeAdapter((o) {
        if (o.path.endsWith('/join')) return jsonBody(ticketJson());
        return jsonBody({
          'items': <Object?>[],
          'page': 2,
          'pageSize': 5,
          'totalCount': 0,
        });
      });
      final api = _api(adapter);
      await api.join('K7M2QX');
      final mine = await api.mine(page: 2, pageSize: 5);
      await api.leaderboard(period: 'week', page: 1, pageSize: 20);
      expect(adapter.requests[0].data, {'code': 'K7M2QX'});
      expect(adapter.requests[1].queryParameters, {'page': 2, 'pageSize': 5});
      expect(adapter.requests[2].queryParameters, {
        'period': 'week',
        'page': 1,
        'pageSize': 20,
      });
      expect(mine.items, isEmpty);
      expect(mine.hasMore, isFalse);
    });
  });

  group('QuizBattleApi: lỗi', () {
    test('429 too_many_open_matches giữ status và code', () async {
      final api = _api(
        FakeAdapter(
          (_) => problemBody(429, code: 'quiz_battle.too_many_open_matches'),
        ),
      );
      await expectLater(
        api.create(),
        throwsA(
          isA<AppException>()
              .having((e) => e.status, 'status', 429)
              .having(
                (e) => e.code,
                'code',
                'quiz_battle.too_many_open_matches',
              ),
        ),
      );
    });

    test(
      '403 (gia sư) và mất mạng ở subjects đều thành AppException',
      () async {
        await expectLater(
          _api(FakeAdapter((_) => problemBody(403))).subjects(),
          throwsA(isA<AppException>().having((e) => e.status, 's', 403)),
        );
        await expectLater(
          _api(FakeAdapter((o) => throw connectionError(o))).subjects(),
          throwsA(
            isA<AppException>().having((e) => e.isNetworkError, 'n', true),
          ),
        );
      },
    );

    test('mine: 401 => AppException 401', () async {
      await expectLater(
        _api(FakeAdapter((_) => problemBody(401))).mine(page: 1, pageSize: 10),
        throwsA(isA<AppException>().having((e) => e.status, 's', 401)),
      );
    });
  });
}
