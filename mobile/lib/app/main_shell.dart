import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_providers.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_transitions.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Thứ tự nhánh của `StatefulShellRoute` trong router.
abstract final class ShellBranch {
  static const explore = 0;
  static const studentSchedule = 1;
  static const tutorHome = 2;
  static const tutorSchedule = 3;
  static const messages = 4;
  static const wallet = 5;
  static const account = 6;

  /// 5 tab của học viên (và khách).
  static const List<int> student = [
    explore,
    studentSchedule,
    messages,
    wallet,
    account,
  ];

  /// 5 tab của gia sư.
  static const List<int> tutor = [
    tutorHome,
    tutorSchedule,
    messages,
    wallet,
    account,
  ];
}

/// Khung chính: thanh điều hướng dưới 5 tab theo vai trò, giữ trạng thái từng
/// tab. Khách thấy tab học viên; chạm tab cần đăng nhập sẽ được đưa tới đăng
/// nhập kèm `next`.
class MainShell extends ConsumerWidget {
  const new({required this.navigationShell, super.key});

  final StatefulNavigationShell navigationShell;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authControllerProvider);
    // Hub chat chỉ mở khi đang ở tab Tin nhắn (khung chat tự giữ hub riêng),
    // để server vẫn tạo thông báo NewMessage lúc người dùng không xem chat.
    if (auth is AuthAuthenticated &&
        navigationShell.currentIndex == ShellBranch.messages) {
      ref.watch(hubLeaseProvider(HubName.chat));
    }
    final isTutor =
        auth is AuthAuthenticated && auth.activeRole == AppRole.tutor;
    final branches = isTutor ? ShellBranch.tutor : ShellBranch.student;
    final l10n = context.l10n;

    final labels = isTutor
        ? [
            l10n.navTutorOverview,
            l10n.navTutorSchedule,
            l10n.navMessages,
            l10n.navWallet,
            l10n.navAccount,
          ]
        : [
            l10n.navExplore,
            l10n.navSchedule,
            l10n.navMessages,
            l10n.navWallet,
            l10n.navAccount,
          ];
    // [học viên, gia sư]; mục đang chọn dùng bản tô đặc (Đợt 11).
    const icons = [
      [AppIcons.compass, AppIcons.chalkboardTeacher],
      [AppIcons.calendarBlank, AppIcons.calendarBlank],
      [AppIcons.chatCircle, AppIcons.chatCircle],
      [AppIcons.wallet, AppIcons.wallet],
      [AppIcons.userCircle, AppIcons.userCircle],
    ];
    const selectedIcons = [
      [AppIcons.compassFill, AppIcons.chalkboardTeacherFill],
      [AppIcons.calendarBlankFill, AppIcons.calendarBlankFill],
      [AppIcons.chatCircleFill, AppIcons.chatCircleFill],
      [AppIcons.walletFill, AppIcons.walletFill],
      [AppIcons.userCircleFill, AppIcons.userCircleFill],
    ];

    final selected = branches.indexOf(navigationShell.currentIndex);
    return Scaffold(
      body: TabFadeThrough(
        index: navigationShell.currentIndex,
        child: navigationShell,
      ),
      bottomNavigationBar: MediaQuery.withClampedTextScaling(
        // Nhãn tab dài "Khám phá"/"Tài khoản" vỡ ở 360 dp với chữ 1.3x.
        maxScaleFactor: 1.1,
        child: NavigationBar(
          height: 68,
          selectedIndex: selected < 0 ? 0 : selected,
          labelBehavior: NavigationDestinationLabelBehavior.alwaysShow,
          onDestinationSelected: (i) {
            unawaited(HapticFeedback.selectionClick());
            navigationShell.goBranch(
              branches[i],
              initialLocation: branches[i] == navigationShell.currentIndex,
            );
          },
          destinations: [
            for (var i = 0; i < branches.length; i++)
              NavigationDestination(
                icon: Icon(icons[i][isTutor ? 1 : 0]),
                selectedIcon: Icon(selectedIcons[i][isTutor ? 1 : 0]),
                label: labels[i],
              ),
          ],
        ),
      ),
    );
  }
}
