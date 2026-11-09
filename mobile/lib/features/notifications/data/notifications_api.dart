import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/domain/notifications_repository.dart';

part 'notifications_api.g.dart';

/// `/api/notifications*`.
class NotificationsApi implements NotificationsRepository {
  new(this._dio);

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

  static int _count(Object? data) => ((data! as Map)['count']! as num).toInt();

  @override
  Future<PagedResult<NotificationDto>> list({
    required int page,
    required int pageSize,
  }) => _call(
    () => _dio.get<Object?>(
      '/api/notifications',
      queryParameters: {'page': page, 'pageSize': pageSize},
    ),
    (data) => PagedResult.fromJson(data, NotificationDto.fromJson),
  );

  @override
  Future<int> unreadCount() =>
      _call(() => _dio.get<Object?>('/api/notifications/unread-count'), _count);

  @override
  Future<void> markRead(String id) =>
      _call(() => _dio.post<Object?>('/api/notifications/$id/read'), (_) {});

  @override
  Future<int> markAllRead() =>
      _call(() => _dio.post<Object?>('/api/notifications/read-all'), _count);
}

@Riverpod(keepAlive: true)
NotificationsRepository notificationsRepository(Ref ref) =>
    NotificationsApi(ref.watch(apiDioProvider));
