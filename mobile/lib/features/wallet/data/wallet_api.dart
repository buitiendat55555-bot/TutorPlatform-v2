import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_balance.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_transaction.dart';
import 'package:tutorplatform/features/wallet/domain/wallet_repository.dart';

part 'wallet_api.g.dart';

/// `GET /api/wallet`, `GET /api/wallet/transactions`.
class WalletApi implements WalletRepository {
  new(this._dio);

  final Dio _dio;

  Future<T> _get<T>(
    String path,
    T Function(Object? data) parse, {
    Map<String, Object?>? query,
  }) async {
    try {
      final response = await _dio.get<Object?>(path, queryParameters: query);
      return parse(response.data);
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<WalletBalance> balance() => _get(
    '/api/wallet',
    (data) => WalletBalance.fromJson((data! as Map).cast<String, Object?>()),
  );

  @override
  Future<PagedResult<WalletTransaction>> transactions({
    required int page,
    required int pageSize,
  }) => _get(
    '/api/wallet/transactions',
    (data) => PagedResult.fromJson(data, WalletTransaction.fromJson),
    query: {'page': page, 'pageSize': pageSize},
  );
}

@Riverpod(keepAlive: true)
WalletRepository walletRepository(Ref ref) =>
    WalletApi(ref.watch(apiDioProvider));

/// Số dư ví; `ref.invalidate(walletBalanceProvider)` sau mọi thao tác tiền.
@riverpod
Future<WalletBalance> walletBalance(Ref ref) {
  ref.watch(currentUserIdProvider); // dữ liệu theo người dùng
  return ref.watch(walletRepositoryProvider).balance();
}
