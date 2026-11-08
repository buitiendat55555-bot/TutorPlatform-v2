import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/token_store.dart';
import 'package:tutorplatform/core/config/env.dart';
import 'package:tutorplatform/core/network/auth_interceptor.dart';
import 'package:tutorplatform/core/network/token_refresher.dart';

part 'api_client.g.dart';

BaseOptions _baseOptions() => BaseOptions(
  baseUrl: apiBaseUrl,
  connectTimeout: const Duration(seconds: 10),
  receiveTimeout: const Duration(seconds: 30),
  headers: const {'Accept': 'application/json'},
);

@Riverpod(keepAlive: true)
TokenStore tokenStore(Ref ref) => SecureTokenStore();

/// `Dio` riêng không interceptor, chỉ để gọi `/api/auth/refresh` (tránh đệ
/// quy). Tách thành provider để test thay bằng adapter giả.
@Riverpod(keepAlive: true)
Dio refreshDio(Ref ref) => Dio(_baseOptions());

/// Refresher dùng chung; callback nối vào [AuthController] một cách lười để
/// tránh phụ thuộc vòng khi khởi tạo.
@Riverpod(keepAlive: true)
TokenRefresher tokenRefresher(Ref ref) {
  return TokenRefresher(
      dio: ref.watch(refreshDioProvider),
      store: ref.watch(tokenStoreProvider),
    )
    ..onRefreshed = (auth) {
      return ref.read(authControllerProvider.notifier).onSessionRefreshed(auth);
    }
    ..onRejected = () {
      ref.read(authControllerProvider.notifier).onRefreshRejected();
    };
}

/// Log chỉ dòng yêu cầu/trạng thái; `extra` (chứa token đã gửi) và header/body
/// không bao giờ được ghi.
@visibleForTesting
LogInterceptor apiLogInterceptor(void Function(Object) logPrint) =>
    LogInterceptor(
      request: false,
      requestHeader: false,
      responseHeader: false,
      logPrint: logPrint,
    );

/// `Dio` duy nhất cho API (ngoài `TokenRefresher`).
@Riverpod(keepAlive: true)
Dio apiDio(Ref ref) {
  final dio = Dio(_baseOptions());
  dio.interceptors.add(
    AuthInterceptor(dio: dio, refresher: ref.watch(tokenRefresherProvider)),
  );
  if (kDebugMode) {
    // Không log header/body: tránh lộ token (kể cả /api/auth/*). Chỉ ghi dòng
    // yêu cầu và trạng thái.
    dio.interceptors.add(apiLogInterceptor((o) => debugPrint('[api] $o')));
  }
  return dio;
}
