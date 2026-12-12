import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Khung "lời giảng trực tiếp" khi gia sư bật ghi (Đợt 12), thay dải đỏ chỉ
/// có một câu giải thích.
///
/// Thu gọn: chấm đỏ + "Đang ghi lời giảng" + câu mới nhất (1 dòng). Mở: lời
/// nhắc riêng tư + các câu gần nhất trên giấy ô li, tự cuộn xuống câu mới.
/// Thu gọn/mở bằng chạm vào đầu khung; trạng thái giữ trong phiên.
class LiveTranscriptPanel extends StatefulWidget {
  const new({
    required this.lines,
    required this.privacyNote,
    required this.recDot,
    this.initiallyExpanded = false,
    super.key,
  });

  /// Các câu đã chép, cũ trước mới sau.
  final List<String> lines;

  /// "Chỉ giọng gia sư, chép trên máy chủ của lớp, không lưu âm thanh."
  final String privacyNote;

  /// Chấm đỏ nhấp nháy dùng chung với các dải khác.
  final Widget recDot;
  final bool initiallyExpanded;

  /// Chiều cao tối đa vùng chữ khi mở.
  static const double maxBodyHeight = 132;

  @override
  State<LiveTranscriptPanel> createState() => _LiveTranscriptPanelState();
}

class _LiveTranscriptPanelState extends State<LiveTranscriptPanel> {
  late bool _expanded = widget.initiallyExpanded;
  final ScrollController _scroll = ScrollController();

  @override
  void didUpdateWidget(LiveTranscriptPanel old) {
    super.didUpdateWidget(old);
    if (_expanded && widget.lines.length != old.lines.length) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (_scroll.hasClients) {
          _scroll.jumpTo(_scroll.position.maxScrollExtent);
        }
      });
    }
  }

  @override
  void dispose() {
    _scroll.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final colors = context.appColors;
    final latest = widget.lines.isEmpty ? null : widget.lines.last;
    final header = Semantics(
      button: true,
      expanded: _expanded,
      label: _expanded
          ? l10n.liveTranscriptCollapse
          : l10n.liveTranscriptExpand,
      child: InkWell(
        onTap: () => setState(() => _expanded = !_expanded),
        borderRadius: BorderRadius.circular(AppRadius.card),
        child: Padding(
          padding: const EdgeInsets.fromLTRB(
            AppSpacing.md,
            AppSpacing.sm,
            AppSpacing.sm,
            AppSpacing.sm,
          ),
          child: Row(
            children: [
              widget.recDot,
              const SizedBox(width: AppSpacing.sm),
              Text(
                l10n.liveTranscriptTitle,
                style: theme.textTheme.labelLarge?.copyWith(
                  color: scheme.error,
                ),
              ),
              const SizedBox(width: AppSpacing.sm),
              Expanded(
                child: _expanded
                    ? const SizedBox.shrink()
                    : Text(
                        latest ?? l10n.liveTranscriptWaiting,
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: latest == null ? colors.muted : null,
                        ),
                      ),
              ),
              Icon(
                _expanded ? AppIcons.caretDown : AppIcons.caretRight,
                size: 18,
                color: colors.muted,
              ),
            ],
          ),
        ),
      ),
    );
    final body = NotebookBackground(
      fadeBottom: false,
      margin: 14,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(
          AppSpacing.lg + 2,
          AppSpacing.xs,
          AppSpacing.md,
          AppSpacing.sm,
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(
              widget.privacyNote,
              style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
            ),
            const SizedBox(height: AppSpacing.xs),
            ConstrainedBox(
              constraints: const BoxConstraints(
                maxHeight: LiveTranscriptPanel.maxBodyHeight,
              ),
              child: widget.lines.isEmpty
                  ? HandNote(l10n.liveTranscriptWaiting, size: 20)
                  : ListView.builder(
                      controller: _scroll,
                      shrinkWrap: true,
                      padding: EdgeInsets.zero,
                      itemCount: widget.lines.length,
                      itemBuilder: (context, i) => Padding(
                        padding: const EdgeInsets.only(bottom: AppSpacing.xs),
                        child: MathText(
                          widget.lines[i],
                          style: theme.textTheme.bodyMedium?.copyWith(
                            color: i == widget.lines.length - 1
                                ? null
                                : colors.muted,
                          ),
                        ),
                      ),
                    ),
            ),
          ],
        ),
      ),
    );
    final column = Column(
      mainAxisSize: MainAxisSize.min,
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [header, if (_expanded) body],
    );
    return DecoratedBox(
      decoration: BoxDecoration(
        color: scheme.surface,
        borderRadius: BorderRadius.circular(AppRadius.card),
        border: Border.all(color: scheme.error.withValues(alpha: 0.6)),
      ),
      child: ClipRRect(
        borderRadius: BorderRadius.circular(AppRadius.card),
        // Giảm chuyển động: đổi ngay (AnimatedSize với Duration.zero tự
        // đánh dấu layout trong layout).
        child: MediaQuery.disableAnimationsOf(context)
            ? column
            : AnimatedSize(
                duration: AppMotion.short,
                alignment: Alignment.topCenter,
                child: column,
              ),
      ),
    );
  }
}
