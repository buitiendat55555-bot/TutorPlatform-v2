import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/app_avatar.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_summary.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/filter_chips.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/next_available.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/rating_stars.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_labels.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Thẻ gia sư ("chữ ký" của sản phẩm, skill `ui-design-system` mục 8): ảnh
/// 72px bo 16, tên serif, sao `accent` + số lượt, môn dạng chip viền, một
/// đoạn giới thiệu 2 dòng, hình thức/khu vực và học phí/giờ `tabular-nums`
/// căn phải. Cả thẻ là một vùng chạm mở hồ sơ.
class TutorCard extends ConsumerWidget {
  const new({required this.tutor, super.key});

  final TutorSummary tutor;

  static const _maxTags = 3;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final l10n = context.l10n;
    final names = distinctSubjectNames(tutor.subjects);
    final shown = names.take(_maxTags).toList();
    final extra = names.length - shown.length;
    final bio = tutor.bio?.trim();
    final years = l10n.tutorYears('${tutor.yearsOfExperience}');
    final place = [
      l10n.teachingModeLabel(tutor.teachingMode),
      if (tutor.area != null && tutor.area!.isNotEmpty) tutor.area!,
    ].join(' · ');

    return Card(
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () =>
            context.push('/gia-su/${tutor.id}', extra: tutor.nextAvailableAt),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  AppAvatar(
                    size: 72,
                    semanticLabel: tutor.fullName,
                    imageUrl: tutor.avatarUrl,
                  ),
                  const SizedBox(width: AppSpacing.md),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          tutor.fullName,
                          maxLines: 2,
                          overflow: TextOverflow.ellipsis,
                          style: theme.textTheme.titleLarge?.copyWith(
                            fontSize: 20,
                          ),
                        ),
                        const SizedBox(height: AppSpacing.xs),
                        Wrap(
                          spacing: AppSpacing.sm,
                          runSpacing: AppSpacing.xs,
                          crossAxisAlignment: WrapCrossAlignment.center,
                          children: [
                            RatingBadge(
                              rating: tutor.ratingAverage,
                              count: tutor.reviewCount,
                            ),
                            Text(
                              '· $years',
                              style: theme.textTheme.bodySmall?.copyWith(
                                color: muted,
                              ),
                            ),
                          ],
                        ),
                        if (shown.isNotEmpty) ...[
                          const SizedBox(height: AppSpacing.sm),
                          Wrap(
                            spacing: AppSpacing.xs + 2,
                            runSpacing: AppSpacing.xs + 2,
                            children: [
                              for (final name in shown) SubjectTag(name),
                              if (extra > 0) SubjectTag('+$extra'),
                            ],
                          ),
                        ],
                      ],
                    ),
                  ),
                ],
              ),
              if (bio != null && bio.isNotEmpty) ...[
                const SizedBox(height: AppSpacing.md),
                // Nội dung do gia sư nhập: hiển thị như chữ thuần, cắt 2 dòng.
                Text(
                  bio,
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                  style: theme.textTheme.bodyMedium?.copyWith(color: muted),
                ),
              ],
              if (tutor.nextAvailableAt != null) ...[
                const SizedBox(height: AppSpacing.md),
                NextAvailable(at: tutor.nextAvailableAt),
              ],
              const SizedBox(height: AppSpacing.md),
              Divider(height: 1, color: theme.colorScheme.outline),
              const SizedBox(height: AppSpacing.md),
              Row(
                children: [
                  Icon(AppIcons.mapPin, size: 16, color: muted),
                  const SizedBox(width: AppSpacing.xs),
                  Expanded(
                    child: Text(
                      place,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: theme.textTheme.bodySmall?.copyWith(color: muted),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.sm),
                  Money(
                    tutor.hourlyRate,
                    style: theme.textTheme.titleMedium?.copyWith(
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                  Text(
                    l10n.tutorPerHourSuffix,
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
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Skeleton(width: 72, height: 72, radius: AppRadius.avatar),
                SizedBox(width: AppSpacing.md),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Skeleton(width: 160, height: 22),
                      SizedBox(height: AppSpacing.sm),
                      Skeleton(width: 120, height: 14),
                      SizedBox(height: AppSpacing.sm),
                      Row(
                        children: [
                          Skeleton(width: 56, height: 22),
                          SizedBox(width: AppSpacing.sm),
                          Skeleton(width: 72, height: 22),
                        ],
                      ),
                    ],
                  ),
                ),
              ],
            ),
            SizedBox(height: AppSpacing.md),
            Skeleton(height: 14),
            SizedBox(height: AppSpacing.sm),
            Skeleton(width: 220, height: 14),
            SizedBox(height: AppSpacing.lg),
            Row(
              children: [
                Skeleton(width: 140, height: 14),
                Spacer(),
                Skeleton(width: 96, height: 20),
              ],
            ),
          ],
        ),
      ),
    );
  }
}
