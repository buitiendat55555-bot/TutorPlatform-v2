import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// "Hỏi trợ giảng về buổi này": tạo cuộc trò chuyện gắn `bookingId` rồi mở
/// `/tro-giang/:id`.
class AskAssistantButton extends ConsumerStatefulWidget {
  const new({required this.bookingId, super.key});

  final String bookingId;

  @override
  ConsumerState<AskAssistantButton> createState() => _AskAssistantButtonState();
}

class _AskAssistantButtonState extends ConsumerState<AskAssistantButton> {
  bool _busy = false;

  Future<void> _start() async {
    final messenger = ScaffoldMessenger.of(context);
    final router = GoRouter.of(context);
    setState(() => _busy = true);
    try {
      final c = await ref
          .read(aiRepositoryProvider)
          .createConversation(bookingId: widget.bookingId);
      ref.invalidate(aiConversationsProvider);
      unawaited(router.push('/tro-giang/${c.id}'));
    } on Object catch (e) {
      messenger.showSnackBar(SnackBar(content: Text(errorMessage(e))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) => OutlinedButton.icon(
    onPressed: _busy ? null : _start,
    icon: const Icon(AppIcons.sparkle),
    label: Text(context.l10n.aiAskAboutBooking),
  );
}
