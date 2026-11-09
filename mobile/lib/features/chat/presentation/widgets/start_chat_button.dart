// `ref.exists` bị đánh dấu deprecated nhưng `provider.exist` thay thế chưa có
// trong API công khai của riverpod 3.5.
// ignore_for_file: deprecated_member_use

import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/auth/safe_next.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/features/chat/data/chat_api.dart';
import 'package:tutorplatform/features/chat/presentation/conversations_controller.dart';

/// Mở (hoặc lấy lại) hội thoại 1-1 thật rồi chuyển tới `/tin-nhan/:id`.
/// Học viên gửi [tutorId] (id hồ sơ gia sư), gia sư gửi [studentId] (id tài
/// khoản học viên). Khách ⇒ trang đăng nhập kèm `next` là [returnTo].
class StartChatButton extends ConsumerStatefulWidget {
  const new({
    required this.label,
    required this.returnTo,
    this.tutorId,
    this.studentId,
    super.key,
  });

  final String label;
  final String returnTo;
  final String? tutorId;
  final String? studentId;

  @override
  ConsumerState<StartChatButton> createState() => _StartChatButtonState();
}

class _StartChatButtonState extends ConsumerState<StartChatButton> {
  bool _busy = false;

  Future<void> _start() async {
    if (ref.read(currentUserIdProvider) == null) {
      unawaited(context.push(loginLocation(widget.returnTo)));
      return;
    }
    final messenger = ScaffoldMessenger.of(context);
    final router = GoRouter.of(context);
    setState(() => _busy = true);
    try {
      final conversation = await ref
          .read(chatRepositoryProvider)
          .start(tutorId: widget.tutorId, studentId: widget.studentId);
      if (ref.exists(conversationsProvider)) {
        ref.read(conversationsProvider.notifier).add(conversation);
      }
      unawaited(router.push('/tin-nhan/${conversation.id}'));
    } on Object catch (e) {
      messenger.showSnackBar(SnackBar(content: Text(errorMessage(e))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) => OutlinedButton.icon(
    onPressed: _busy ? null : _start,
    icon: const Icon(AppIcons.chatCircle),
    label: Text(widget.label),
  );
}
