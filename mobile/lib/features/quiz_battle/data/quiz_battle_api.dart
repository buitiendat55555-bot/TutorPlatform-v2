import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/quiz_battle/data/dto/quiz_battle_dtos.dart';
import 'package:tutorplatform/features/quiz_battle/domain/quiz_battle_repository.dart';

part 'quiz_battle_api.g.dart';

/// `/api/quiz-battle/*`.
class QuizBattleApi implements QuizBattleRepository {
  const new(this._dio);

  final Dio _dio;

  Future<T> _call<T>(
    Future<Response<Object?>> Function() call,
    T Function(Object? data) parse,
  ) async {
    try {
      return parse((await call()).data);
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  static Map<String, Object?> _map(Object? data) =>
      (data! as Map).cast<String, Object?>();

  @override
  Future<List<QuizBattleSubject>> subjects() => _call(
    () => _dio.get<Object?>('/api/quiz-battle/subjects'),
    (data) => [
      for (final s in data! as List<Object?>)
        QuizBattleSubject.fromJson((s! as Map).cast<String, Object?>()),
    ],
  );

  @override
  Future<MatchTicket> create({String? subjectKey}) => _call(
    () => _dio.post<Object?>(
      '/api/quiz-battle/matches',
      data: {'subjectKey': subjectKey},
    ),
    (data) => MatchTicket.fromJson(_map(data)),
  );

  @override
  Future<MatchTicket> join(String code) => _call(
    () => _dio.post<Object?>(
      '/api/quiz-battle/matches/join',
      data: {'code': code},
    ),
    (data) => MatchTicket.fromJson(_map(data)),
  );

  @override
  Future<MatchTicket> quick({String? subjectKey}) => _call(
    () => _dio.post<Object?>(
      '/api/quiz-battle/matches/quick',
      data: {'subjectKey': subjectKey},
    ),
    (data) => MatchTicket.fromJson(_map(data)),
  );

  @override
  Future<PagedResult<MyMatch>> mine({
    required int page,
    required int pageSize,
  }) => _call(
    () => _dio.get<Object?>(
      '/api/quiz-battle/matches/mine',
      queryParameters: {'page': page, 'pageSize': pageSize},
    ),
    (data) => PagedResult.fromJson(data, MyMatch.fromJson),
  );

  @override
  Future<PagedResult<LeaderboardEntry>> leaderboard({
    required String period,
    required int page,
    required int pageSize,
  }) => _call(
    () => _dio.get<Object?>(
      '/api/quiz-battle/leaderboard',
      queryParameters: {'period': period, 'page': page, 'pageSize': pageSize},
    ),
    (data) => PagedResult.fromJson(data, LeaderboardEntry.fromJson),
  );
}

@Riverpod(keepAlive: true)
QuizBattleRepository quizBattleRepository(Ref ref) =>
    QuizBattleApi(ref.watch(apiDioProvider));
