import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_transaction.dart';
import 'package:tutorplatform/features/wallet/data/wallet_api.dart';

const int walletPageSize = 20;

/// Lịch sử giao dịch ví, cuộn tới cuối thì nối trang sau.
class WalletTransactionsController extends PagedNotifier<WalletTransaction> {
  @override
  Object? keyOf(WalletTransaction item) => item.id;

  @override
  Future<PagedResult<WalletTransaction>> fetch(int page) => ref
      .read(walletRepositoryProvider)
      .transactions(page: page, pageSize: walletPageSize);
}

final AsyncNotifierProvider<
  WalletTransactionsController,
  PagedState<WalletTransaction>
>
walletTransactionsProvider =
    AsyncNotifierProvider.autoDispose<
      WalletTransactionsController,
      PagedState<WalletTransaction>
    >(WalletTransactionsController.new);

/// Làm mới số dư + lịch sử ví (sau huỷ có hoàn tiền, sự kiện `Payout*`...).
class WalletRefresher {
  const new(this._ref);

  final Ref _ref;

  void call() => _ref
    ..invalidate(walletBalanceProvider)
    ..invalidate(walletTransactionsProvider);
}

final walletRefresherProvider = Provider<WalletRefresher>(WalletRefresher.new);
