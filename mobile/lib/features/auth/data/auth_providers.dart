import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/features/auth/data/auth_api.dart';
import 'package:tutorplatform/features/auth/domain/auth_repository.dart';

part 'auth_providers.g.dart';

@Riverpod(keepAlive: true)
AuthRepository authRepository(Ref ref) => AuthApi(ref.watch(apiDioProvider));
