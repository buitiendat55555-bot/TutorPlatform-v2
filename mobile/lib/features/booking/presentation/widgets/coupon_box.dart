import 'package:flutter/material.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/booking/presentation/booking_wizard_controller.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Ô "Mã giảm giá" ở bước Xem lại: nhập → Áp dụng → hiện mức giảm, gỡ được.
class CouponBox extends StatefulWidget {
  const new({
    required this.state,
    required this.onChanged,
    required this.onApply,
    required this.onRemove,
    super.key,
  });

  final WizardState state;
  final ValueChanged<String> onChanged;
  final VoidCallback onApply;
  final VoidCallback onRemove;

  @override
  State<CouponBox> createState() => _CouponBoxState();
}

class _CouponBoxState extends State<CouponBox> {
  late final TextEditingController _text = TextEditingController(
    text: widget.state.couponInput,
  );

  @override
  void didUpdateWidget(CouponBox old) {
    super.didUpdateWidget(old);
    // Gỡ mã ở controller thì xoá luôn chữ trong ô.
    if (widget.state.couponInput != _text.text &&
        widget.state.couponInput.isEmpty) {
      _text.clear();
    }
  }

  @override
  void dispose() {
    _text.dispose();
    super.dispose();
  }

  String? _problem(BuildContext context) {
    final s = widget.state;
    if (s.couponMessage != null) return s.couponMessage;
    final error = s.couponError;
    if (error == null) return null;
    if (AppException.from(error).status == 429) {
      return context.l10n.bookCouponTooMany;
    }
    return errorMessage(error);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final s = widget.state;
    final applied = s.coupon;

    if (applied != null) {
      return Container(
        padding: const EdgeInsets.all(AppSpacing.md),
        decoration: BoxDecoration(
          color: colors.primarySoft,
          borderRadius: BorderRadius.circular(AppRadius.card),
          border: Border.all(color: theme.colorScheme.primary),
        ),
        child: Row(
          children: [
            Icon(AppIcons.checkCircle, color: theme.colorScheme.primary),
            const SizedBox(width: AppSpacing.sm),
            Expanded(
              child: Semantics(
                liveRegion: true,
                child: Text(
                  l10n.bookCouponApplied(
                    applied.code,
                    formatVnd(applied.discountAmount ?? 0),
                  ),
                  style: theme.textTheme.titleSmall,
                ),
              ),
            ),
            TextButton(
              onPressed: widget.onRemove,
              child: Text(l10n.bookCouponRemove),
            ),
          ],
        ),
      );
    }

    final problem = _problem(context);
    final busy = s.couponChecking;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Expanded(
              child: TextField(
                controller: _text,
                enabled: !busy,
                textCapitalization: TextCapitalization.characters,
                textInputAction: TextInputAction.done,
                autocorrect: false,
                onChanged: widget.onChanged,
                onSubmitted: (_) => widget.onApply(),
                decoration: InputDecoration(
                  labelText: l10n.bookCouponLabel,
                  hintText: l10n.bookCouponHint,
                  errorText: problem,
                  errorMaxLines: 3,
                ),
              ),
            ),
            const SizedBox(width: AppSpacing.sm),
            Padding(
              padding: const EdgeInsets.only(top: 4),
              child: OutlinedButton(
                onPressed: busy || s.couponInput.trim().isEmpty
                    ? null
                    : widget.onApply,
                child: Text(
                  busy ? l10n.bookCouponChecking : l10n.bookCouponApply,
                ),
              ),
            ),
          ],
        ),
      ],
    );
  }
}
