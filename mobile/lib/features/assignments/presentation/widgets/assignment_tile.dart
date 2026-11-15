import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_rules.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/assignment_labels.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Một dòng bài tập: tên bài, môn · người còn lại, hạn, trạng thái, điểm.
/// Chạm cả thẻ để mở chi tiết.
class AssignmentTile extends StatelessWidget {
  const new({
    required this.assignment,
    required this.now,
    required this.forTutor,
    super.key,
  });

  final AssignmentSummary assignment;
  final DateTime now;
  final bool forTutor;

  @override
  Widget build(BuildContext context) {
    final a = assignment;
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final overdue = isOverdue(a.status, a.dueAt, now);
    final counterpart = forTutor ? a.studentName : a.tutorName;
    final score = a.finalScore;
    final ai = a.aiScore;

    return Card(
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () => context.push('/bai-tap/${a.id}'),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(a.title, style: theme.textTheme.titleMedium),
              const SizedBox(height: AppSpacing.xs),
              Text(
                l10n.assignmentsSubjectWith(a.subjectName, counterpart),
                style: theme.textTheme.bodyMedium?.copyWith(color: muted),
              ),
              const SizedBox(height: AppSpacing.sm),
              Text(
                l10n.assignmentsDue(formatDateTime(a.dueAt)),
                style: theme.textTheme.bodyMedium?.copyWith(
                  color: overdue ? theme.colorScheme.error : null,
                ),
              ),
              if (a.submittedAt != null)
                Text(
                  l10n.assignmentsSubmittedOn(formatDateTime(a.submittedAt!)),
                  style: theme.textTheme.bodySmall?.copyWith(color: muted),
                ),
              const SizedBox(height: AppSpacing.md),
              Wrap(
                spacing: AppSpacing.sm,
                runSpacing: AppSpacing.sm,
                crossAxisAlignment: WrapCrossAlignment.center,
                children: [
                  StatusBadge(
                    label: l10n.assignmentStatusLabel(a.status),
                    tone: assignmentTone(a.status),
                  ),
                  if (overdue)
                    StatusBadge(
                      label: l10n.assignmentsStatusOverdue,
                      tone: BadgeTone.danger,
                    ),
                  if (score != null)
                    Text(
                      '${l10n.assignmentsScoreFinalLabel}: '
                      '${formatScore(score)}',
                      style: theme.textTheme.labelLarge?.copyWith(
                        fontFeatures: const [FontFeature.tabularFigures()],
                      ),
                    )
                  else if (ai != null)
                    Text(
                      '${l10n.assignmentsScoreAiLabel}: ${formatScore(ai)}',
                      style: theme.textTheme.labelMedium?.copyWith(
                        color: muted,
                      ),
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
