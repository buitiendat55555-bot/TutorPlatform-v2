import 'dart:async';

import 'package:flutter/gestures.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/platform/url_opener.dart';
import 'package:tutorplatform/features/chat/domain/linkify.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Văn bản thuần của tin nhắn: chỉ link `http(s)` bấm được; mọi thứ khác
/// (kể cả chuỗi giống HTML như `<img onerror=...>`) hiện nguyên là chữ.
class LinkifiedText extends ConsumerStatefulWidget {
  const new(this.text, {this.style, super.key});

  final String text;
  final TextStyle? style;

  @override
  ConsumerState<LinkifiedText> createState() => _LinkifiedTextState();
}

class _LinkifiedTextState extends ConsumerState<LinkifiedText> {
  final List<TapGestureRecognizer> _recognizers = [];

  void _disposeRecognizers() {
    for (final r in _recognizers) {
      r.dispose();
    }
    _recognizers.clear();
  }

  @override
  void dispose() {
    _disposeRecognizers();
    super.dispose();
  }

  /// Hỏi trước khi mở link do người khác gửi; cảnh báo riêng cho `http`.
  Future<bool> _confirm(Uri uri) async {
    final l10n = context.l10n;
    final ok = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(l10n.chatLinkConfirmTitle(uri.host)),
        content: Text(
          [
            l10n.chatLinkConfirmBody,
            if (uri.scheme == 'http') l10n.chatLinkInsecure,
          ].join(' '),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(false),
            child: Text(l10n.commonCancel),
          ),
          FilledButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: Text(l10n.chatLinkOpen),
          ),
        ],
      ),
    );
    return ok ?? false;
  }

  Future<void> _open(Uri uri) async {
    final messenger = ScaffoldMessenger.of(context);
    final message = context.l10n.chatLinkFailed;
    if (!await _confirm(uri)) return;
    final ok = await ref.read(urlOpenerProvider)(uri);
    if (!ok) messenger.showSnackBar(SnackBar(content: Text(message)));
  }

  @override
  Widget build(BuildContext context) {
    _disposeRecognizers();
    final linkColor = Theme.of(context).colorScheme.primary;
    final spans = <InlineSpan>[];
    for (final segment in linkify(widget.text)) {
      switch (segment) {
        case PlainSegment(:final text):
          spans.add(TextSpan(text: text));
        case LinkSegment(:final text, :final uri):
          final recognizer = TapGestureRecognizer()
            ..onTap = () => unawaited(_open(uri));
          _recognizers.add(recognizer);
          spans.add(
            TextSpan(
              text: text,
              style: TextStyle(
                color: linkColor,
                decoration: TextDecoration.underline,
              ),
              recognizer: recognizer,
            ),
          );
      }
    }
    return Text.rich(TextSpan(style: widget.style, children: spans));
  }
}
