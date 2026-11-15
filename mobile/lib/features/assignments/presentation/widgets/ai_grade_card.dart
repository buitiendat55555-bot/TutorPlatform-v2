import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';
import 'package:tutorplatform/features/assignments/domain/ai_failure.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_rules.dart';
import 'package:tutorplatform/features/assignments/presentation/assignments_controllers.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/assignment_section.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Khối "AI chấm sơ bộ": nút chấm, điểm + nhận xét, nhãn "chỉ tham khảo".
/// AI ngoại tuyến/hết lượt chỉ hiện dải cảnh báo; phần khác vẫn dùng được.
class AiGradeCard extends ConsumerStatefulWidget {
  const new({required this.assignment, super.key});

  final Assignment assignment;

  @override
  ConsumerState<AiGradeCard> createState() => _AiGradeCardState();
}

class _AiGradeCardState extends ConsumerState<AiGradeCard> {
  bool _busy = false;
  AiFailure? _failure;

  Future<void> _run() async {
    final l10n = context.l10n;
    setState(() {
      _busy = true;
      _failure = null;
    });
    try {
      await ref.read(assignmentActionsProvider).aiGrade(widget.assignment.id);
      if (!mounted) return;
      setState(() => _busy = false);
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(l10n.assignmentsAiSuccess)));
    } on Object catch (e) {
      if (mounted) {
        setState(() {
          _busy = false;
          _failure = aiFailure(e, l10n);
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final a = widget.assignment;
    final score = a.aiScore;
    final failure = _failure;
    final canRun = canAiGrade(a);

    return AssignmentSection(
      title: l10n.assignmentsAiTitle,
      trailing: StatusBadge(label: l10n.assignmentsAiReferenceOnly),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(
            l10n.assignmentsAiDisclaimer,
            style: theme.textTheme.bodySmall?.copyWith(color: muted),
          ),
          const SizedBox(height: AppSpacing.md),
          if (failure != null) ...[
            InfoStrip(
              icon: failure.kind == AiFailureKind.error
                  ? AppIcons.warningCircle
                  : AppIcons.wifiSlash,
              warning: true,
              children: [
                if (failure.kind == AiFailureKind.offline)
                  Padding(
                    padding: const EdgeInsets.only(bottom: AppSpacing.xs),
                    child: Text(
                      l10n.assignmentsAiOfflineTitle,
                      style: theme.textTheme.titleSmall,
                    ),
                  ),
                Text(failure.message, style: theme.textTheme.bodyMedium),
              ],
            ),
            const SizedBox(height: AppSpacing.md),
          ],
          if (score != null) ...[
            Row(
              crossAxisAlignment: CrossAxisAlignment.baseline,
              textBaseline: TextBaseline.alphabetic,
              children: [
                Text(
                  l10n.assignmentsAiScoreLabel,
                  style: theme.textTheme.bodyMedium?.copyWith(color: muted),
                ),
                const SizedBox(width: AppSpacing.sm),
                Text(
                  l10n.assignmentsScoreValue(
                    formatScore(score),
                    formatScore(a.max),
                  ),
                  style: theme.textTheme.headlineSmall,
                ),
              ],
            ),
            if (a.aiFeedback != null && a.aiFeedback!.isNotEmpty) ...[
              const SizedBox(height: AppSpacing.md),
              Text(
                l10n.assignmentsAiFeedback,
                style: theme.textTheme.labelLarge,
              ),
              const SizedBox(height: AppSpacing.xs),
              // Nội dung do mô hình sinh: chữ thuần.
              SelectableText(a.aiFeedback!, style: theme.textTheme.bodyMedium),
            ],
            if (a.aiGradedAt != null)
              Padding(
                padding: const EdgeInsets.only(top: AppSpacing.sm),
                child: Text(
                  l10n.assignmentsAiGradedAt(formatDateTime(a.aiGradedAt!)),
                  style: theme.textTheme.bodySmall?.copyWith(color: muted),
                ),
              ),
          ] else
            Text(
              canRun ? l10n.assignmentsAiIntro : l10n.assignmentsAiNotSubmitted,
              style: theme.textTheme.bodyMedium?.copyWith(color: muted),
            ),
          if (_busy)
            Padding(
              padding: const EdgeInsets.only(top: AppSpacing.md),
              child: Text(
                l10n.assignmentsAiRunningHint,
                style: theme.textTheme.bodySmall?.copyWith(color: muted),
              ),
            ),
          if (canRun) ...[
            const SizedBox(height: AppSpacing.lg),
            OutlinedButton.icon(
              onPressed: _busy ? null : _run,
              icon: _busy
                  ? const SizedBox(
                      width: 18,
                      height: 18,
                      child: CircularProgressIndicator(strokeWidth: 2),
                    )
                  : const Icon(AppIcons.sparkle, size: 20),
              label: Text(
                _busy
                    ? l10n.assignmentsAiRunning
                    : score == null
                    ? l10n.assignmentsAiRun
                    : l10n.assignmentsAiRerun,
              ),
            ),
          ],
        ],
      ),
    );
  }
}
