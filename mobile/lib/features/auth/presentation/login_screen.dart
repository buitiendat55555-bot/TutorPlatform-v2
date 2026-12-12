import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/auth/presentation/auth_validators.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/auth_layout.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/google_sign_in_button.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/password_field.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Đăng nhập. Thành công thì `AuthController` đổi trạng thái và router tự đưa
/// tới `next` hoặc trang chủ theo vai trò (xem `computeRedirect`).
class LoginScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends ConsumerState<LoginScreen> {
  final _formKey = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _password = TextEditingController();

  bool _submitting = false;
  AppException? _error;
  bool _resending = false;
  bool _resent = false;

  @override
  void dispose() {
    _email.dispose();
    _password.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (_submitting || !_formKey.currentState!.validate()) return;
    setState(() {
      _submitting = true;
      _error = null;
      _resent = false;
    });
    try {
      await ref
          .read(authControllerProvider.notifier)
          .login(_email.text.trim(), _password.text);
    } on AppException catch (e) {
      if (!mounted) return;
      setState(() => _error = e);
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  Future<void> _resend() async {
    setState(() => _resending = true);
    try {
      await ref
          .read(authControllerProvider.notifier)
          .resendConfirmation(_email.text.trim());
      if (mounted) setState(() => _resent = true);
    } on AppException catch (e) {
      if (mounted) setState(() => _error = e);
    } finally {
      if (mounted) setState(() => _resending = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final v = AuthValidators(l10n);
    final auth = ref.watch(authControllerProvider);
    final expired = auth is AuthAnonymous && auth.sessionExpired;
    final notConfirmed = _error?.code == 'auth.email_not_confirmed';

    return AuthLayout(
      title: l10n.loginTitle,
      description: l10n.loginDescription,
      handNote: l10n.authNoteLogin,
      children: [
        Form(
          key: _formKey,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              if (expired && _error == null) ...[
                FormAlert(child: Text(l10n.sessionExpired)),
                const SizedBox(height: AppSpacing.lg),
              ],
              if (_error != null) ...[
                FormAlert(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(errorMessage(_error!)),
                      if (notConfirmed) ...[
                        const SizedBox(height: AppSpacing.md),
                        if (_resent)
                          Text(l10n.loginResendSent)
                        else
                          OutlinedButton(
                            onPressed: _resending ? null : _resend,
                            child: Text(l10n.loginResendConfirmation),
                          ),
                      ],
                    ],
                  ),
                ),
                const SizedBox(height: AppSpacing.lg),
              ],
              TextFormField(
                controller: _email,
                keyboardType: TextInputType.emailAddress,
                textInputAction: TextInputAction.next,
                autofillHints: const [AutofillHints.email],
                autocorrect: false,
                validator: v.email,
                decoration: InputDecoration(
                  labelText: l10n.fieldEmail,
                  hintText: l10n.fieldEmailHint,
                ),
              ),
              const SizedBox(height: AppSpacing.lg),
              PasswordField(
                controller: _password,
                label: l10n.fieldPassword,
                validator: v.requiredPassword,
                onSubmitted: _submit,
              ),
              Align(
                alignment: Alignment.centerRight,
                child: TextButton(
                  onPressed: () => context.push(AppRoutes.forgotPassword),
                  child: Text(l10n.loginForgot),
                ),
              ),
              const SizedBox(height: AppSpacing.sm),
              FilledButton(
                onPressed: _submitting ? null : _submit,
                child: _submitting
                    ? const SizedBox(
                        width: 20,
                        height: 20,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      )
                    : Text(l10n.loginSubmit),
              ),
            ],
          ),
        ),
        const GoogleSignInButton(),
        const SizedBox(height: AppSpacing.xl),
        Wrap(
          alignment: WrapAlignment.center,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            Text(
              l10n.loginNoAccount,
              style: Theme.of(context).textTheme.bodyMedium
                  ?.copyWith(color: context.appColors.muted),
            ),
            TextButton(
              onPressed: () => context.go(AppRoutes.register),
              child: Text(l10n.loginRegister),
            ),
          ],
        ),
      ],
    );
  }
}
