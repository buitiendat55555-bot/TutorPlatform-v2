import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';
import 'package:tutorplatform/l10n/l10n.dart';

class _Section extends StatelessWidget {
  const new({required this.title, required this.children});

  final String title;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.only(bottom: AppSpacing.lg),
    child: Card(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.lg),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(title, style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: AppSpacing.md),
            ...children,
          ],
        ),
      ),
    ),
  );
}

Widget _bullet(BuildContext context, String text) => Padding(
  padding: const EdgeInsets.only(bottom: AppSpacing.sm),
  child: Row(
    crossAxisAlignment: CrossAxisAlignment.start,
    children: [
      const SizedBox(width: 20, child: Text('•')),
      Expanded(
        child: Text(text, style: Theme.of(context).textTheme.bodyMedium),
      ),
    ],
  ),
);

/// Tóm tắt buổi học: ý chính, thuật ngữ, bài tập về nhà.
class SummaryView extends StatelessWidget {
  const new({required this.summary, super.key});

  final StudySummary summary;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        _Section(
          title: l10n.aiSummaryKeyPoints,
          children: [for (final p in summary.keyPoints) _bullet(context, p)],
        ),
        if (summary.terms.isNotEmpty)
          _Section(
            title: l10n.aiSummaryTerms,
            children: [
              for (final t in summary.terms)
                Padding(
                  padding: const EdgeInsets.only(bottom: AppSpacing.sm),
                  child: Text.rich(
                    TextSpan(
                      children: [
                        TextSpan(
                          text: '${t.term}: ',
                          style: const TextStyle(fontWeight: FontWeight.w700),
                        ),
                        TextSpan(text: t.meaning),
                      ],
                    ),
                    style: theme.textTheme.bodyMedium,
                  ),
                ),
            ],
          ),
        if (summary.homework.isNotEmpty)
          _Section(
            title: l10n.aiSummaryHomework,
            children: [for (final h in summary.homework) _bullet(context, h)],
          ),
      ],
    );
  }
}

/// Kế hoạch học tập theo tuần.
class StudyPlanView extends StatelessWidget {
  const new({required this.plan, super.key});

  final StudyPlan plan;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    return ListView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      children: [
        for (final w in plan.weeks)
          _Section(
            title: '${l10n.aiPlanWeek('${w.week}')} · ${w.focus}',
            children: [
              for (final t in w.tasks)
                Padding(
                  padding: const EdgeInsets.only(bottom: AppSpacing.sm),
                  child: Row(
                    children: [
                      Expanded(
                        child: Text(t.title, style: theme.textTheme.bodyMedium),
                      ),
                      Text(
                        l10n.aiPlanMinutes('${t.minutes}'),
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: muted,
                        ),
                      ),
                    ],
                  ),
                ),
            ],
          ),
        if (plan.tips.isNotEmpty)
          _Section(
            title: l10n.aiPlanTips,
            children: [for (final t in plan.tips) _bullet(context, t)],
          ),
      ],
    );
  }
}
