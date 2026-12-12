import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/entry_row.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hàng "Lớp học nhóm" ở tab Tài khoản, cùng dáng với `AssignmentsEntry`;
/// mở `/lop-nhom` (học viên đặt chỗ, gia sư mở lớp).
class GroupClassesEntry extends StatelessWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final label = l10n.groupClassesTitle;
    return Semantics(
      button: true,
      label: label,
      child: ExcludeSemantics(
        child: EntryRow(
          icon: AppIcons.usersThree,
          title: label,
          color: context.appColors.ink,
          onTap: () => context.push(AppRoutes.groupClasses),
        ),
      ),
    );
  }
}
