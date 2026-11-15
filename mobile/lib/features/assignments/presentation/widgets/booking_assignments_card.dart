import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_rules.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/create_assignment_sheet.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Khối "Bài tập" ở chi tiết lịch. Gia sư: nút "Giao bài tập" (chỉ khi lịch
/// đang chờ/đã xác nhận/hoàn thành) + lối vào danh sách. Học viên: lối vào
/// danh sách. Điều kiện thật do API kiểm.
class BookingAssignmentsCard extends StatelessWidget {
  const new({required this.booking, required this.isStudent, super.key});

  final Booking booking;
  final bool isStudent;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = theme.textTheme.bodyMedium?.copyWith(
      color: context.appColors.muted,
    );
    final b = booking;
    final active = bookingAcceptsAssignments(b.status);

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(l10n.assignmentsCardTitle, style: theme.textTheme.titleMedium),
            const SizedBox(height: AppSpacing.md),
            Text(
              isStudent
                  ? l10n.assignmentsCardStudentHint
                  : active
                  ? l10n.assignmentsCardTutorHint
                  : l10n.assignmentsCardTutorInactive,
              style: muted,
            ),
            const SizedBox(height: AppSpacing.md),
            if (!isStudent && active) ...[
              FilledButton(
                onPressed: () async {
                  final created = await showCreateAssignmentSheet(
                    context,
                    bookingId: b.id,
                    studentName: b.studentName,
                    subjectName: b.subjectName,
                  );
                  if (created != null && context.mounted) {
                    await context.push('/bai-tap/${created.id}');
                  }
                },
                child: Text(l10n.assignmentsCreateOpen),
              ),
              const SizedBox(height: AppSpacing.sm),
            ],
            OutlinedButton(
              onPressed: () => context.push(AppRoutes.assignments),
              child: Text(
                isStudent
                    ? l10n.assignmentsCardViewAll
                    : l10n.assignmentsCardViewAllTutor,
              ),
            ),
          ],
        ),
      ),
    );
  }
}
