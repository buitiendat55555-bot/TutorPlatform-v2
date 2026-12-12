import 'package:flutter/material.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';

/// Số tiền VND, chữ số đều nhau (tabular) để cột tiền thẳng hàng.
class Money extends StatelessWidget {
  const new(this.amount, {this.style, super.key});

  final int amount;
  final TextStyle? style;

  @override
  Widget build(BuildContext context) {
    final base = style ?? DefaultTextStyle.of(context).style;
    return Text(
      formatVnd(amount),
      style: base.copyWith(fontFeatures: const [FontFeature.tabularFigures()]),
    );
  }
}

/// Mốc thời gian (UTC) hiển thị theo giờ Việt Nam.
class VnDateTime extends StatelessWidget {
  const new(this.time, {this.style, super.key});

  final DateTime time;
  final TextStyle? style;

  @override
  Widget build(BuildContext context) =>
      Text(formatDateTime(time), style: style);
}

/// Kiểu chữ cho số tiền cỡ lớn: giữ cỡ của [base], chữ số đều độ rộng.
TextStyle? moneyDisplayStyle(TextStyle? base) => base?.copyWith(
  fontFamily: AppTypography.bodyFamily,
  fontFamilyFallback: AppTypography.fallback,
  fontVariations: const [],
  fontWeight: FontWeight.w800,
  letterSpacing: 0,
  fontFeatures: AppTypography.tabular,
);
