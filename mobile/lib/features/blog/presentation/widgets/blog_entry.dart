import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hàng "Blog" nhỏ ở tab Khám phá (khách cũng thấy) và tab Tài khoản, cùng
/// dáng với `AssignmentsEntry`; mở `/blog`.
class BlogEntry extends StatelessWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return Semantics(
      button: true,
      label: '${l10n.blogEntryTitle}. ${l10n.blogEntrySubtitle}',
      child: ExcludeSemantics(
        child: Material(
          color: theme.colorScheme.surface,
          borderRadius: BorderRadius.circular(AppRadius.card),
          child: InkWell(
            borderRadius: BorderRadius.circular(AppRadius.card),
            onTap: () => context.push(AppRoutes.blog),
            child: Container(
              constraints: const BoxConstraints(minHeight: 56),
              padding: const EdgeInsets.symmetric(
                horizontal: AppSpacing.lg,
                vertical: AppSpacing.sm,
              ),
              decoration: BoxDecoration(
                borderRadius: BorderRadius.circular(AppRadius.card),
                border: Border.all(color: theme.dividerColor),
              ),
              child: Row(
                children: [
                  Icon(
                    AppIcons.bookOpenText,
                    size: 20,
                    color: theme.colorScheme.primary,
                  ),
                  const SizedBox(width: AppSpacing.md),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          l10n.blogEntryTitle,
                          style: theme.textTheme.titleSmall,
                        ),
                        Text(
                          l10n.blogEntrySubtitle,
                          style: theme.textTheme.bodySmall?.copyWith(
                            color: context.appColors.muted,
                          ),
                        ),
                      ],
                    ),
                  ),
                  Icon(
                    AppIcons.caretRight,
                    size: 20,
                    color: context.appColors.muted,
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}
