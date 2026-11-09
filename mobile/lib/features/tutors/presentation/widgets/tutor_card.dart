import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/app_avatar.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_summary.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/filter_chips.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/rating_stars.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_labels.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Thẻ gia sư: ảnh đại diện, tên (serif), đánh giá, môn dạy (chip viền) và
/// học phí/giờ căn phải. Chạm để mở hồ sơ.
class TutorCard extends StatelessWidget {
  const new({required this.tutor, super.key});

  final TutorSummary tutor;

  static const _maxTags = 3;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final l10n = context.l10n;
    final names = distinctSubjectNames(tutor.subjects);
    final shown = names.take(_maxTags).toList();
    final extra = names.length - shown.length;

    return Card(
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () => context.push('/gia-su/${tutor.id}'),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const AppAvatar(size: 64),
                  const SizedBox(width: AppSpacing.lg),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          tutor.fullName,
                          maxLines: 2,
                          overflow: TextOverflow.ellipsis,
                          style: theme.textTheme.titleLarge?.copyWith(
                            fontSize: 18,
                          ),
                        ),
                        const SizedBox(height: AppSpacing.xs),
                        Wrap(
                          spacing: AppSpacing.md,
                          runSpacing: AppSpacing.xs,
                          crossAxisAlignment: WrapCrossAlignment.center,
                          children: [
                            RatingBadge(
                              rating: tutor.ratingAverage,
                              count: tutor.reviewCount,
                            ),
                            Text(
                              l10n.tutorYears('${tutor.yearsOfExperience}'),
                              style: theme.textTheme.bodySmall?.copyWith(
                                color: muted,
                              ),
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                ],
              ),
              if (shown.isNotEmpty) ...[
                const SizedBox(height: AppSpacing.md),
                Wrap(
                  spacing: AppSpacing.sm,
                  runSpacing: AppSpacing.sm,
                  children: [
                    for (final name in shown) SubjectTag(name),
                    if (extra > 0) SubjectTag('+$extra'),
                  ],
                ),
              ],
              const SizedBox(height: AppSpacing.md),
              Row(
                children: [
                  Icon(AppIcons.mapPin, size: 16, color: muted),
                  const SizedBox(width: AppSpacing.xs),
                  Expanded(
                    child: Text(
                      [
                        l10n.teachingModeLabel(tutor.teachingMode),
                        if (tutor.area != null && tutor.area!.isNotEmpty)
                          tutor.area!,
                      ].join(' · '),
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: theme.textTheme.bodySmall?.copyWith(color: muted),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.sm),
                  Money(tutor.hourlyRate, style: theme.textTheme.titleSmall),
                  Text(
                    context.l10n.tutorPerHourSuffix,
                    style: theme.textTheme.bodySmall?.copyWith(color: muted),
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

/// Khung xương đúng hình thẻ gia sư.
class TutorCardSkeleton extends StatelessWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context) {
    return const Card(
      child: Padding(
        padding: EdgeInsets.all(AppSpacing.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Skeleton(width: 64, height: 64, radius: AppRadius.avatar),
                SizedBox(width: AppSpacing.lg),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Skeleton(width: 160, height: 20),
                      SizedBox(height: AppSpacing.sm),
                      Skeleton(width: 110, height: 14),
                    ],
                  ),
                ),
              ],
            ),
            SizedBox(height: AppSpacing.md),
            Row(
              children: [
                Skeleton(width: 64, height: 22),
                SizedBox(width: AppSpacing.sm),
                Skeleton(width: 80, height: 22),
              ],
            ),
            SizedBox(height: AppSpacing.md),
            Skeleton(height: 14),
          ],
        ),
      ),
    );
  }
}
