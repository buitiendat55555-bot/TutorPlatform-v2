import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/auth_layout.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Sau khi đăng ký: hướng dẫn mở liên kết xác nhận trong email (trang web xử
/// lý việc xác nhận), kèm nút gửi lại.
class CheckEmailScreen extends ConsumerStatefulWidget {
  const new({required this.email, this.confirmed = false, super.key});

  final String email;

  /// Máy chủ đã tự xác nhận email: chỉ cần đăng nhập.
  final bool confirmed;

  @override
  ConsumerState<CheckEmailScreen> createState() => _CheckEmailScreenState();
}

class _CheckEmailScreenState extends ConsumerState<CheckEmailScreen> {
  bool _sending = false;
  bool _sent = false;
  AppException? _error;

  Future<void> _resend() async {
    setState(() {
      _sending = true;
      _error = null;
      _sent = false;
    });
    try {
      await ref
          .read(authControllerProvider.notifier)
          .resendConfirmation(widget.email);
      if (mounted) setState(() => _sent = true);
    } on AppException catch (e) {
      if (mounted) setState(() => _error = e);
    } finally {
      if (mounted) setState(() => _sending = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    if (widget.confirmed) {
      return AuthLayout(
        title: l10n.accountReadyTitle,
        illustration: IllustrationKind.trophy,
        children: [
          Text(
            l10n.accountReadyBody(widget.email),
            style: theme.textTheme.bodyLarge,
          ),
          const SizedBox(height: AppSpacing.xl),
          FilledButton(
            onPressed: () => context.go(AppRoutes.login),
            child: Text(l10n.registerLogin),
          ),
        ],
      );
    }
    return AuthLayout(
      title: l10n.checkEmailTitle,
      children: [
        Icon(
          AppIcons.envelopeSimple,
          size: 40,
          color: theme.colorScheme.primary,
        ),
        const SizedBox(height: AppSpacing.lg),
        Text(
          l10n.checkEmailBody(widget.email),
          style: theme.textTheme.bodyLarge,
        ),
        const SizedBox(height: AppSpacing.md),
        Text(
          l10n.checkEmailNote,
          style: theme.textTheme.bodyMedium?.copyWith(
            color: context.appColors.muted,
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        if (_sent) ...[
          FormAlert(isError: false, child: Text(l10n.checkEmailResent)),
          const SizedBox(height: AppSpacing.lg),
        ],
        if (_error != null) ...[
          FormAlert(child: Text(errorMessage(_error!))),
          const SizedBox(height: AppSpacing.lg),
        ],
        OutlinedButton(
          onPressed: _sending ? null : _resend,
          child: Text(l10n.checkEmailResend),
        ),
        const SizedBox(height: AppSpacing.md),
        FilledButton(
          onPressed: () => context.go(AppRoutes.login),
          child: Text(l10n.checkEmailBackToLogin),
        ),
      ],
    );
  }
}
