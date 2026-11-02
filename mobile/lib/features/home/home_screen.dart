import 'package:flutter/material.dart';
import 'package:tutorplatform/core/l10n/strings_vi.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Màn hình khung giai đoạn 0: chưa có dữ liệu nên chỉ giới thiệu ứng dụng.
class HomeScreen extends StatelessWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final textTheme = theme.textTheme;

    return Scaffold(
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.fromLTRB(
            AppSpacing.xl,
            AppSpacing.huge,
            AppSpacing.xl,
            AppSpacing.xl,
          ),
          children: [
            Align(
              alignment: Alignment.centerLeft,
              child: Icon(
                AppIcons.bookOpenText,
                size: 40,
                color: theme.colorScheme.primary,
              ),
            ),
            const SizedBox(height: AppSpacing.xl),
            Text(StringsVi.appName, style: textTheme.displaySmall),
            const SizedBox(height: AppSpacing.md),
            ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 480),
              child: Text(
                StringsVi.homeTagline,
                style: textTheme.bodyLarge?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
            ),
            const SizedBox(height: AppSpacing.xxl),
            Align(
              alignment: Alignment.centerLeft,
              child: FilledButton.icon(
                onPressed: () => ScaffoldMessenger.of(context).showSnackBar(
                  const SnackBar(content: Text(StringsVi.homeComingSoon)),
                ),
                icon: const Icon(AppIcons.magnifyingGlass, size: 20),
                label: const Text(StringsVi.homeFindTutor),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
