import 'dart:async';
import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/chat/data/attachment_services.dart';
import 'package:tutorplatform/features/chat/data/chat_api.dart';
import 'package:tutorplatform/features/chat/data/dto/message.dart';
import 'package:tutorplatform/features/chat/domain/attachment_rules.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Tải bytes đính kèm bằng token (qua `dio` có interceptor), không đặt token
/// lên URL. Tự dọn khi không còn màn nào xem.
// Kiểu suy ra từ builder.
// ignore: specify_nonobvious_property_types
final attachmentBytesProvider = FutureProvider.autoDispose
    .family<Uint8List, ({String conversationId, String attachmentId})>(
      (ref, key) => ref
          .watch(chatRepositoryProvider)
          .download(key.conversationId, key.attachmentId),
    );

/// Ảnh (thumbnail ≤ 240px, bấm để phóng to) hoặc dòng tệp có nút Tải về.
class AttachmentView extends ConsumerWidget {
  const new({
    required this.conversationId,
    required this.attachment,
    super.key,
  });

  final String conversationId;
  final ChatAttachment attachment;

  @override
  Widget build(BuildContext context, WidgetRef ref) => attachment.isImage
      ? _ImageAttachment(conversationId: conversationId, attachment: attachment)
      : _FileAttachment(conversationId: conversationId, attachment: attachment);
}

class _ImageAttachment extends ConsumerWidget {
  const new({required this.conversationId, required this.attachment});

  final String conversationId;
  final ChatAttachment attachment;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final muted = context.appColors.muted;
    final bytes = ref.watch(
      attachmentBytesProvider((
        conversationId: conversationId,
        attachmentId: attachment.id,
      )),
    );
    return ClipRRect(
      borderRadius: BorderRadius.circular(AppRadius.control),
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: 240, maxHeight: 240),
        child: bytes.when(
          loading: () => const SizedBox(
            width: 160,
            height: 120,
            child: Center(child: CircularProgressIndicator(strokeWidth: 2)),
          ),
          error: (e, _) => SizedBox(
            width: 200,
            child: Row(
              children: [
                Icon(AppIcons.image, color: muted),
                const SizedBox(width: AppSpacing.sm),
                Expanded(child: Text(l10n.chatImageFailed)),
                IconButton(
                  tooltip: l10n.commonRetry,
                  icon: const Icon(AppIcons.arrowsClockwise),
                  onPressed: () => ref.invalidate(attachmentBytesProvider),
                ),
              ],
            ),
          ),
          data: (data) => GestureDetector(
            onTap: () => unawaited(
              showDialog<void>(
                context: context,
                builder: (_) => Dialog(
                  insetPadding: const EdgeInsets.all(AppSpacing.md),
                  child: InteractiveViewer(
                    child: Image.memory(
                      data,
                      semanticLabel: attachment.fileName,
                    ),
                  ),
                ),
              ),
            ),
            child: Image.memory(
              data,
              width: 220,
              height: 160,
              fit: BoxFit.cover,
              semanticLabel: attachment.fileName,
              errorBuilder: (_, _, _) => Text(l10n.chatImageFailed),
            ),
          ),
        ),
      ),
    );
  }
}

class _FileAttachment extends ConsumerStatefulWidget {
  const new({required this.conversationId, required this.attachment});

  final String conversationId;
  final ChatAttachment attachment;

  @override
  ConsumerState<_FileAttachment> createState() => _FileAttachmentState();
}

class _FileAttachmentState extends ConsumerState<_FileAttachment> {
  bool _busy = false;

  Future<void> _download() async {
    final l10n = context.l10n;
    final messenger = ScaffoldMessenger.of(context);
    setState(() => _busy = true);
    try {
      final bytes = await ref
          .read(chatRepositoryProvider)
          .download(widget.conversationId, widget.attachment.id);
      final saved = await ref
          .read(attachmentSaverProvider)
          .save(
            widget.attachment.fileName,
            bytes,
            widget.attachment.contentType,
          );
      if (saved) {
        messenger.showSnackBar(SnackBar(content: Text(l10n.chatSaved)));
      }
    } on Object catch (e) {
      messenger.showSnackBar(SnackBar(content: Text(errorMessage(e))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final a = widget.attachment;
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(AppIcons.fileText, color: theme.colorScheme.primary),
        const SizedBox(width: AppSpacing.sm),
        Flexible(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(a.fileName, maxLines: 1, overflow: TextOverflow.ellipsis),
              Text(
                formatBytes(a.sizeBytes),
                style: theme.textTheme.bodySmall?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
            ],
          ),
        ),
        IconButton(
          tooltip: context.l10n.chatDownload,
          onPressed: _busy ? null : _download,
          icon: _busy
              ? const SizedBox(
                  width: 18,
                  height: 18,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              : const Icon(AppIcons.downloadSimple),
        ),
      ],
    );
  }
}
