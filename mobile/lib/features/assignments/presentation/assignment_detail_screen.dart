import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_rules.dart';
import 'package:tutorplatform/features/assignments/presentation/assignments_controllers.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/ai_grade_card.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/assignment_labels.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/assignment_section.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/grade_card.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/submission_card.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/bai-tap/:id`: chi tiết một bài tập, dùng chung học viên và gia sư; khối
/// hiện theo vai trò của người xem trong bài. Bài không thuộc mình ⇒ API trả
/// 404 (chống IDOR) ⇒ "Không tìm thấy bài tập".
class AssignmentDetailScreen extends ConsumerWidget {
  const new({required this.assignmentId, super.key});

  final String assignmentId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final detail = ref.watch(assignmentDetailProvider(assignmentId));
    final auth = ref.watch(authControllerProvider);
    final userId = auth is AuthAuthenticated ? auth.user.id : null;
    final activeTutor =
        auth is AuthAuthenticated && auth.activeRole == AppRole.tutor;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.assignmentsDetailTitle),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () => context.canPop()
              ? context.pop()
              : context.go(AppRoutes.assignments),
        ),
      ),
      body: SafeArea(
        child: detail.when(
          loading: () => Semantics(
            label: l10n.assignmentsDetailLoading,
            child: const _DetailSkeleton(),
          ),
          error: (e, _) => AppException.from(e).status == 404
              ? EmptyState(
                  icon: AppIcons.clipboardText,
                  title: l10n.assignmentsNotFound,
                  actionLabel: l10n.assignmentsBackToList,
                  onAction: () => context.go(AppRoutes.assignments),
                )
              : ErrorState(
                  error: e,
                  onRetry: () =>
                      ref.invalidate(assignmentDetailProvider(assignmentId)),
                ),
          data: (a) => RefreshIndicator(
            onRefresh: () async {
              ref.invalidate(assignmentDetailProvider(assignmentId));
              await ref.read(assignmentDetailProvider(assignmentId).future);
            },
            child: TickingNow(
              builder: (context, now) => _Body(
                assignment: a,
                now: now,
                // Vai trò theo quan hệ với bài; nếu không khớp id thì theo
                // vai trò đang dùng.
                isStudent: userId == null
                    ? !activeTutor
                    : (a.studentId == userId && a.tutorId != userId),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _DetailSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => const Padding(
    padding: EdgeInsets.all(AppSpacing.lg),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Skeleton(width: 240, height: 28),
        SizedBox(height: AppSpacing.sm),
        Skeleton(width: 160),
        SizedBox(height: AppSpacing.xl),
        Skeleton(height: 90),
        SizedBox(height: AppSpacing.lg),
        Skeleton(height: 160),
      ],
    ),
  );
}

class _Body extends StatelessWidget {
  const new({
    required this.assignment,
    required this.now,
    required this.isStudent,
  });

  final Assignment assignment;
  final DateTime now;
  final bool isStudent;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final a = assignment;
    final overdue = isOverdue(a.status, a.dueAt, now);
    final pastDue = isPastDue(a.dueAt, now);
    final graded = a.status == AssignmentStatus.graded;

    final dueNote = pastDue
        ? (isStudent
              ? l10n.assignmentsOverdueStudent
              : a.status == AssignmentStatus.submitted
              ? l10n.assignmentsOverdueSubmittedTutor
              : l10n.assignmentsOverdueTutor)
        : l10n.assignmentsDueLeft(l10n.assignmentTimeLeft(a.dueAt, now));

    return ListView(
      physics: const AlwaysScrollableScrollPhysics(),
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        Text(a.title, style: theme.textTheme.headlineSmall),
        const SizedBox(height: AppSpacing.xs),
        Text(
          isStudent
              ? l10n.assignmentsWithTutor(a.subjectName, a.tutorName)
              : l10n.assignmentsWithStudent(a.subjectName, a.studentName),
          style: theme.textTheme.bodyLarge?.copyWith(color: muted),
        ),
        const SizedBox(height: AppSpacing.md),
        Wrap(
          spacing: AppSpacing.sm,
          runSpacing: AppSpacing.sm,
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
          ],
        ),
        const SizedBox(height: AppSpacing.sm),
        Align(
          alignment: Alignment.centerLeft,
          child: TextButton(
            onPressed: () => context.push('/bookings/${a.bookingId}'),
            child: Text(l10n.assignmentsOpenBooking),
          ),
        ),
        const SizedBox(height: AppSpacing.sm),
        AssignmentSection(
          title: l10n.assignmentsDueTitle,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(formatDateTime(a.dueAt), style: theme.textTheme.titleLarge),
              const SizedBox(height: AppSpacing.xs),
              Text(
                dueNote,
                style: theme.textTheme.bodyMedium?.copyWith(
                  color: pastDue && !graded ? theme.colorScheme.error : muted,
                ),
              ),
              const SizedBox(height: AppSpacing.xs),
              Text(
                l10n.assignmentsAssignedOn(formatDateTime(a.createdAt)),
                style: theme.textTheme.bodySmall?.copyWith(color: muted),
              ),
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        AssignmentSection(
          title: l10n.assignmentsInstructionsTitle,
          // Nội dung người dùng: chữ thuần.
          child: SelectableText(
            a.instructions,
            style: theme.textTheme.bodyLarge,
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        SubmissionCard(assignment: a, now: now, isStudent: isStudent),
        const SizedBox(height: AppSpacing.lg),
        AiGradeCard(assignment: a),
        const SizedBox(height: AppSpacing.lg),
        if (!isStudent && canGrade(a)) ...[
          GradeCard(assignment: a),
        ] else
          _FinalScore(assignment: a, isStudent: isStudent),
      ],
    );
  }
}

class _FinalScore extends StatelessWidget {
  const new({required this.assignment, required this.isStudent});

  final Assignment assignment;
  final bool isStudent;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final a = assignment;
    final score = a.finalScore;
    return AssignmentSection(
      title: l10n.assignmentsScoreTitle,
      child: score == null
          ? Text(
              isStudent
                  ? l10n.assignmentsScorePendingStudent
                  : a.status == AssignmentStatus.open
                  ? l10n.assignmentsGradeNeedSubmission
                  : l10n.assignmentsScorePendingTutor,
              style: theme.textTheme.bodyMedium?.copyWith(color: muted),
            )
          : Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  l10n.assignmentsScoreValue(
                    formatScore(score),
                    formatScore(a.max),
                  ),
                  style: theme.textTheme.displaySmall?.copyWith(
                    color: theme.colorScheme.primary,
                  ),
                ),
                if (a.gradedAt != null)
                  Text(
                    l10n.assignmentsGradedAt(formatDateTime(a.gradedAt!)),
                    style: theme.textTheme.bodySmall?.copyWith(color: muted),
                  ),
                if (a.tutorFeedback != null && a.tutorFeedback!.isNotEmpty) ...[
                  const SizedBox(height: AppSpacing.md),
                  Text(
                    l10n.assignmentsTutorFeedback,
                    style: theme.textTheme.labelLarge,
                  ),
                  const SizedBox(height: AppSpacing.xs),
                  SelectableText(
                    a.tutorFeedback!,
                    style: theme.textTheme.bodyMedium,
                  ),
                ],
              ],
            ),
    );
  }
}
