import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Nút "Đấu trí" ở đầu tab Khám phá; chỉ học viên đang đăng nhập thấy (không
/// chiếm thêm chiều cao: nằm cạnh chuông thông báo).
class BattleEntryButton extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authControllerProvider);
    if (auth is! AuthAuthenticated || auth.activeRole != AppRole.student) {
      return const SizedBox.shrink();
    }
    return IconButton(
      tooltip: context.l10n.battleEntryTooltip,
      onPressed: () => context.push(AppRoutes.quizBattle),
      icon: const Icon(AppIcons.lightning),
    );
  }
}
