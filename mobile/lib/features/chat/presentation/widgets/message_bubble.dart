import 'package:flutter/material.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/chat/data/dto/message.dart';
import 'package:tutorplatform/features/chat/domain/attachment_rules.dart';
import 'package:tutorplatform/features/chat/domain/pending.dart';
import 'package:tutorplatform/features/chat/presentation/widgets/attachment_view.dart';
import 'package:tutorplatform/features/chat/presentation/widgets/linkified_text.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Bong bóng tin nhắn (thiết kế §4.14). Của mình: nền `primarySoft`, căn phải;
/// của đối phương: nền `surface` viền `outline`, căn trái. Rộng tối đa 68%,
/// góc phía người gửi 4px. Không dùng nền `primary` chữ trắng kiểu Messenger.
class MessageBubble extends StatelessWidget {
  const new({
    required this.mine,
    required this.conversationId,
    this.message,
    this.pending,
    this.showTime = true,
    this.seen = false,
    this.onRetry,
    this.onDiscard,
    super.key,
  }) : assert(
         (message == null) != (pending == null),
         'Exactly one of message / pending is required',
       );

  final bool mine;
  final String conversationId;
  final ChatMessage? message;
  final PendingMessage? pending;

  /// Nhóm tin liên tiếp cùng người trong 5 phút: chỉ tin cuối hiện giờ.
  final bool showTime;
  final bool seen;
  final VoidCallback? onRetry;
  final VoidCallback? onDiscard;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    final l10n = context.l10n;
    final p = pending;
    final m = message;
    final content = m?.content ?? p?.content;
    final failed = p?.status == PendingStatus.failed;
    final radius = BorderRadius.only(
      topLeft: const Radius.circular(AppRadius.card),
      topRight: const Radius.circular(AppRadius.card),
      bottomLeft: Radius.circular(mine ? AppRadius.card : 4),
      bottomRight: Radius.circular(mine ? 4 : AppRadius.card),
    );
    final width = MediaQuery.sizeOf(context).width;

    final bubble = DecoratedBox(
      decoration: BoxDecoration(
        color: mine ? colors.primarySoft : theme.colorScheme.surface,
        borderRadius: radius,
        border: mine ? null : Border.all(color: theme.colorScheme.outline),
      ),
      child: Padding(
        padding: const EdgeInsets.symmetric(
          horizontal: AppSpacing.md,
          vertical: AppSpacing.sm,
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          mainAxisSize: MainAxisSize.min,
          children: [
            if (m?.attachment != null)
              AttachmentView(
                conversationId: conversationId,
                attachment: m!.attachment!,
              ),
            if (p != null && p.fileName != null)
              Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Icon(
                    p.type == MessageType.image
                        ? AppIcons.image
                        : AppIcons.fileText,
                    color: theme.colorScheme.primary,
                  ),
                  const SizedBox(width: AppSpacing.sm),
                  Flexible(
                    child: Text(
                      p.fileName!,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
                  if (p.fileSize != null) ...[
                    const SizedBox(width: AppSpacing.sm),
                    Text(
                      formatBytes(p.fileSize!),
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: colors.muted,
                      ),
                    ),
                  ],
                ],
              ),
            if (content != null && content.isNotEmpty) ...[
              if (m?.attachment != null || p?.fileName != null)
                const SizedBox(height: AppSpacing.xs),
              LinkifiedText(content, style: theme.textTheme.bodyMedium),
            ],
          ],
        ),
      ),
    );

    final sentAt = m?.sentAt ?? p!.sentAt;
    final Widget? status;
    if (p != null && failed) {
      status = Wrap(
        crossAxisAlignment: WrapCrossAlignment.center,
        children: [
          Text(
            '${l10n.chatFailed} · ${p.error ?? ''}',
            style: theme.textTheme.bodySmall?.copyWith(
              color: theme.colorScheme.error,
            ),
          ),
          TextButton(onPressed: onRetry, child: Text(l10n.chatRetry)),
          TextButton(onPressed: onDiscard, child: Text(l10n.chatDiscard)),
        ],
      );
    } else if (p != null) {
      status = Text(
        p.status == PendingStatus.uploading
            ? l10n.chatUploading
            : l10n.chatSending,
        style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
      );
    } else if (showTime || seen) {
      status = Text(
        [
          if (showTime) formatTime(sentAt),
          if (seen && mine) l10n.chatSeen,
        ].join(' · '),
        style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
      );
    } else {
      status = null;
    }

    return Align(
      alignment: mine ? Alignment.centerRight : Alignment.centerLeft,
      child: ConstrainedBox(
        constraints: BoxConstraints(maxWidth: width * 0.78),
        child: Opacity(
          opacity: p != null && !failed ? 0.6 : 1,
          child: Column(
            crossAxisAlignment: mine
                ? CrossAxisAlignment.end
                : CrossAxisAlignment.start,
            children: [
              bubble,
              if (status != null)
                Padding(padding: const EdgeInsets.only(top: 2), child: status),
            ],
          ),
        ),
      ),
    );
  }
}
