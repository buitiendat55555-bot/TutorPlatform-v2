import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hiện khi vai trò không khớp route (vd. học viên mở `/gia-su-cua-toi`).
class ForbiddenScreen extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authControllerProvider);
    final home = auth is AuthAuthenticated
        ? auth.activeRole.homePath
        : AppRole.student.homePath;
    final l10n = context.l10n;
    return Scaffold(
      body: SafeArea(
        child: EmptyState(
          icon: AppIcons.shieldWarning,
          title: l10n.forbiddenTitle,
          message: l10n.forbiddenBody,
          actionLabel: l10n.forbiddenHome,
          onAction: () => context.go(home),
        ),
      ),
    );
  }
}
