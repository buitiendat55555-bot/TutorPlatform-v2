import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/segment_label.dart';
import 'package:tutorplatform/l10n/l10n.dart';

extension AppRoleLabel on AppRole {
  String label(AppStrings l10n) => switch (this) {
    AppRole.student => l10n.roleStudent,
    AppRole.tutor => l10n.roleTutor,
    AppRole.admin => l10n.roleAdmin,
  };
}

/// Chọn vai trò đang dùng; chỉ hiện khi tài khoản có từ hai vai trò trở lên.
/// Đổi xong chuyển tới trang chủ của vai trò mới.
class RoleSwitcher extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authControllerProvider);
    if (auth is! AuthAuthenticated || auth.roles.length < 2) {
      return const SizedBox.shrink();
    }
    final l10n = context.l10n;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        const SizedBox(height: AppSpacing.md),
        Text(
          l10n.accountSwitchRole,
          style: Theme.of(context).textTheme.labelLarge,
        ),
        const SizedBox(height: AppSpacing.sm),
        SegmentedButton<AppRole>(
          showSelectedIcon: false,
          segments: [
            for (final role in auth.roles)
              ButtonSegment(value: role, label: SegmentLabel(role.label(l10n))),
          ],
          selected: {auth.activeRole},
          onSelectionChanged: (selection) async {
            final role = selection.first;
            await ref.read(authControllerProvider.notifier).switchRole(role);
            if (context.mounted) context.go(role.homePath);
          },
        ),
      ],
    );
  }
}
