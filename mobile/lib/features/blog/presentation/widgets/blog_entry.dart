import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/entry_row.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hàng "Blog" nhỏ ở tab Khám phá (khách cũng thấy) và tab Tài khoản, cùng
/// dáng với `AssignmentsEntry`; mở `/blog`.
class BlogEntry extends StatelessWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Semantics(
      button: true,
      label: '${l10n.blogEntryTitle}. ${l10n.blogEntrySubtitle}',
      child: ExcludeSemantics(
        child: EntryRow(
          icon: AppIcons.bookOpenText,
          title: l10n.blogEntryTitle,
          subtitle: l10n.blogEntrySubtitle,
          color: context.appColors.ink,
          onTap: () => context.push(AppRoutes.blog),
        ),
      ),
    );
  }
}
