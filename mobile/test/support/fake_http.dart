import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';

/// Adapter giả cho Dio: ghi lại request và trả lời bằng [handler].
class FakeAdapter implements HttpClientAdapter {
  new(this.handler);

  final FutureOr<ResponseBody> Function(RequestOptions options) handler;
  final List<RequestOptions> requests = [];

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    requests.add(options);
    return await handler(options);
  }

  @override
  void close({bool force = false}) {}

  int count(String path) => requests.where((r) => r.path == path).length;
}

ResponseBody jsonBody(
  Object? data, {
  int status = 200,
  Map<String, List<String>> headers = const {},
}) => ResponseBody.fromString(
  jsonEncode(data),
  status,
  headers: {
    Headers.contentTypeHeader: [Headers.jsonContentType],
    ...headers,
  },
);

ResponseBody problemBody(
  int status, {
  String? code,
  String? title,
  Map<String, List<String>>? errors,
}) => jsonBody({
  'title': ?title,
  'status': status,
  'code': ?code,
  'errors': ?errors,
}, status: status);

/// JSON `AuthResponse` như backend trả.
Map<String, Object?> authJson({
  String access = 'access-1',
  String refresh = 'refresh-1',
  Duration expiresIn = const Duration(minutes: 15),
  DateTime? now,
  List<String> roles = const ['Student'],
  String fullName = 'Nguyễn Minh Anh',
  String email = 'minh@vidu.vn',
}) {
  final base = (now ?? DateTime.now()).toUtc();
  return {
    'accessToken': access,
    'accessTokenExpiresAt': base.add(expiresIn).toIso8601String(),
    'refreshToken': refresh,
    'refreshTokenExpiresAt': base
        .add(const Duration(days: 30))
        .toIso8601String(),
    'user': {
      'id': '11111111-1111-1111-1111-111111111111',
      'email': email,
      'fullName': fullName,
      'roles': roles,
    },
  };
}

DioException connectionError(RequestOptions options) => DioException(
  requestOptions: options,
  type: DioExceptionType.connectionError,
  error: 'offline',
);
