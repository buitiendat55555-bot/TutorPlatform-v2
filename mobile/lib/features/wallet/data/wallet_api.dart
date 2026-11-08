import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_balance.dart';
import 'package:tutorplatform/features/wallet/domain/wallet_repository.dart';

part 'wallet_api.g.dart';

/// `GET /api/wallet`. Danh sách giao dịch thêm ở màn Ví (Task 6).
class WalletApi implements WalletRepository {
  new(this._dio);

  final Dio _dio;

  @override
  Future<WalletBalance> balance() async {
    try {
      final response = await _dio.get<Object?>('/api/wallet');
      return WalletBalance.fromJson(
        (response.data! as Map).cast<String, Object?>(),
      );
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }
}

@Riverpod(keepAlive: true)
WalletRepository walletRepository(Ref ref) =>
    WalletApi(ref.watch(apiDioProvider));

/// Số dư ví; `ref.invalidate(walletBalanceProvider)` sau mọi thao tác tiền.
@riverpod
Future<WalletBalance> walletBalance(Ref ref) =>
    ref.watch(walletRepositoryProvider).balance();
