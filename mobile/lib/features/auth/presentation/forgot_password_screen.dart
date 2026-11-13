import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/auth/presentation/auth_validators.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/auth_layout.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Quên mật khẩu: gửi email; liên kết đặt lại được mở trên trang web.
class ForgotPasswordScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<ForgotPasswordScreen> createState() =>
      _ForgotPasswordScreenState();
}

class _ForgotPasswordScreenState extends ConsumerState<ForgotPasswordScreen> {
  final _formKey = GlobalKey<FormState>();
  final _email = TextEditingController();

  bool _submitting = false;
  String? _sentTo;
  AppException? _error;

  @override
  void dispose() {
    _email.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (_submitting || !_formKey.currentState!.validate()) return;
    setState(() {
      _submitting = true;
      _error = null;
    });
    final email = _email.text.trim();
    try {
      await ref.read(authControllerProvider.notifier).forgotPassword(email);
      if (mounted) setState(() => _sentTo = email);
    } on AppException catch (e) {
      if (mounted) setState(() => _error = e);
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final sentTo = _sentTo;

    if (sentTo != null) {
      return AuthLayout(
        title: l10n.forgotSentTitle,
        showBack: true,
        children: [
          Icon(
            AppIcons.envelopeSimple,
            size: 40,
            color: theme.colorScheme.primary,
          ),
          const SizedBox(height: AppSpacing.lg),
          Text(l10n.forgotSentBody(sentTo), style: theme.textTheme.bodyLarge),
          const SizedBox(height: AppSpacing.xl),
          FilledButton(
            onPressed: () => context.go(AppRoutes.login),
            child: Text(l10n.forgotBackToLogin),
          ),
        ],
      );
    }

    return AuthLayout(
      title: l10n.forgotTitle,
      description: l10n.forgotDescription,
      showBack: true,
      children: [
        Form(
          key: _formKey,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              if (_error != null) ...[
                FormAlert(child: Text(errorMessage(_error!))),
                const SizedBox(height: AppSpacing.lg),
              ],
              TextFormField(
                controller: _email,
                keyboardType: TextInputType.emailAddress,
                textInputAction: TextInputAction.done,
                autofillHints: const [AutofillHints.email],
                autocorrect: false,
                onFieldSubmitted: (_) => _submit(),
                validator: AuthValidators(l10n).email,
                decoration: InputDecoration(
                  labelText: l10n.fieldEmail,
                  hintText: l10n.fieldEmailHint,
                ),
              ),
              const SizedBox(height: AppSpacing.xl),
              FilledButton(
                onPressed: _submitting ? null : _submit,
                child: _submitting
                    ? const SizedBox(
                        width: 20,
                        height: 20,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      )
                    : Text(l10n.forgotSubmit),
              ),
            ],
          ),
        ),
      ],
    );
  }
}
