import 'dart:async';

import 'package:dio/dio.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/network/token_refresher.dart';

/// Gắn Bearer, làm mới chủ động và thử lại đúng một lần khi gặp 401.
class AuthInterceptor extends Interceptor {
  new({required this._dio, required this._refresher});

  /// `extra[skipAuthKey] = true`: endpoint công khai (đăng nhập, đăng ký...),
  /// không gắn Bearer và không refresh khi 401.
  static const skipAuthKey = 'skipAuth';
  static const _retriedKey = 'retried';
  static const _sentTokenKey = 'sentToken';

  final Dio _dio;
  final TokenRefresher _refresher;

  /// Cấu hình request công khai.
  static Options publicOptions() =>
      Options(extra: <String, Object?>{skipAuthKey: true});

  @override
  Future<void> onRequest(
    RequestOptions options,
    RequestInterceptorHandler handler,
  ) async {
    if (options.extra[skipAuthKey] == true) return handler.next(options);
    String? token;
    try {
      token = await _refresher.validAccessToken();
    } on AppException {
      // Refresh lỗi tạm thời: vẫn gửi với token hiện có, 401 sẽ xử lý sau.
      token = _refresher.accessToken;
    }
    if (token != null) {
      options.headers['Authorization'] = 'Bearer $token';
      options.extra[_sentTokenKey] = token;
    }
    handler.next(options);
  }

  @override
  Future<void> onError(
    DioException err,
    ErrorInterceptorHandler handler,
  ) async {
    final options = err.requestOptions;
    final unauthorized = err.response?.statusCode == 401;
    final sentToken = options.extra[_sentTokenKey] as String?;
    if (!unauthorized ||
        options.extra[skipAuthKey] == true ||
        options.extra[_retriedKey] == true ||
        sentToken == null) {
      return handler.next(err);
    }
    try {
      final fresh = await _refresher.refreshIfStale(sentToken);
      if (fresh == null) return handler.next(err);
      options.extra[_retriedKey] = true;
      options.extra[_sentTokenKey] = fresh;
      options.headers['Authorization'] = 'Bearer $fresh';
      final body = options.data;
      // FormData chỉ finalize được một lần: dựng bản sao cho lần gửi lại.
      if (body is FormData && body.isFinalized) options.data = body.clone();
      final response = await _dio.fetch<Object?>(options);
      handler.resolve(response);
    } on DioException catch (e) {
      handler.next(e);
    } on AppException {
      handler.next(err);
    } on Object {
      // Mọi lỗi khác ở nhánh gửi lại (vd. StateError) cũng phải kết thúc request.
      handler.next(err);
    }
  }
}
