import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/entry_row.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hàng "Bài tập" ở tab Tài khoản (dưới "Thành tích"), cùng dáng với
/// `LevelChip`. Tên hàng theo vai trò (Bài tập / Bài tập đã giao).
class AssignmentsEntry extends StatelessWidget {
  const new({required this.forTutor, super.key});

  final bool forTutor;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final label = forTutor
        ? l10n.assignmentsTitleTutor
        : l10n.assignmentsTitleStudent;
    return Semantics(
      button: true,
      label: label,
      child: ExcludeSemantics(
        child: EntryRow(
          icon: AppIcons.clipboardText,
          title: label,
          color: context.appColors.warning,
          onTap: () => context.push(AppRoutes.assignments),
        ),
      ),
    );
  }
}
