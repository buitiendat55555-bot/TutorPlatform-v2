import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/tutor_home/data/dto/withdrawal.dart';
import 'package:tutorplatform/features/tutor_home/data/tutor_api.dart';
import 'package:tutorplatform/features/wallet/presentation/wallet_controllers.dart';

const int withdrawalsPageSize = 10;

class WithdrawalsController extends PagedNotifier<Withdrawal> {
  @override
  Object? keyOf(Withdrawal item) => item.id;

  @override
  Future<PagedResult<Withdrawal>> fetch(int page) => ref
      .read(tutorRepositoryProvider)
      .withdrawals(page: page, pageSize: withdrawalsPageSize);
}

final AsyncNotifierProvider<WithdrawalsController, PagedState<Withdrawal>>
withdrawalsProvider =
    AsyncNotifierProvider.autoDispose<
      WithdrawalsController,
      PagedState<Withdrawal>
    >(WithdrawalsController.new);

/// Rút / huỷ rút đổi cả số dư (Available và WithdrawalHold) nên làm mới ví.
class WithdrawalActions {
  const new(this._ref);

  final Ref _ref;

  void _changed() {
    _ref.invalidate(withdrawalsProvider);
    _ref.read(walletRefresherProvider)();
  }

  Future<Withdrawal> create({
    required int amount,
    required String bankName,
    required String bankAccount,
    required String accountHolder,
  }) async {
    final w = await _ref
        .read(tutorRepositoryProvider)
        .createWithdrawal(
          amount: amount,
          bankName: bankName,
          bankAccount: bankAccount,
          accountHolder: accountHolder,
        );
    _changed();
    return w;
  }

  Future<void> cancel(String id) async {
    await _ref.read(tutorRepositoryProvider).cancelWithdrawal(id);
    _changed();
  }
}

final withdrawalActionsProvider = Provider<WithdrawalActions>(
  WithdrawalActions.new,
);
