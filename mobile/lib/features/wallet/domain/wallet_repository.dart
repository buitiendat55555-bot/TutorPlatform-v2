import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_balance.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_transaction.dart';

abstract class WalletRepository {
  Future<WalletBalance> balance();

  /// Lịch sử bút toán, mới nhất trước.
  Future<PagedResult<WalletTransaction>> transactions({
    required int page,
    required int pageSize,
  });
}
