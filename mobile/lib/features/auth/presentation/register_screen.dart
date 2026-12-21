import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';
import 'package:tutorplatform/features/auth/presentation/auth_validators.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/auth_layout.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/google_sign_in_button.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/password_field.dart';
import 'package:tutorplatform/features/auth/presentation/widgets/role_card.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Đăng ký: chọn Học viên/Gia sư, họ tên, email, mật khẩu. Lỗi theo trường
/// của server được đổ vào đúng ô nhập.
class RegisterScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<RegisterScreen> createState() => _RegisterScreenState();
}

class _RegisterScreenState extends ConsumerState<RegisterScreen> {
  final _formKey = GlobalKey<FormState>();
  final _fullName = TextEditingController();
  final _email = TextEditingController();
  final _password = TextEditingController();

  AppRole _role = AppRole.student;
  bool _submitting = false;
  AppException? _error;

  /// Lỗi theo trường từ server; xoá khi người dùng sửa lại trường đó.
  final Map<String, String> _serverErrors = {};

  @override
  void dispose() {
    _fullName.dispose();
    _email.dispose();
    _password.dispose();
    super.dispose();
  }

  void _clearServerError(String field) {
    if (_serverErrors.remove(field) != null) {
      _formKey.currentState?.validate();
    }
  }

  Future<void> _submit() async {
    _serverErrors.clear();
    if (_submitting || !_formKey.currentState!.validate()) return;
    setState(() {
      _submitting = true;
      _error = null;
    });
    final email = _email.text.trim();
    try {
      final confirmed = await ref
          .read(authControllerProvider.notifier)
          .register(
            email: email,
            password: _password.text,
            fullName: _fullName.text.trim(),
            role: _role,
          );
      if (!mounted) return;
      context.go(
        '${AppRoutes.checkEmail}?email=${Uri.encodeQueryComponent(email)}'
        '${confirmed ? '&confirmed=1' : ''}',
      );
    } on AppException catch (e) {
      if (!mounted) return;
      for (final field in const ['email', 'password', 'fullName']) {
        final message = e.fieldError(field);
        if (message != null) _serverErrors[field] = message;
      }
      setState(() => _error = _serverErrors.isEmpty ? e : null);
      // Email đã dùng là lỗi nghiệp vụ, hiện ngay ở ô email.
      if (e.code == 'auth.email_taken') {
        _serverErrors['email'] = errorMessage(e);
        setState(() => _error = null);
      }
      _formKey.currentState?.validate();
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final v = AuthValidators(l10n);
    final theme = Theme.of(context);

    return AuthLayout(
      title: l10n.registerTitle,
      description: l10n.registerDescription,
      showBack: true,
      handNote: l10n.authNoteRegister,
      illustration: IllustrationKind.book,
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
              Text(l10n.registerRoleLegend, style: theme.textTheme.labelLarge),
              const SizedBox(height: AppSpacing.sm),
              RoleCard(
                title: l10n.registerRoleStudent,
                body: l10n.registerRoleStudentBody,
                selected: _role == AppRole.student,
                onTap: () => setState(() => _role = AppRole.student),
              ),
              const SizedBox(height: AppSpacing.sm),
              RoleCard(
                title: l10n.registerRoleTutor,
                body: l10n.registerRoleTutorBody,
                selected: _role == AppRole.tutor,
                onTap: () => setState(() => _role = AppRole.tutor),
              ),
              const SizedBox(height: AppSpacing.lg),
              TextFormField(
                controller: _fullName,
                textInputAction: TextInputAction.next,
                textCapitalization: TextCapitalization.words,
                autofillHints: const [AutofillHints.name],
                onChanged: (_) => _clearServerError('fullName'),
                validator: (value) =>
                    _serverErrors['fullName'] ?? v.fullName(value),
                decoration: InputDecoration(
                  labelText: l10n.fieldFullName,
                  hintText: l10n.fieldFullNameHint,
                ),
              ),
              const SizedBox(height: AppSpacing.lg),
              TextFormField(
                controller: _email,
                keyboardType: TextInputType.emailAddress,
                textInputAction: TextInputAction.next,
                autofillHints: const [AutofillHints.email],
                autocorrect: false,
                onChanged: (_) => _clearServerError('email'),
                validator: (value) => _serverErrors['email'] ?? v.email(value),
                decoration: InputDecoration(
                  labelText: l10n.fieldEmail,
                  hintText: l10n.fieldEmailHint,
                ),
              ),
              const SizedBox(height: AppSpacing.lg),
              PasswordField(
                controller: _password,
                label: l10n.fieldPassword,
                helperText: l10n.fieldPasswordHint,
                autofillHints: const [AutofillHints.newPassword],
                validator: (value) =>
                    _serverErrors['password'] ?? v.newPassword(value),
                onChanged: (_) => _clearServerError('password'),
                onSubmitted: _submit,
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
                    : Text(l10n.registerSubmit),
              ),
            ],
          ),
        ),
        GoogleSignInButton(role: _role),
        const SizedBox(height: AppSpacing.xl),
        Wrap(
          alignment: WrapAlignment.center,
          crossAxisAlignment: WrapCrossAlignment.center,
          children: [
            Text(
              l10n.registerHasAccount,
              style: theme.textTheme.bodyMedium?.copyWith(
                color: context.appColors.muted,
              ),
            ),
            TextButton(
              onPressed: () => context.go(AppRoutes.login),
              child: Text(l10n.registerLogin),
            ),
          ],
        ),
      ],
    );
  }
}
