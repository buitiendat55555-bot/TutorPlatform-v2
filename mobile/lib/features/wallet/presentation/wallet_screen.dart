import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/paged_list_view.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_bell.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_transaction.dart';
import 'package:tutorplatform/features/wallet/data/wallet_api.dart';
import 'package:tutorplatform/features/wallet/presentation/wallet_controllers.dart';
import 'package:tutorplatform/features/wallet/presentation/widgets/balance_card.dart';
import 'package:tutorplatform/features/wallet/presentation/widgets/transaction_tile.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Phần tử của danh sách cuộn: thẻ số dư, trạng thái của lịch sử, hoặc giao
/// dịch. Gộp vào một danh sách để cuộn mượt và dùng chung cuộn vô hạn.
sealed class _Entry {
  const new();
}

class _BalanceEntry extends _Entry {
  const new();
}

class _TitleEntry extends _Entry {
  const new();
}

class _SkeletonEntry extends _Entry {
  const new();
}

class _EmptyEntry extends _Entry {
  const new();
}

class _ErrorEntry extends _Entry {
  const new(this.error);

  final Object error;
}

class _TxEntry extends _Entry {
  const new(this.tx);

  final WalletTransaction tx;
}

/// `/vi`: ba số dư (dùng được / đang giữ / chờ rút) và lịch sử giao dịch phân
/// trang. Rút tiền của gia sư nằm ở Task 9.
class WalletScreen extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final balance = ref.watch(walletBalanceProvider);
    final txs = ref.watch(walletTransactionsProvider);
    final auth = ref.watch(authControllerProvider);
    final isTutor =
        auth is AuthAuthenticated && auth.activeRole == AppRole.tutor;

    Future<void> refresh() async {
      ref.invalidate(walletBalanceProvider);
      await ref.read(walletTransactionsProvider.notifier).refresh();
    }

    final entries = <_Entry>[
      const _BalanceEntry(),
      const _TitleEntry(),
      ...txs.when(
        loading: () => const [_SkeletonEntry()],
        error: (e, _) => [_ErrorEntry(e)],
        data: (d) => d.items.isEmpty
            ? const [_EmptyEntry()]
            : [for (final t in d.items) _TxEntry(t)],
      ),
    ];
    final data = txs.value;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.walletTitle),
        actions: const [NotificationBell()],
      ),
      body: SafeArea(
        child: PagedListView<_Entry>(
          items: entries,
          hasMore: data?.hasMore ?? false,
          onLoadMore: () =>
              ref.read(walletTransactionsProvider.notifier).loadMore(),
          onRefresh: refresh,
          separator: const SizedBox.shrink(),
          footer: data?.loadMoreError == null
              ? null
              : Column(
                  children: [
                    Text(l10n.walletLoadMoreFailed),
                    TextButton(
                      onPressed: () => ref
                          .read(walletTransactionsProvider.notifier)
                          .loadMore(),
                      child: Text(l10n.commonRetry),
                    ),
                  ],
                ),
          itemBuilder: (context, entry) => switch (entry) {
            _BalanceEntry() => Padding(
              padding: const EdgeInsets.only(bottom: AppSpacing.xl),
              child: balance.when(
                loading: () => const Skeleton(height: 176),
                error: (e, _) => ErrorState(
                  error: e,
                  onRetry: () => ref.invalidate(walletBalanceProvider),
                ),
                data: (w) => Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    BalanceCard(wallet: w),
                    if (isTutor) ...[
                      const SizedBox(height: AppSpacing.md),
                      OutlinedButton.icon(
                        onPressed: () => context.push(AppRoutes.withdrawals),
                        icon: const Icon(AppIcons.bank, size: 20),
                        label: Text(l10n.walletWithdraw),
                      ),
                    ],
                  ],
                ),
              ),
            ),
            _TitleEntry() => Padding(
              padding: const EdgeInsets.only(bottom: AppSpacing.xs),
              child: Text(
                l10n.walletTransactionsTitle,
                style: Theme.of(context).textTheme.titleMedium,
              ),
            ),
            _SkeletonEntry() => const Column(
              children: [
                Skeleton(height: 96),
                SizedBox(height: AppSpacing.md),
                Skeleton(height: 96),
                SizedBox(height: AppSpacing.md),
                Skeleton(height: 96),
              ],
            ),
            _EmptyEntry() => Padding(
              padding: const EdgeInsets.symmetric(vertical: AppSpacing.xl),
              child: EmptyState(
                icon: AppIcons.wallet,
                title: l10n.walletEmptyTitle,
                message: l10n.walletEmptyBody,
              ),
            ),
            _ErrorEntry(:final error) => ErrorState(
              error: error,
              onRetry: () => ref.invalidate(walletTransactionsProvider),
            ),
            _TxEntry(:final tx) => DecoratedBox(
              decoration: BoxDecoration(
                border: Border(
                  bottom: BorderSide(
                    color: Theme.of(context).colorScheme.outline,
                  ),
                ),
              ),
              child: TransactionTile(transaction: tx),
            ),
          },
        ),
      ),
    );
  }
}
