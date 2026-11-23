import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/auth/data/google_id_token_source.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/auth_layout.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Nút "Tiếp tục với Google" kèm vạch "hoặc"; ẩn khi chưa cấu hình
/// `GOOGLE_SERVER_CLIENT_ID`. Thành công thì router tự chuyển trang (giống đăng
/// nhập bằng mật khẩu).
class GoogleSignInButton extends ConsumerStatefulWidget {
  const new({this.role, super.key});

  /// Vai trò cho tài khoản mới (màn đăng ký); `null` ở màn đăng nhập.
  final AppRole? role;

  @override
  ConsumerState<GoogleSignInButton> createState() => _GoogleSignInButtonState();
}

class _GoogleSignInButtonState extends ConsumerState<GoogleSignInButton> {
  bool _busy = false;
  String? _error;

  Future<void> _tap() async {
    if (_busy) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref
          .read(authControllerProvider.notifier)
          .loginWithGoogle(role: widget.role);
    } on Object catch (e) {
      if (!mounted) return;
      setState(() => _error = errorMessage(e));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    if (!ref.watch(googleIdTokenSourceProvider).enabled) {
      return const SizedBox.shrink();
    }
    final l10n = context.l10n;
    final muted = Theme.of(context).textTheme.bodySmall
        ?.copyWith(color: context.appColors.muted);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const SizedBox(height: AppSpacing.xl),
        Row(
          children: [
            const Expanded(child: Divider()),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: AppSpacing.md),
              child: Text(l10n.googleDivider, style: muted),
            ),
            const Expanded(child: Divider()),
          ],
        ),
        const SizedBox(height: AppSpacing.lg),
        if (_error != null) ...[
          FormAlert(child: Text(_error!)),
          const SizedBox(height: AppSpacing.md),
        ],
        OutlinedButton.icon(
          onPressed: _busy ? null : _tap,
          icon: _busy
              ? const SizedBox(
                  width: 20,
                  height: 20,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              : const Icon(AppIcons.googleLogo, size: 20),
          label: Text(l10n.googleContinue),
        ),
      ],
    );
  }
}
