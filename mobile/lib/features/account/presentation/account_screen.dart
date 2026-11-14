import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/app_avatar.dart';
import 'package:tutorplatform/features/account/presentation/widgets/role_switcher.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_bell.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Tab Tài khoản: thông tin, đổi vai trò, đăng xuất. Chỉ phục vụ người đã
/// đăng nhập (router chuyển khách tới đăng nhập).
class AccountScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<AccountScreen> createState() => _AccountScreenState();
}

class _AccountScreenState extends ConsumerState<AccountScreen> {
  bool _signingOut = false;

  @override
  void initState() {
    super.initState();
    // Làm mới hồ sơ nền (lỗi bị bỏ qua).
    unawaited(
      Future<void>.microtask(
        () => ref.read(authControllerProvider.notifier).refreshProfile(),
      ),
    );
  }

  Future<void> _signOut() async {
    setState(() => _signingOut = true);
    await ref.read(authControllerProvider.notifier).signOut();
    if (mounted) {
      setState(() => _signingOut = false);
      context.go(AppRoutes.login);
    }
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authControllerProvider);
    final l10n = context.l10n;
    final theme = Theme.of(context);
    if (auth is! AuthAuthenticated) return const SizedBox.shrink();

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.accountTitle),
        actions: const [NotificationBell()],
      ),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.all(AppSpacing.xl),
          children: [
            Container(
              padding: const EdgeInsets.all(AppSpacing.lg),
              decoration: BoxDecoration(
                color: theme.colorScheme.surface,
                borderRadius: BorderRadius.circular(AppRadius.card),
                border: Border.all(color: theme.dividerColor),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      const AppAvatar(size: 64),
                      const SizedBox(width: AppSpacing.lg),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              auth.user.fullName,
                              style: theme.textTheme.titleLarge,
                            ),
                            const SizedBox(height: AppSpacing.xs),
                            Text(
                              auth.user.email,
                              style: theme.textTheme.bodyMedium?.copyWith(
                                color: context.appColors.muted,
                              ),
                            ),
                          ],
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: AppSpacing.lg),
                  const Divider(height: 1),
                  const SizedBox(height: AppSpacing.md),
                  Text(
                    l10n.accountCurrentRole(auth.activeRole.label(l10n)),
                    style: theme.textTheme.bodyMedium?.copyWith(
                      color: context.appColors.muted,
                    ),
                  ),
                  const RoleSwitcher(),
                ],
              ),
            ),
            const SizedBox(height: AppSpacing.xl),
            OutlinedButton.icon(
              style: OutlinedButton.styleFrom(
                foregroundColor: theme.colorScheme.error,
                minimumSize: const Size.fromHeight(48),
              ),
              onPressed: _signingOut ? null : _signOut,
              icon: const Icon(AppIcons.signOut, size: 20),
              label: Text(
                _signingOut ? l10n.accountLoggingOut : l10n.accountLogout,
              ),
            ),
          ],
        ),
      ),
    );
  }
}
