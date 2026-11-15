import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/auth_interceptor.dart';
import 'package:tutorplatform/features/config/data/public_config.dart';

part 'config_providers.g.dart';

/// `GET /api/config` (công khai). Lỗi không ném ra ngoài: dùng
/// [PublicConfig.fallback] để app vẫn chạy khi offline.
@Riverpod(keepAlive: true)
Future<PublicConfig> publicConfig(Ref ref) async {
  try {
    final response = await ref
        .watch(apiDioProvider)
        .get<Object?>('/api/config', options: AuthInterceptor.publicOptions());
    return PublicConfig.fromJson(
      (response.data! as Map).cast<String, Object?>(),
    );
  } on Object {
    return PublicConfig.fallback;
  }
}

/// Cấu hình đồng bộ cho widget: chưa tải xong thì dùng giá trị mặc định.
@Riverpod(keepAlive: true)
PublicConfig policy(Ref ref) =>
    ref.watch(publicConfigProvider).value ?? PublicConfig.fallback;
