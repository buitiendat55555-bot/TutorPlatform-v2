import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_balance.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Thẻ số dư kiểu sổ ngân hàng: vạch trên 4px `primary`, số dư dùng được cỡ
/// lớn bằng serif, hai số phụ (đang giữ escrow, chờ rút) bên dưới. Không
/// gradient.
class BalanceCard extends StatelessWidget {
  const new({required this.wallet, super.key});

  final WalletBalance wallet;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final l10n = context.l10n;
    return Semantics(
      container: true,
      label: l10n.walletBalanceLabel,
      child: Card(
        clipBehavior: Clip.antiAlias,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Container(height: 4, color: theme.colorScheme.primary),
            Padding(
              padding: const EdgeInsets.all(AppSpacing.lg),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    l10n.walletAvailable.toUpperCase(),
                    style: theme.textTheme.labelSmall?.copyWith(color: muted),
                  ),
                  const SizedBox(height: AppSpacing.sm),
                  Money(
                    wallet.available,
                    style: moneyDisplayStyle(theme.textTheme.headlineLarge),
                  ),
                  const SizedBox(height: AppSpacing.lg),
                  const Divider(),
                  const SizedBox(height: AppSpacing.md),
                  _Line(label: l10n.walletEscrow, amount: wallet.escrow),
                  const SizedBox(height: AppSpacing.sm),
                  _Line(
                    label: l10n.walletWithdrawalHold,
                    amount: wallet.withdrawalHold,
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _Line extends StatelessWidget {
  const new({required this.label, required this.amount});

  final String label;
  final int amount;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Row(
      mainAxisAlignment: MainAxisAlignment.spaceBetween,
      children: [
        Text(
          label,
          style: theme.textTheme.bodyMedium?.copyWith(
            color: context.appColors.muted,
          ),
        ),
        Money(amount, style: theme.textTheme.titleSmall),
      ],
    );
  }
}
