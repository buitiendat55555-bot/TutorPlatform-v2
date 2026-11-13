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

/// Một dòng lịch sử giao dịch kiểu sổ ngân hàng, 3 dòng: mô tả + số tiền
/// (căn phải, `tabular-nums`, dương màu `success`); ngày · tài khoản + số dư
/// sau; nhãn trạng thái + liên kết tới lịch học.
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
    final small = theme.textTheme.bodySmall?.copyWith(color: colors.muted);
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: AppSpacing.md),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Expanded(
                // Mô tả do hệ thống sinh nhưng vẫn hiển thị như chữ thuần.
                child: Text(tx.description, style: theme.textTheme.titleSmall),
              ),
              const SizedBox(width: AppSpacing.md),
              Text(
                formatSignedVnd(tx.amount),
                style: theme.textTheme.titleSmall?.copyWith(
                  color: positive ? colors.success : null,
                  fontFeatures: const [FontFeature.tabularFigures()],
                ),
              ),
            ],
          ),
          const SizedBox(height: AppSpacing.xs),
          Row(
            children: [
              Expanded(
                child: Text(
                  '${formatDate(tx.createdAt)} · '
                  '${l10n.accountLabel(tx.account)}',
                  style: small,
                ),
              ),
              const SizedBox(width: AppSpacing.md),
              Text(
                l10n.walletBalanceAfter(formatVnd(tx.balanceAfter)),
                style: small?.copyWith(
                  fontFeatures: const [FontFeature.tabularFigures()],
                ),
              ),
            ],
          ),
          const SizedBox(height: AppSpacing.sm),
          Row(
            children: [
              StatusBadge(
                label: l10n.journalLabel(tx.journalType),
                tone: journalTone(tx.journalType),
              ),
              if (tx.bookingId != null) ...[
                const SizedBox(width: AppSpacing.sm),
                InkWell(
                  onTap: () => context.push('/bookings/${tx.bookingId}'),
                  borderRadius: BorderRadius.circular(AppRadius.control),
                  child: ConstrainedBox(
                    constraints: const BoxConstraints(minHeight: 32),
                    child: Padding(
                      padding: const EdgeInsets.symmetric(
                        horizontal: AppSpacing.sm,
                      ),
                      child: Align(
                        widthFactor: 1,
                        child: Text(
                          l10n.walletViewBooking,
                          style: theme.textTheme.labelMedium?.copyWith(
                            color: theme.colorScheme.primary,
                          ),
                        ),
                      ),
                    ),
                  ),
                ),
              ],
            ],
          ),
        ],
      ),
    );
  }
}
