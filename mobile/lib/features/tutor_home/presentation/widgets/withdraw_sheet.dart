import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/sheet_frame.dart';
import 'package:tutorplatform/features/tutor_home/domain/tutor_rules.dart';
import 'package:tutorplatform/features/tutor_home/presentation/withdrawals_controllers.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hộp thoại yêu cầu rút tiền; trả `true` khi đã gửi. Số tài khoản không được
/// giữ lại sau khi gửi (controller bị huỷ cùng sheet).
Future<bool> showWithdrawSheet(
  BuildContext context, {
  required int available,
}) async {
  final done = await showModalBottomSheet<bool>(
    context: context,
    isScrollControlled: true,
    builder: (_) => WithdrawSheet(available: available),
  );
  return done ?? false;
}

class WithdrawSheet extends ConsumerStatefulWidget {
  const new({required this.available, super.key});

  final int available;

  @override
  ConsumerState<WithdrawSheet> createState() => _WithdrawSheetState();
}

class _WithdrawSheetState extends ConsumerState<WithdrawSheet> {
  final _amount = TextEditingController();
  final _bank = TextEditingController();
  final _account = TextEditingController();
  final _holder = TextEditingController();
  Map<WithdrawField, WithdrawIssue> _issues = const {};
  Map<WithdrawField, String> _serverIssues = const {};
  bool _busy = false;
  Object? _error;

  @override
  void dispose() {
    _amount.dispose();
    _bank.dispose();
    _account.dispose();
    _holder.dispose();
    super.dispose();
  }

  String? _message(WithdrawField field) {
    final l10n = context.l10n;
    final server = _serverIssues[field];
    if (server != null) return server;
    return switch (_issues[field]) {
      WithdrawIssue.amountInvalid => l10n.wdAmountInvalid(
        formatVnd(minWithdrawal),
      ),
      WithdrawIssue.amountTooHigh => l10n.wdAmountTooHigh(
        formatVnd(widget.available),
      ),
      WithdrawIssue.bankNameInvalid => l10n.wdBankNameInvalid,
      WithdrawIssue.bankAccountInvalid => l10n.wdBankAccountInvalid,
      WithdrawIssue.accountHolderInvalid => l10n.wdHolderInvalid,
      null => null,
    };
  }

  static const Map<String, WithdrawField> _codeField = {
    'withdrawal.invalid_amount': WithdrawField.amount,
    'wallet.insufficient_funds': WithdrawField.amount,
    'withdrawal.invalid_bank': WithdrawField.bankName,
    'withdrawal.invalid_bank_account': WithdrawField.bankAccount,
    'withdrawal.invalid_account_holder': WithdrawField.accountHolder,
  };

  Future<void> _submit() async {
    final issues = validateWithdraw(
      amount: _amount.text,
      bankName: _bank.text,
      bankAccount: _account.text,
      accountHolder: _holder.text,
      available: widget.available,
    );
    setState(() {
      _issues = issues;
      _serverIssues = const {};
      _error = null;
    });
    if (issues.isNotEmpty) return;
    setState(() => _busy = true);
    final l10n = context.l10n;
    final messenger = ScaffoldMessenger.of(context);
    try {
      final w = await ref
          .read(withdrawalActionsProvider)
          .create(
            amount: parseAmount(_amount.text)!,
            bankName: _bank.text.trim(),
            bankAccount: _account.text.trim(),
            accountHolder: _holder.text.trim(),
          );
      messenger.showSnackBar(
        SnackBar(content: Text(l10n.wdSuccess(formatVnd(w.amount)))),
      );
      if (mounted) Navigator.of(context).pop(true);
    } on Object catch (e) {
      if (!mounted) return;
      final field = _codeField[AppException.from(e).code];
      setState(() {
        _busy = false;
        if (field != null) {
          _serverIssues = {field: errorMessage(e)};
        } else {
          _error = e;
        }
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return SheetFrame(
      title: l10n.wdSheetTitle,
      description: l10n.wdSheetDescription(formatVnd(widget.available)),
      children: [
        if (_error != null) SheetError(errorMessage(_error!)),
        TextField(
          controller: _amount,
          enabled: !_busy,
          keyboardType: TextInputType.number,
          inputFormatters: [
            FilteringTextInputFormatter.allow(RegExp('[0-9.]')),
          ],
          decoration: InputDecoration(
            labelText: l10n.wdAmount,
            helperText: l10n.wdAmountHint(formatVnd(minWithdrawal)),
            errorText: _message(WithdrawField.amount),
            suffix: TextButton(
              onPressed: _busy
                  ? null
                  : () => setState(
                      () => _amount.text = widget.available.toString(),
                    ),
              child: Text(l10n.wdAll),
            ),
          ),
        ),
        const SizedBox(height: 16),
        TextField(
          controller: _bank,
          enabled: !_busy,
          textInputAction: TextInputAction.next,
          decoration: InputDecoration(
            labelText: l10n.wdBankName,
            hintText: l10n.wdBankNameHint,
            errorText: _message(WithdrawField.bankName),
          ),
        ),
        const SizedBox(height: 16),
        TextField(
          controller: _account,
          enabled: !_busy,
          keyboardType: TextInputType.number,
          inputFormatters: [FilteringTextInputFormatter.digitsOnly],
          autocorrect: false,
          enableSuggestions: false,
          decoration: InputDecoration(
            labelText: l10n.wdBankAccount,
            helperText: l10n.wdBankAccountHint,
            helperMaxLines: 2,
            errorText: _message(WithdrawField.bankAccount),
          ),
        ),
        const SizedBox(height: 16),
        TextField(
          controller: _holder,
          enabled: !_busy,
          textCapitalization: TextCapitalization.characters,
          decoration: InputDecoration(
            labelText: l10n.wdHolder,
            hintText: l10n.wdHolderHint,
            errorText: _message(WithdrawField.accountHolder),
          ),
        ),
        const SizedBox(height: 24),
        FilledButton(
          onPressed: _busy ? null : _submit,
          child: Text(_busy ? l10n.wdSubmitting : l10n.wdSubmit),
        ),
        const SizedBox(height: 8),
        OutlinedButton(
          onPressed: _busy ? null : () => Navigator.of(context).pop(false),
          child: Text(l10n.commonCancel),
        ),
      ],
    );
  }
}
