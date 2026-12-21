import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Thẻ lối vào "Trợ giảng AI" ở tab Khám phá, mở `/tro-giang` (cần đăng nhập).
/// Đợt 11: thẻ hero nền xanh bảng có mép dày — điểm nhấn lớn nhất của trang
/// chủ, nhấn mạnh AI chạy ngay trên máy.
class AiTeaserCard extends StatelessWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final on = context.appColors.heroForeground;
    final colors = context.appColors;
    return PaperCard(
      tone: PaperTone.primary,
      radius: AppRadius.hero,
      padding: const EdgeInsets.fromLTRB(
        AppSpacing.page,
        AppSpacing.page,
        AppSpacing.lg,
        AppSpacing.page,
      ),
      onTap: () => context.push(AppRoutes.aiAssistant),
      semanticLabel: l10n.aiCardTitle,
      child: Stack(
        children: [
          Positioned(
            right: 0,
            top: 0,
            child: ExcludeSemantics(
              child: Transform.rotate(
                angle: 0.2,
                child: Icon(
                  AppIcons.sparkleFill,
                  size: 44,
                  color: colors.accent,
                ),
              ),
            ),
          ),
          Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Padding(
                padding: const EdgeInsets.only(right: 56),
                child: Text(
                  l10n.aiCardTitle,
                  style: theme.textTheme.headlineSmall?.copyWith(color: on),
                ),
              ),
              const SizedBox(height: AppSpacing.xs),
              Padding(
                padding: const EdgeInsets.only(right: 40),
                child: Text(
                  l10n.aiCardSubtitle,
                  style: theme.textTheme.bodyMedium?.copyWith(color: on),
                ),
              ),
              const SizedBox(height: AppSpacing.md),
              Row(
                children: [
                  Icon(AppIcons.hardDrives, size: 16, color: on),
                  const SizedBox(width: AppSpacing.xs + 2),
                  Expanded(
                    child: Text(
                      l10n.aiCardBadge,
                      style: theme.textTheme.labelSmall?.copyWith(color: on),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: AppSpacing.lg),
              DecoratedBox(
                decoration: BoxDecoration(
                  color: theme.colorScheme.surface,
                  borderRadius: BorderRadius.circular(AppRadius.pill),
                ),
                child: Padding(
                  padding: const EdgeInsets.symmetric(
                    horizontal: AppSpacing.lg,
                    vertical: AppSpacing.sm + 2,
                  ),
                  child: Text(
                    l10n.aiOpen,
                    style: theme.textTheme.labelLarge?.copyWith(
                      color: theme.colorScheme.primary,
                    ),
                  ),
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}
