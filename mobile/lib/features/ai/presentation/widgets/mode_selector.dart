import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/l10n/l10n.dart';

extension AiModeLabels on AppStrings {
  String aiModeLabel(AiMode m) => switch (m) {
    AiMode.hint => aiModeHint,
    AiMode.explain => aiModeExplain,
    AiMode.answer => aiModeAnswer,
  };

  String aiModeDescription(AiMode m) => switch (m) {
    AiMode.hint => aiModeHintDesc,
    AiMode.explain => aiModeExplainDesc,
    AiMode.answer => aiModeAnswerDesc,
  };
}

/// Chọn chế độ trả lời: ba `ChoiceChip` chia đều bề ngang (Đợt 12: hết bị cắt
/// "Trả lời nhanh" ở mép phải) + một dòng mô tả.
class ModeSelector extends StatelessWidget {
  const new({required this.mode, required this.onChanged, super.key});

  final AiMode mode;
  final ValueChanged<AiMode> onChanged;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Padding(
          padding: const EdgeInsets.symmetric(horizontal: AppSpacing.lg),
          child: Row(
            children: [
              for (final (i, m) in AiMode.values.indexed) ...[
                if (i > 0) const SizedBox(width: AppSpacing.sm),
                Expanded(
                  child: ChoiceChip(
                    label: SizedBox(
                      width: double.infinity,
                      child: FittedBox(
                        fit: BoxFit.scaleDown,
                        child: Text(l10n.aiModeLabel(m)),
                      ),
                    ),
                    selected: m == mode,
                    onSelected: (_) => onChanged(m),
                    selectedColor: context.appColors.primarySoft,
                    showCheckmark: false,
                    labelPadding: EdgeInsets.zero,
                    padding: const EdgeInsets.symmetric(
                      horizontal: AppSpacing.sm,
                      vertical: AppSpacing.xs,
                    ),
                    side: BorderSide(
                      color: m == mode
                          ? theme.colorScheme.primary
                          : theme.colorScheme.outline,
                    ),
                    labelStyle: theme.textTheme.labelMedium?.copyWith(
                      fontWeight: FontWeight.w700,
                      color: m == mode ? theme.colorScheme.primary : null,
                    ),
                  ),
                ),
              ],
            ],
          ),
        ),
        Padding(
          padding: const EdgeInsets.fromLTRB(
            AppSpacing.lg,
            AppSpacing.xs,
            AppSpacing.lg,
            0,
          ),
          child: Text(
            l10n.aiModeDescription(mode),
            style: theme.textTheme.bodySmall?.copyWith(
              color: context.appColors.muted,
            ),
          ),
        ),
      ],
    );
  }
}
