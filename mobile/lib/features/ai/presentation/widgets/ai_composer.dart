import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_status.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/local_badge.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/record_sheet.dart';
import 'package:tutorplatform/l10n/l10n.dart';

const int aiMaxQuestionLength = 2000;

/// Ô nhập dính đáy: câu hỏi (≤ 2000 ký tự), micro, Gửi/Dừng, hạn mức còn lại
/// và nhãn "Chạy trên máy". Kết quả ghi âm điền vào ô để sửa rồi mới gửi.
class AiComposer extends StatefulWidget {
  const new({
    required this.status,
    required this.streaming,
    required this.onSend,
    required this.onStop,
    super.key,
  });

  /// `null` khi chưa tải xong trạng thái (vẫn cho nhập).
  final AiStatus? status;
  final bool streaming;
  final void Function(String text) onSend;
  final VoidCallback onStop;

  @override
  State<AiComposer> createState() => _AiComposerState();
}

class _AiComposerState extends State<AiComposer> {
  final _controller = TextEditingController();

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  bool get _quotaOut {
    final q = widget.status?.quota;
    return q != null && q.chatLimit > 0 && q.chatRemaining <= 0;
  }

  bool get _locked {
    final s = widget.status;
    return s != null && (!s.available || _quotaOut);
  }

  bool get _canSend =>
      !_locked &&
      !widget.streaming &&
      _controller.text.trim().isNotEmpty &&
      _controller.text.length <= aiMaxQuestionLength;

  void _submit() {
    if (!_canSend) return;
    final text = _controller.text;
    unawaited(HapticFeedback.lightImpact());
    _controller.clear();
    setState(() {});
    widget.onSend(text);
  }

  Future<void> _record() async {
    final text = await showRecordSheet(context);
    if (text == null || text.isEmpty || !mounted) return;
    final existing = _controller.text.trim();
    setState(() {
      _controller.text = existing.isEmpty ? text : '$existing $text';
      _controller.selection = TextSelection.collapsed(
        offset: _controller.text.length,
      );
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final status = widget.status;
    final quota = status?.quota;
    final speechOk = status?.speech ?? true;
    final low =
        quota != null &&
        quota.chatLimit > 0 &&
        quota.chatRemaining * 10 <= quota.chatLimit;

    return DecoratedBox(
      decoration: BoxDecoration(
        color: theme.colorScheme.surface,
        border: Border(top: BorderSide(color: theme.colorScheme.outline)),
      ),
      child: SafeArea(
        top: false,
        child: Padding(
          padding: const EdgeInsets.fromLTRB(
            AppSpacing.lg,
            AppSpacing.sm,
            AppSpacing.lg,
            AppSpacing.sm,
          ),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              TextField(
                controller: _controller,
                enabled: !_locked,
                minLines: 1,
                maxLines: 4,
                maxLength: aiMaxQuestionLength,
                textInputAction: TextInputAction.newline,
                onChanged: (_) => setState(() {}),
                buildCounter: (
                  _, {
                  required currentLength,
                  required isFocused,
                  maxLength,
                }) => null,
                decoration: InputDecoration(
                  hintText: _quotaOut
                      ? l10n.aiQuotaOut
                      : (_locked ? l10n.aiComposerOff : l10n.aiComposerHint),
                ),
              ),
              Row(
                children: [
                  Tooltip(
                    message: speechOk
                        ? l10n.aiVoiceTooltip
                        : l10n.aiVoiceUnavailable,
                    child: IconButton(
                      constraints: const BoxConstraints(
                        minWidth: 48,
                        minHeight: 48,
                      ),
                      icon: Icon(
                        speechOk
                            ? AppIcons.microphone
                            : AppIcons.microphoneSlash,
                      ),
                      onPressed: speechOk && !_locked && !widget.streaming
                          ? () => unawaited(_record())
                          : null,
                    ),
                  ),
                  if (quota != null && quota.chatLimit > 0)
                    Expanded(
                      child: Text(
                        l10n.aiQuotaLeft(
                          '${quota.chatRemaining}',
                          '${quota.chatLimit}',
                        ),
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: low ? colors.warning : colors.muted,
                          fontFeatures: const [FontFeature.tabularFigures()],
                        ),
                      ),
                    )
                  else
                    const Spacer(),
                  if (widget.streaming)
                    FilledButton.icon(
                      onPressed: widget.onStop,
                      icon: const Icon(AppIcons.stop, size: 18),
                      label: Text(l10n.aiStop),
                    )
                  else
                    FilledButton(
                      onPressed: _canSend ? _submit : null,
                      child: Text(l10n.aiSend),
                    ),
                ],
              ),
              const Padding(
                padding: EdgeInsets.only(bottom: AppSpacing.xs),
                child: LocalBadge(),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
