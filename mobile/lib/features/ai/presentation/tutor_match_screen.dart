import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/features/ai/application/ai_tools_controllers.dart';
import 'package:tutorplatform/features/ai/data/dto/tutor_recommendation.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_card.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_labels.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/tim-gia-su/goi-y`: mô tả nhu cầu bằng lời, nhận tối đa 5 gia sư kèm lý
/// do "Phù hợp vì…" (dựng từ dữ liệu, không do model viết). Chỉ học viên.
class TutorMatchScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<TutorMatchScreen> createState() => _TutorMatchScreenState();
}

class _TutorMatchScreenState extends ConsumerState<TutorMatchScreen> {
  final _need = TextEditingController();

  @override
  void dispose() {
    _need.dispose();
    super.dispose();
  }

  void _submit() {
    if (_need.text.trim().isEmpty) return;
    unawaited(ref.read(tutorMatchControllerProvider.notifier).run(_need.text));
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final result = ref.watch(tutorMatchControllerProvider);
    final loading = result is AsyncLoading;
    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.aiMatchTitle),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go('/tro-giang'),
        ),
      ),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.all(AppSpacing.lg),
          children: [
            TextField(
              controller: _need,
              minLines: 3,
              maxLines: 5,
              maxLength: 500,
              enabled: !loading,
              decoration: InputDecoration(
                labelText: l10n.aiMatchLabel,
                hintText: l10n.aiMatchHint,
              ),
              onChanged: (_) => setState(() {}),
            ),
            const SizedBox(height: AppSpacing.sm),
            FilledButton(
              onPressed: loading || _need.text.trim().isEmpty ? null : _submit,
              child: Text(l10n.aiMatchSubmit),
            ),
            const SizedBox(height: AppSpacing.lg),
            ...switch (result) {
              null => _examples(context, loading),
              AsyncLoading() => [
                const LinearProgressIndicator(minHeight: 3),
                const SizedBox(height: AppSpacing.sm),
                Text(l10n.aiMatchSearching, style: theme.textTheme.bodySmall),
              ],
              AsyncError(:final error) => _error(context, error),
              AsyncData(:final value) => _results(context, value),
            },
          ],
        ),
      ),
    );
  }

  /// Đợt 17: chưa tìm lần nào ⇒ minh hoạ + câu mẫu bấm để điền (trước đây
  /// cả nửa dưới màn trống trơn).
  List<Widget> _examples(BuildContext context, bool loading) {
    final l10n = context.l10n;
    final examples = [
      l10n.aiMatchExample1,
      l10n.aiMatchExample2,
      l10n.aiMatchExample3,
    ];
    return [
      const Center(child: Illustration(IllustrationKind.search, size: 150)),
      const SizedBox(height: AppSpacing.lg),
      HandNote(l10n.aiMatchExamplesTitle),
      const SizedBox(height: AppSpacing.sm),
      for (final e in examples)
        Padding(
          padding: const EdgeInsets.only(bottom: AppSpacing.sm),
          child: ActionChip(
            label: Text(e, softWrap: true),
            onPressed: loading
                ? null
                : () => setState(() {
                    _need.text = e;
                    _need.selection = TextSelection.collapsed(offset: e.length);
                  }),
          ),
        ),
    ];
  }

  List<Widget> _error(BuildContext context, Object error) {
    final l10n = context.l10n;
    final e = AppException.from(error);
    return [
      Text(
        errorMessage(e),
        style: TextStyle(color: Theme.of(context).colorScheme.error),
      ),
      if (e.status == 503)
        Padding(
          padding: const EdgeInsets.only(top: AppSpacing.md),
          child: OutlinedButton(
            onPressed: () => context.push(AppRoutes.search),
            child: Text(l10n.aiMatchUseFilters),
          ),
        ),
    ];
  }

  List<Widget> _results(BuildContext context, TutorRecommendations r) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final f = r.filters;
    final chips = <String>[
      ?f.subject,
      ?f.gradeLevel,
      if (f.mode != null) l10n.teachingModeLabel(f.mode!),
      if (f.maxHourlyRate != null)
        l10n.aiMatchBudget(formatVnd(f.maxHourlyRate!.toInt())),
      ?f.area,
    ];
    if (r.items.isEmpty) {
      return [
        SizedBox(
          height: 380,
          child: EmptyState(
            icon: AppIcons.magnifyingGlass,
            title: l10n.aiMatchEmpty,
            actionLabel: l10n.aiMatchUseFilters,
            onAction: () => context.push(AppRoutes.search),
          ),
        ),
      ];
    }
    return [
      if (chips.isNotEmpty) ...[
        Text(l10n.aiMatchFilters, style: theme.textTheme.titleSmall),
        const SizedBox(height: AppSpacing.sm),
        Wrap(
          spacing: AppSpacing.sm,
          runSpacing: AppSpacing.sm,
          children: [
            for (final c in chips)
              Chip(
                label: Text(c),
                backgroundColor: context.appColors.primarySoft,
                side: BorderSide(color: theme.colorScheme.primary),
              ),
          ],
        ),
        const SizedBox(height: AppSpacing.lg),
      ],
      for (final item in r.items)
        Padding(
          padding: const EdgeInsets.only(bottom: AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              TutorCard(tutor: item.tutor),
              if (item.matchReasons.isNotEmpty)
                Padding(
                  padding: const EdgeInsets.fromLTRB(
                    AppSpacing.sm,
                    AppSpacing.sm,
                    AppSpacing.sm,
                    0,
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        l10n.aiMatchWhy,
                        style: theme.textTheme.labelLarge?.copyWith(
                          color: context.appColors.muted,
                        ),
                      ),
                      for (final reason in item.matchReasons)
                        Padding(
                          padding: const EdgeInsets.only(top: 2),
                          child: Text('• $reason'),
                        ),
                    ],
                  ),
                ),
            ],
          ),
        ),
    ];
  }
}
