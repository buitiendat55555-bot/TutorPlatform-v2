import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/application/ai_thread_controller.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/ai/domain/ai_error_text.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/mode_selector.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/typewriter_markdown.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Câu hỏi của người dùng: dòng đề mục (chữ đậm, vạch trái 2px `primary`).
/// Đợt 12: hiển thị như câu trả lời (`MathText`) — học sinh gõ `x^2` thì thấy
/// `x²`, có `$…$` thì vẽ công thức.
class QuestionLine extends StatelessWidget {
  const new({required this.text, super.key});

  final String text;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return DecoratedBox(
      decoration: BoxDecoration(
        border: Border(
          left: BorderSide(color: theme.colorScheme.primary, width: 2),
        ),
      ),
      child: Padding(
        padding: const EdgeInsets.only(left: AppSpacing.md),
        child: MathText(
          text,
          style: theme.textTheme.titleMedium?.copyWith(
            fontWeight: FontWeight.w700,
          ),
        ),
      ),
    );
  }
}

/// Khối trả lời "trên giấy": nhãn chế độ, nội dung Markdown, nguồn, trạng thái.
class AnswerBlock extends StatelessWidget {
  const new({
    required this.entry,
    required this.onCitation,
    this.onRetry,
    this.isLast = false,
    super.key,
  });

  final ThreadEntry entry;
  final void Function(AiCitation citation) onCitation;

  /// "Tiếp tục hỏi"/"Thử lại"; chỉ hiện ở khối cuối.
  final VoidCallback? onRetry;
  final bool isLast;

  AiCitation? _citation(int index) =>
      entry.citations.where((c) => c.index == index).firstOrNull;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final e = entry;
    final streaming = e.status == EntryStatus.streaming;
    final failed =
        e.status == EntryStatus.failed || e.status == EntryStatus.timedOut;
    final notGrounded = e.text.startsWith(l10n.aiNotGroundedPrefix);

    return Semantics(
      container: true,
      // Không đọc từng token: chỉ khối hoàn chỉnh được đọc.
      liveRegion: !streaming,
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: theme.colorScheme.surface,
          borderRadius: BorderRadius.circular(AppRadius.card),
          border: Border.all(
            color: failed ? theme.colorScheme.error : theme.colorScheme.outline,
          ),
        ),
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                l10n.aiAnswerLabel(l10n.aiModeLabel(e.mode)),
                style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
              ),
              if (notGrounded) ...[
                const SizedBox(height: AppSpacing.sm),
                _OutlinedTag(label: l10n.aiNotGrounded, color: colors.warning),
              ],
              if (e.status == EntryStatus.moderated) ...[
                const SizedBox(height: AppSpacing.sm),
                Text(
                  l10n.aiModerated,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: colors.muted,
                  ),
                ),
              ],
              const SizedBox(height: AppSpacing.sm),
              if (streaming && e.text.isEmpty)
                const _Waiting()
              else if (e.text.isNotEmpty)
                TypewriterMarkdown(
                  text: e.text,
                  streaming: streaming,
                  hasCitation: (i) => _citation(i) != null,
                  onCitation: (i) {
                    final c = _citation(i);
                    if (c != null) onCitation(c);
                  },
                ),
              if (e.citations.isNotEmpty && !streaming) ...[
                const SizedBox(height: AppSpacing.md),
                _Sources(citations: e.citations, onTap: onCitation),
              ],
              if (failed) ...[
                const SizedBox(height: AppSpacing.md),
                Text(
                  aiErrorMessage(e.error ?? 'ai.internal'),
                  style: theme.textTheme.bodyMedium?.copyWith(
                    color: theme.colorScheme.error,
                  ),
                ),
              ],
              if (e.status == EntryStatus.stopped) ...[
                const SizedBox(height: AppSpacing.sm),
                Text(
                  l10n.aiStopped,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: colors.muted,
                  ),
                ),
              ],
              if (!streaming) ...[
                const SizedBox(height: AppSpacing.xs),
                Row(
                  children: [
                    if (e.text.isNotEmpty)
                      IconButton(
                        tooltip: l10n.aiCopy,
                        constraints: const BoxConstraints(
                          minWidth: 48,
                          minHeight: 48,
                        ),
                        icon: Icon(AppIcons.copy, color: colors.muted),
                        onPressed: () {
                          unawaited(
                            Clipboard.setData(ClipboardData(text: e.text)),
                          );
                          ScaffoldMessenger.of(context).showSnackBar(
                            SnackBar(content: Text(l10n.aiCopied)),
                          );
                        },
                      ),
                    const Spacer(),
                    if (isLast &&
                        onRetry != null &&
                        (failed || e.status == EntryStatus.stopped))
                      TextButton.icon(
                        onPressed: onRetry,
                        icon: const Icon(AppIcons.arrowsClockwise, size: 18),
                        label: Text(
                          failed ? l10n.commonRetry : l10n.aiContinueAsking,
                        ),
                      ),
                  ],
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

class _Waiting extends StatefulWidget {
  const new();

  /// Đợt 10: chưa có chữ nào sau chừng này ⇒ báo chậm (máy chạy mô hình bận
  /// hoặc đang nạp model) để người dùng không tưởng app treo.
  static const slowAfter = Duration(seconds: 15);

  @override
  State<_Waiting> createState() => _WaitingState();
}

class _WaitingState extends State<_Waiting> {
  Timer? _timer;
  var _slow = false;

  @override
  void initState() {
    super.initState();
    _timer = Timer(_Waiting.slowAfter, () {
      if (mounted) setState(() => _slow = true);
    });
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        const Skeleton(height: 14),
        const SizedBox(height: AppSpacing.sm),
        const Skeleton(height: 14),
        const SizedBox(height: AppSpacing.sm),
        const Skeleton(width: 160, height: 14),
        const SizedBox(height: AppSpacing.md),
        Text(
          _slow ? l10n.aiSlowFirstToken : l10n.aiWriting,
          style: Theme.of(context).textTheme.bodySmall?.copyWith(
            color: _slow ? context.appColors.warning : context.appColors.muted,
          ),
        ),
      ],
    );
  }
}

class _OutlinedTag extends StatelessWidget {
  const new({required this.label, required this.color});

  final String label;
  final Color color;

  @override
  Widget build(BuildContext context) => DecoratedBox(
    decoration: BoxDecoration(
      borderRadius: BorderRadius.circular(AppRadius.control),
      border: Border.all(color: color),
    ),
    child: Padding(
      padding: const EdgeInsets.symmetric(
        horizontal: AppSpacing.sm,
        vertical: 2,
      ),
      child: Text(label, style: Theme.of(context).textTheme.labelMedium),
    ),
  );
}

/// Dòng "Nguồn: [1] tên-tệp · tr. 3".
class _Sources extends StatelessWidget {
  const new({required this.citations, required this.onTap});

  final List<AiCitation> citations;
  final void Function(AiCitation) onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return Wrap(
      spacing: AppSpacing.sm,
      runSpacing: AppSpacing.xs,
      crossAxisAlignment: WrapCrossAlignment.center,
      children: [
        Text(
          '${l10n.aiSources}:',
          style: theme.textTheme.bodySmall?.copyWith(
            color: context.appColors.muted,
          ),
        ),
        for (final c in citations)
          InkWell(
            onTap: () => onTap(c),
            borderRadius: BorderRadius.circular(AppRadius.control),
            child: Padding(
              padding: const EdgeInsets.symmetric(vertical: 4),
              child: Text.rich(
                TextSpan(
                  children: [
                    TextSpan(
                      text: '[${c.index}] ',
                      style: TextStyle(color: theme.colorScheme.primary),
                    ),
                    TextSpan(
                      text: c.page == null
                          ? c.title
                          : '${c.title} · ${l10n.aiPageShort('${c.page}')}',
                    ),
                  ],
                ),
                style: theme.textTheme.bodySmall,
              ),
            ),
          ),
      ],
    );
  }
}
