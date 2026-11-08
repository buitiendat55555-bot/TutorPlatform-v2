import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/chat/data/attachment_services.dart';
import 'package:tutorplatform/features/chat/domain/attachment_rules.dart';
import 'package:tutorplatform/features/chat/presentation/chat_thread_controller.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Ô nhập tin: văn bản (≤ 4000 ký tự), đính kèm một ảnh/tệp qua trình chọn hệ
/// thống, kiểm tra loại/dung lượng phía client trước khi tải lên.
class Composer extends ConsumerStatefulWidget {
  const new({
    required this.counterpartName,
    required this.onSend,
    required this.onTyping,
    required this.onStopTyping,
    super.key,
  });

  final String counterpartName;
  final void Function(String text, PickedAttachment? file) onSend;
  final VoidCallback onTyping;
  final VoidCallback onStopTyping;

  @override
  ConsumerState<Composer> createState() => _ComposerState();
}

class _ComposerState extends ConsumerState<Composer> {
  final _controller = TextEditingController();
  PickedAttachment? _file;
  String? _error;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  bool get _canSend =>
      (_controller.text.trim().isNotEmpty || _file != null) &&
      _controller.text.length <= maxMessageLength;

  void _submit() {
    if (!_canSend) return;
    widget.onSend(_controller.text, _file);
    widget.onStopTyping();
    setState(() {
      _controller.clear();
      _file = null;
      _error = null;
    });
  }

  Future<void> _pick({required bool image}) async {
    final l10n = context.l10n;
    final picker = ref.read(attachmentPickerProvider);
    try {
      final picked = await (image ? picker.pickImage() : picker.pickFile());
      if (picked == null) return;
      final problem = validateAttachment(picked.name, picked.size);
      if (problem != null) {
        setState(() {
          _error = switch (problem) {
            AttachmentProblem.type => l10n.chatFileType,
            AttachmentProblem.tooLarge => l10n.chatFileTooLarge,
            AttachmentProblem.empty => l10n.chatFileEmpty,
          };
        });
        return;
      }
      final bytes = await picked.read();
      if (!mounted) return;
      setState(() {
        _file = PickedAttachment(name: picked.name, bytes: bytes);
        _error = null;
      });
    } on Object {
      if (mounted) setState(() => _error = l10n.chatPickFailed);
    }
  }

  void _showAttachMenu() {
    final l10n = context.l10n;
    unawaited(
      showModalBottomSheet<void>(
        context: context,
        builder: (sheetContext) => SafeArea(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              ListTile(
                leading: const Icon(AppIcons.image),
                title: Text(l10n.chatAttachImage),
                onTap: () {
                  Navigator.of(sheetContext).pop();
                  unawaited(_pick(image: true));
                },
              ),
              ListTile(
                leading: const Icon(AppIcons.fileText),
                title: Text(l10n.chatAttachFile),
                onTap: () {
                  Navigator.of(sheetContext).pop();
                  unawaited(_pick(image: false));
                },
              ),
            ],
          ),
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final file = _file;
    final tooLong = _controller.text.length > maxMessageLength;
    return Material(
      color: theme.colorScheme.surfaceDim,
      child: DecoratedBox(
        decoration: BoxDecoration(
          border: Border(top: BorderSide(color: theme.colorScheme.outline)),
        ),
        child: SafeArea(
          top: false,
          child: Padding(
            padding: const EdgeInsets.fromLTRB(
              AppSpacing.sm,
              AppSpacing.sm,
              AppSpacing.sm,
              AppSpacing.sm,
            ),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (file != null)
                  Padding(
                    padding: const EdgeInsets.only(bottom: AppSpacing.sm),
                    child: InputChip(
                      avatar: Icon(
                        AppIcons.paperclip,
                        size: 16,
                        color: theme.colorScheme.primary,
                      ),
                      label: Text(
                        '${file.name} · ${formatBytes(file.bytes.length)}',
                        overflow: TextOverflow.ellipsis,
                      ),
                      deleteButtonTooltipMessage: l10n.chatRemoveAttachment,
                      onDeleted: () => setState(() => _file = null),
                    ),
                  ),
                if (_error != null || tooLong)
                  Padding(
                    padding: const EdgeInsets.only(bottom: AppSpacing.sm),
                    child: Text(
                      tooLong ? l10n.chatTooLong : _error!,
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: theme.colorScheme.error,
                      ),
                    ),
                  ),
                Row(
                  crossAxisAlignment: CrossAxisAlignment.end,
                  children: [
                    IconButton(
                      tooltip: l10n.chatAttach,
                      onPressed: _showAttachMenu,
                      icon: Icon(AppIcons.paperclip, color: muted),
                    ),
                    Expanded(
                      child: Semantics(
                        label: l10n.chatComposerLabel(widget.counterpartName),
                        child: TextField(
                          controller: _controller,
                          minLines: 1,
                          maxLines: 5,
                          textInputAction: TextInputAction.newline,
                          keyboardType: TextInputType.multiline,
                          decoration: InputDecoration(
                            hintText: l10n.chatComposerHint,
                            isDense: true,
                          ),
                          onChanged: (value) {
                            setState(() {});
                            if (value.isEmpty) {
                              widget.onStopTyping();
                            } else {
                              widget.onTyping();
                            }
                          },
                        ),
                      ),
                    ),
                    const SizedBox(width: AppSpacing.xs),
                    IconButton.filled(
                      tooltip: l10n.chatSend,
                      onPressed: _canSend ? _submit : null,
                      icon: const Icon(AppIcons.paperPlaneRight),
                    ),
                  ],
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
