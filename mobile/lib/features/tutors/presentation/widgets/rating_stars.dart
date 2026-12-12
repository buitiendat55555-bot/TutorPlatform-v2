import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_labels.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Ngôi sao (màu nhấn) + điểm trung bình + số lượt đánh giá. Chưa có đánh
/// giá thì ghi rõ, không hiện 0 sao.
class RatingBadge extends StatelessWidget {
  const new({
    required this.rating,
    required this.count,
    this.stacked = false,
    super.key,
  });

  final double rating;
  final int count;

  /// Sao ở trên, điểm + số lượt ở dưới (ô hẹp như dải thông tin hồ sơ).
  final bool stacked;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final l10n = context.l10n;
    if (count == 0) {
      return Text(
        l10n.tutorNoReviews,
        textAlign: stacked ? TextAlign.center : null,
        style: theme.textTheme.bodySmall?.copyWith(color: muted),
      );
    }
    final star = Icon(
      AppIcons.starFill,
      size: stacked ? 22 : 16,
      color: context.appColors.accent,
    );
    if (stacked) {
      return Semantics(
        label: l10n.tutorRatingLabel(formatRating(rating), '$count'),
        excludeSemantics: true,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            star,
            const SizedBox(height: AppSpacing.xs),
            Text.rich(
              TextSpan(
                text: formatRating(rating),
                style: theme.textTheme.labelMedium?.copyWith(
                  fontFeatures: const [FontFeature.tabularFigures()],
                ),
                children: [
                  TextSpan(
                    text: ' ($count)',
                    style: theme.textTheme.bodySmall?.copyWith(color: muted),
                  ),
                ],
              ),
              textAlign: TextAlign.center,
              maxLines: 2,
            ),
          ],
        ),
      );
    }
    return Semantics(
      label: l10n.tutorRatingLabel(formatRating(rating), '$count'),
      excludeSemantics: true,
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          star,
          const SizedBox(width: AppSpacing.xs),
          Text(
            formatRating(rating),
            style: theme.textTheme.labelMedium?.copyWith(
              fontFeatures: const [FontFeature.tabularFigures()],
            ),
          ),
          const SizedBox(width: AppSpacing.xs),
          Text(
            '($count)',
            style: theme.textTheme.bodySmall?.copyWith(color: muted),
          ),
        ],
      ),
    );
  }
}
