import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/core/widgets/paged_list_view.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/sheet_frame.dart';
import 'package:tutorplatform/features/tutor_home/data/dto/withdrawal.dart';
import 'package:tutorplatform/features/tutor_home/domain/tutor_rules.dart';
import 'package:tutorplatform/features/tutor_home/presentation/widgets/withdraw_sheet.dart';
import 'package:tutorplatform/features/tutor_home/presentation/withdrawals_controllers.dart';
import 'package:tutorplatform/features/wallet/data/wallet_api.dart';
import 'package:tutorplatform/features/wallet/presentation/widgets/balance_card.dart';
import 'package:tutorplatform/l10n/l10n.dart';

extension WithdrawalLabels on AppStrings {
  String withdrawalStatusLabel(WithdrawalStatus s) => switch (s) {
    WithdrawalStatus.requested => wdStatusRequested,
    WithdrawalStatus.paid => wdStatusPaid,
    WithdrawalStatus.rejected => wdStatusRejected,
    WithdrawalStatus.cancelled => wdStatusCancelled,
    WithdrawalStatus.unknown => wdStatusUnknown,
  };
}

BadgeTone withdrawalTone(WithdrawalStatus s) => switch (s) {
  WithdrawalStatus.requested => BadgeTone.warning,
  WithdrawalStatus.paid => BadgeTone.success,
  WithdrawalStatus.rejected => BadgeTone.danger,
  _ => BadgeTone.neutral,
};

sealed class _Entry {
  const new();
}

class _HeaderEntry extends _Entry {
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

class _RowEntry extends _Entry {
  const new(this.w);

  final Withdrawal w;
}

/// `/vi/rut-tien` (gia sư): số dư, yêu cầu rút và lịch sử yêu cầu (số tài
/// khoản đã che từ server); huỷ yêu cầu đang chờ. Mỗi người một yêu cầu chờ.
class WithdrawalsScreen extends ConsumerWidget {
  const new({super.key});

  Future<void> _confirmCancel(
    BuildContext context,
    WidgetRef ref,
    Withdrawal w,
  ) async {
    final l10n = context.l10n;
    final messenger = ScaffoldMessenger.of(context);
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.wdCancelTitle),
        content: Text(l10n.wdCancelBody(formatVnd(w.amount))),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(false),
            child: Text(l10n.wdKeep),
          ),
          FilledButton(
            style: dangerButtonStyle(ctx),
            onPressed: () => Navigator.of(ctx).pop(true),
            child: Text(l10n.wdCancel),
          ),
        ],
      ),
    );
    if (ok != true) return;
    try {
      await ref.read(withdrawalActionsProvider).cancel(w.id);
      messenger.showSnackBar(SnackBar(content: Text(l10n.wdCancelled)));
    } on Object catch (e) {
      messenger.showSnackBar(SnackBar(content: Text(errorMessage(e))));
    }
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final wallet = ref.watch(walletBalanceProvider);
    final list = ref.watch(withdrawalsProvider);

    final available = wallet.value?.available ?? 0;
    final hasPending =
        list.value?.items.any((w) => w.status == WithdrawalStatus.requested) ??
        false;
    final tooLow = wallet.hasValue && available < minWithdrawal;
    final canRequest =
        wallet.hasValue && list.hasValue && !hasPending && !tooLow;

    Future<void> refresh() async {
      ref.invalidate(walletBalanceProvider);
      await ref.read(withdrawalsProvider.notifier).refresh();
    }

    final entries = <_Entry>[
      const _HeaderEntry(),
      ...list.when(
        loading: () => const [_SkeletonEntry()],
        error: (e, _) => [_ErrorEntry(e)],
        data: (d) => d.items.isEmpty
            ? const [_EmptyEntry()]
            : [for (final w in d.items) _RowEntry(w)],
      ),
    ];
    final data = list.value;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.wdTitle),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go(AppRoutes.wallet),
        ),
      ),
      body: SafeArea(
        child: PagedListView<_Entry>(
          items: entries,
          hasMore: data?.hasMore ?? false,
          onLoadMore: () => ref.read(withdrawalsProvider.notifier).loadMore(),
          onRefresh: refresh,
          footer: data?.loadMoreError == null
              ? null
              : TextButton(
                  onPressed: () =>
                      ref.read(withdrawalsProvider.notifier).loadMore(),
                  child: Text(l10n.commonRetry),
                ),
          itemBuilder: (context, entry) => switch (entry) {
            _HeaderEntry() => Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  l10n.wdDescription,
                  style: theme.textTheme.bodyMedium?.copyWith(
                    color: context.appColors.muted,
                  ),
                ),
                const SizedBox(height: AppSpacing.lg),
                wallet.when(
                  loading: () => const Skeleton(height: 176),
                  error: (e, _) => ErrorState(
                    error: e,
                    onRetry: () => ref.invalidate(walletBalanceProvider),
                  ),
                  data: (w) => BalanceCard(wallet: w),
                ),
                const SizedBox(height: AppSpacing.lg),
                FilledButton.icon(
                  style: FilledButton.styleFrom(
                    minimumSize: const Size.fromHeight(48),
                  ),
                  onPressed: canRequest
                      ? () => showWithdrawSheet(context, available: available)
                      : null,
                  icon: const Icon(AppIcons.bank, size: 20),
                  label: Text(l10n.wdRequest),
                ),
                if (hasPending) ...[
                  const SizedBox(height: AppSpacing.md),
                  _Note(l10n.wdPendingNote, warn: true),
                ] else if (tooLow) ...[
                  const SizedBox(height: AppSpacing.md),
                  _Note(l10n.wdNothing(formatVnd(minWithdrawal))),
                ],
                const SizedBox(height: AppSpacing.xl),
                Text(l10n.wdListTitle, style: theme.textTheme.titleMedium),
              ],
            ),
            _SkeletonEntry() => const Column(
              children: [
                Skeleton(height: 96),
                SizedBox(height: AppSpacing.md),
                Skeleton(height: 96),
              ],
            ),
            _EmptyEntry() => Padding(
              padding: const EdgeInsets.symmetric(vertical: AppSpacing.xl),
              child: EmptyState(
                icon: AppIcons.bank,
                title: l10n.wdEmptyTitle,
                message: l10n.wdEmptyBody,
              ),
            ),
            _ErrorEntry(:final error) => ErrorState(
              error: error,
              onRetry: () => ref.invalidate(withdrawalsProvider),
            ),
            _RowEntry(:final w) => _WithdrawalCard(
              w: w,
              onCancel: () => _confirmCancel(context, ref, w),
            ),
          },
        ),
      ),
    );
  }
}

class _Note extends StatelessWidget {
  const new(this.text, {this.warn = false});

  final String text;
  final bool warn;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return DecoratedBox(
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(AppRadius.card),
        border: Border.all(
          color: warn ? context.appColors.warning : theme.colorScheme.outline,
        ),
      ),
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.md),
        child: Text(text, style: theme.textTheme.bodyMedium),
      ),
    );
  }
}

class _WithdrawalCard extends StatelessWidget {
  const new({required this.w, required this.onCancel});

  final Withdrawal w;
  final VoidCallback onCancel;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = theme.textTheme.bodySmall?.copyWith(
      color: context.appColors.muted,
    );
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Wrap(
              spacing: AppSpacing.md,
              runSpacing: AppSpacing.sm,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                Money(
                  w.amount,
                  style: moneyDisplayStyle(theme.textTheme.titleLarge),
                ),
                StatusBadge(
                  label: l10n.withdrawalStatusLabel(w.status),
                  tone: withdrawalTone(w.status),
                ),
              ],
            ),
            const SizedBox(height: AppSpacing.xs),
            // Số tài khoản đã được server che; tên ngân hàng/chủ TK là chữ thuần.
            Text(
              l10n.wdToAccount(
                w.bankName,
                w.maskedBankAccount,
                w.accountHolder,
              ),
              style: theme.textTheme.bodyMedium,
            ),
            const SizedBox(height: AppSpacing.xs),
            Text(
              [
                l10n.wdCreatedAt(formatDateTime(w.createdAt)),
                if (w.processedAt != null)
                  l10n.wdProcessedAt(formatDateTime(w.processedAt!)),
              ].join(' · '),
              style: muted,
            ),
            if (w.payoutReference != null)
              Text(l10n.wdReference(w.payoutReference!), style: muted),
            if (w.rejectionReason != null && w.rejectionReason!.isNotEmpty)
              Padding(
                padding: const EdgeInsets.only(top: AppSpacing.xs),
                child: Text(
                  l10n.wdRejectedReason(w.rejectionReason!),
                  style: theme.textTheme.bodyMedium,
                ),
              ),
            if (w.status == WithdrawalStatus.requested) ...[
              const SizedBox(height: AppSpacing.md),
              OutlinedButton(onPressed: onCancel, child: Text(l10n.wdCancel)),
            ],
          ],
        ),
      ),
    );
  }
}
