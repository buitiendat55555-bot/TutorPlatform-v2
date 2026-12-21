import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/celebration.dart';
import 'package:tutorplatform/features/gamification/data/dto/gamification_me.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hộp chúc mừng huy hiệu mới (Đợt 17): huy chương bật lên + vòng sáng,
/// pháo giấy, tên + cách đạt. Nhiều huy hiệu ⇒ hiện cái đầu, kèm "và n khác".
Future<void> showBadgeUnlock(
  BuildContext context,
  List<GamificationBadge> badges,
) {
  assert(badges.isNotEmpty, 'needs at least one badge');
  return showDialog<void>(
    context: context,
    builder: (_) => BadgeUnlockDialog(badges: badges),
  );
}

class BadgeUnlockDialog extends StatelessWidget {
  const new({required this.badges, super.key});

  final List<GamificationBadge> badges;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final first = badges.first;
    return Dialog(
      child: ConfettiBurst(
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.xl),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Text(
                l10n.badgeUnlockTitle,
                textAlign: TextAlign.center,
                style: theme.textTheme.titleLarge,
              ),
              const SizedBox(height: AppSpacing.md),
              Semantics(
                container: true,
                image: true,
                label: l10n.badgeUnlockSemantics(first.name),
                child: ExcludeSemantics(
                  child: UnlockReveal(
                    glowColor: colors.accent,
                    delay: const Duration(milliseconds: 150),
                    child: Container(
                      width: 80,
                      height: 80,
                      decoration: BoxDecoration(
                        shape: BoxShape.circle,
                        color: colors.primarySoft,
                        border: Border.all(
                          color: theme.colorScheme.primary,
                          width: 3,
                        ),
                      ),
                      child: Icon(
                        AppIcons.medal,
                        size: 44,
                        color: theme.colorScheme.primary,
                      ),
                    ),
                  ),
                ),
              ),
              const SizedBox(height: AppSpacing.md),
              Text(
                first.name,
                textAlign: TextAlign.center,
                style: theme.textTheme.headlineSmall?.copyWith(
                  color: theme.colorScheme.primary,
                ),
              ),
              const SizedBox(height: AppSpacing.xs),
              Text(
                first.description,
                textAlign: TextAlign.center,
                style: theme.textTheme.bodyMedium?.copyWith(
                  color: colors.muted,
                ),
              ),
              if (badges.length > 1) ...[
                const SizedBox(height: AppSpacing.sm),
                Text(
                  l10n.badgeUnlockMore(badges.length - 1),
                  textAlign: TextAlign.center,
                  style: theme.textTheme.bodySmall,
                ),
              ],
              const SizedBox(height: AppSpacing.lg),
              SizedBox(
                width: double.infinity,
                child: FilledButton(
                  onPressed: () => Navigator.of(context).pop(),
                  child: Text(l10n.badgeUnlockOk),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
