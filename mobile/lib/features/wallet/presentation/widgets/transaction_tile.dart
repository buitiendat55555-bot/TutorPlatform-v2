import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_transaction.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Nhãn trạng thái theo `journalType` (Đang giữ / Đã giải ngân / Hoàn tiền...).
extension WalletLabels on AppStrings {
  String journalLabel(JournalType t) => switch (t) {
    JournalType.deposit => walletJournalDeposit,
    JournalType.walletPayment => walletJournalWalletPayment,
    JournalType.depositToWallet => walletJournalDepositToWallet,
    JournalType.release => walletJournalRelease,
    JournalType.refund => walletJournalRefund,
    JournalType.withdrawalRequest => walletJournalWithdrawalRequest,
    JournalType.withdrawalPaid => walletJournalWithdrawalPaid,
    JournalType.withdrawalReturned => walletJournalWithdrawalReturned,
    JournalType.unknown => walletJournalUnknown,
  };

  String accountLabel(LedgerAccount a) => switch (a) {
    LedgerAccount.available => walletAccountAvailable,
    LedgerAccount.escrow => walletAccountEscrow,
    LedgerAccount.withdrawalHold => walletAccountWithdrawalHold,
    LedgerAccount.platformRevenue => walletAccountPlatformRevenue,
    LedgerAccount.gatewayClearing => walletAccountGatewayClearing,
    LedgerAccount.payoutClearing => walletAccountPayoutClearing,
    LedgerAccount.unknown => walletAccountUnknown,
  };
}

BadgeTone journalTone(JournalType t) => switch (t) {
  JournalType.deposit ||
  JournalType.walletPayment ||
  JournalType.withdrawalRequest => BadgeTone.warning,
  JournalType.depositToWallet || JournalType.refund => BadgeTone.info,
  JournalType.release || JournalType.withdrawalPaid => BadgeTone.success,
  _ => BadgeTone.neutral,
};

/// Số tiền có dấu: `+375.000 ₫` / `-375.000 ₫`.
String formatSignedVnd(int amount) =>
    amount > 0 ? '+${formatVnd(amount)}' : formatVnd(amount);

/// Một dòng lịch sử giao dịch: ngày | mô tả + tài khoản | nhãn | số tiền.
class TransactionTile extends StatelessWidget {
  const new({required this.transaction, super.key});

  final WalletTransaction transaction;

  @override
  Widget build(BuildContext context) {
    final tx = transaction;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final l10n = context.l10n;
    final positive = tx.amount > 0;
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: AppSpacing.md),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            formatDate(tx.createdAt),
            style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
          ),
          const SizedBox(height: AppSpacing.xs),
          // Mô tả do hệ thống sinh nhưng vẫn hiển thị như chữ thuần.
          Text(tx.description, style: theme.textTheme.bodyLarge),
          const SizedBox(height: AppSpacing.xs),
          Wrap(
            crossAxisAlignment: WrapCrossAlignment.center,
            spacing: AppSpacing.sm,
            children: [
              Text(
                l10n.accountLabel(tx.account),
                style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
              ),
              if (tx.bookingId != null)
                InkWell(
                  onTap: () => context.push('/bookings/${tx.bookingId}'),
                  child: ConstrainedBox(
                    constraints: const BoxConstraints(minHeight: 32),
                    child: Align(
                      widthFactor: 1,
                      child: Text(
                        l10n.walletViewBooking,
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: theme.colorScheme.primary,
                          decoration: TextDecoration.underline,
                        ),
                      ),
                    ),
                  ),
                ),
            ],
          ),
          const SizedBox(height: AppSpacing.sm),
          SizedBox(
            width: double.infinity,
            child: Wrap(
              alignment: WrapAlignment.spaceBetween,
              crossAxisAlignment: WrapCrossAlignment.center,
              runSpacing: AppSpacing.xs,
              children: [
                StatusBadge(
                  label: l10n.journalLabel(tx.journalType),
                  tone: journalTone(tx.journalType),
                ),
                Text(
                  formatSignedVnd(tx.amount),
                  style: theme.textTheme.titleSmall?.copyWith(
                    color: positive ? colors.success : null,
                    fontFeatures: const [FontFeature.tabularFigures()],
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: AppSpacing.xs),
          Align(
            alignment: Alignment.centerRight,
            child: Text(
              l10n.walletBalanceAfter(formatVnd(tx.balanceAfter)),
              style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
            ),
          ),
        ],
      ),
    );
  }
}
