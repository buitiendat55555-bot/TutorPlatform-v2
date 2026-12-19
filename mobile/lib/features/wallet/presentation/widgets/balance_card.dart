import 'package:flutter/material.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/motion.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_balance.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Thẻ số dư kiểu sổ ngân hàng: thẻ hero xanh bảng, số dư dùng được cỡ lớn,
/// hai số phụ (đang giữ escrow, chờ rút) bên dưới. Không gradient.
class BalanceCard extends StatelessWidget {
  const new({required this.wallet, super.key});

  final WalletBalance wallet;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final on = context.appColors.heroForeground;
    final l10n = context.l10n;
    return Semantics(
      container: true,
      label: l10n.walletBalanceLabel,
      // Đợt 11: thẻ hero "sổ tiết kiệm" nền xanh bảng (khớp trang chủ gia sư).
      child: PaperCard(
        tone: PaperTone.primary,
        radius: AppRadius.hero,
        padding: const EdgeInsets.all(AppSpacing.xl),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(AppIcons.wallet, size: 22, color: on),
                const SizedBox(width: AppSpacing.sm),
                Expanded(
                  child: Text(
                    l10n.walletAvailable,
                    style: theme.textTheme.titleSmall?.copyWith(color: on),
                  ),
                ),
              ],
            ),
            const SizedBox(height: AppSpacing.sm),
            FittedBox(
              fit: BoxFit.scaleDown,
              alignment: Alignment.centerLeft,
              // Đợt 16: số dư đếm lên khi mở ví.
              child: CountUpText(
                value: wallet.available,
                format: formatVnd,
                style: moneyDisplayStyle(theme.textTheme.displaySmall)
                    ?.copyWith(color: on),
              ),
            ),
            const SizedBox(height: AppSpacing.lg),
            Divider(color: on.withValues(alpha: 0.25)),
            const SizedBox(height: AppSpacing.md),
            _Line(label: l10n.walletEscrow, amount: wallet.escrow, color: on),
            const SizedBox(height: AppSpacing.sm),
            _Line(
              label: l10n.walletWithdrawalHold,
              amount: wallet.withdrawalHold,
              color: on,
            ),
          ],
        ),
      ),
    );
  }
}

class _Line extends StatelessWidget {
  const new({required this.label, required this.amount, required this.color});

  final String label;
  final int amount;
  final Color color;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Row(
      mainAxisAlignment: MainAxisAlignment.spaceBetween,
      children: [
        Text(
          label,
          style: theme.textTheme.bodyMedium?.copyWith(
            color: color.withValues(alpha: 0.85),
          ),
        ),
        Money(
          amount,
          style: theme.textTheme.titleSmall?.copyWith(color: color),
        ),
      ],
    );
  }
}
