import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Khung các màn đăng nhập/đăng ký: cuộn được, giới hạn bề rộng, tiêu đề serif.
class AuthLayout extends StatelessWidget {
  const new({
    required this.title,
    required this.children,
    this.description,
    this.showBack = false,
    super.key,
  });

  final String title;
  final String? description;
  final bool showBack;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Scaffold(
      appBar: showBack ? AppBar() : null,
      body: SafeArea(
        child: Align(
          alignment: Alignment.topCenter,
          child: SingleChildScrollView(
            keyboardDismissBehavior: ScrollViewKeyboardDismissBehavior.onDrag,
            padding: EdgeInsets.fromLTRB(
              AppSpacing.xl,
              showBack ? AppSpacing.lg : AppSpacing.xxxl,
              AppSpacing.xl,
              AppSpacing.xl,
            ),
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 440),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    children: [
                      Icon(
                        AppIcons.bookOpenText,
                        size: 24,
                        color: theme.colorScheme.primary,
                      ),
                      const SizedBox(width: AppSpacing.sm),
                      // Wordmark serif như header web.
                      Text(
                        context.l10n.appName,
                        style: theme.textTheme.titleLarge,
                      ),
                    ],
                  ),
                  const SizedBox(height: AppSpacing.xxl),
                  Semantics(
                    header: true,
                    child: Text(title, style: theme.textTheme.headlineMedium),
                  ),
                  if (description != null) ...[
                    const SizedBox(height: AppSpacing.sm),
                    Text(
                      description!,
                      style: theme.textTheme.bodyMedium?.copyWith(
                        color: context.appColors.muted,
                      ),
                    ),
                  ],
                  const SizedBox(height: AppSpacing.xl),
                  ...children,
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// Khung thông báo lỗi/thông tin ở đầu form.
class FormAlert extends StatelessWidget {
  const new({required this.child, this.isError = true, super.key});

  final Widget child;
  final bool isError;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final color = isError ? scheme.error : context.appColors.success;
    return Semantics(
      liveRegion: true,
      child: Container(
        width: double.infinity,
        padding: const EdgeInsets.all(AppSpacing.md),
        decoration: BoxDecoration(
          color: scheme.surface,
          borderRadius: BorderRadius.circular(AppRadius.control),
          border: Border.all(color: color),
        ),
        child: DefaultTextStyle.merge(
          style: TextStyle(color: color),
          child: child,
        ),
      ),
    );
  }
}
