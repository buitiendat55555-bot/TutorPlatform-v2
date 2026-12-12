import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/brand_logo.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Màn chờ lúc khôi phục phiên — màn đầu tiên hội đồng thấy. Đợt 11: cả màn là
/// một trang vở ô li; logo lớn "đóng dấu" vào (phóng nhẹ + hiện dần một lần),
/// tên app, khẩu hiệu viết tay mực tím, thanh tiến trình bo tròn.
/// Mất mạng khi refresh thì phiên vẫn được giữ và có nút thử lại (không bị
/// đăng xuất oan).
class SplashScreen extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authControllerProvider);
    final l10n = context.l10n;

    if (auth is AuthUnknown && auth.offline) {
      return Scaffold(
        body: SafeArea(
          child: EmptyState(
            icon: AppIcons.wifiSlash,
            title: l10n.sessionOfflineTitle,
            message: l10n.sessionOfflineBody,
            actionLabel: l10n.commonRetry,
            onAction: () => ref.read(authControllerProvider.notifier).restore(),
          ),
        ),
      );
    }

    final theme = Theme.of(context);
    final colors = context.appColors;
    final reduce = MediaQuery.disableAnimationsOf(context);
    return Scaffold(
      body: NotebookBackground(
        margin: 28,
        fadeBottom: false,
        child: SafeArea(
          child: Padding(
            padding: const EdgeInsets.fromLTRB(
              AppSpacing.xxl + 12,
              AppSpacing.xl,
              AppSpacing.xl,
              AppSpacing.xl,
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Spacer(flex: 2),
                TweenAnimationBuilder<double>(
                  tween: Tween(begin: reduce ? 1 : 0, end: 1),
                  duration: AppMotion.celebrate,
                  curve: Curves.easeOutBack,
                  builder: (context, t, child) => Opacity(
                    opacity: t.clamp(0, 1),
                    child: Transform.scale(
                      scale: 0.8 + 0.2 * t,
                      alignment: Alignment.bottomLeft,
                      child: child,
                    ),
                  ),
                  child: const BrandMark(size: 88),
                ),
                const SizedBox(height: AppSpacing.xl),
                Text(l10n.appName, style: theme.textTheme.displayMedium),
                const SizedBox(height: AppSpacing.sm),
                HandNote(l10n.brandSlogan, size: 28),
                const SizedBox(height: AppSpacing.lg),
                ConstrainedBox(
                  constraints: const BoxConstraints(maxWidth: 320),
                  child: Text(
                    l10n.splashTagline,
                    style: theme.textTheme.bodyLarge?.copyWith(
                      color: colors.muted,
                    ),
                  ),
                ),
                const Spacer(flex: 3),
                ClipRRect(
                  borderRadius: BorderRadius.circular(AppRadius.pill),
                  child: LinearProgressIndicator(
                    minHeight: 6,
                    backgroundColor: colors.surfaceAlt,
                    // Giảm chuyển động: thanh đứng yên thay vì chạy.
                    value: reduce ? 0.35 : null,
                  ),
                ),
                const SizedBox(height: AppSpacing.md),
                Semantics(
                  liveRegion: true,
                  child: Text(
                    l10n.sessionChecking,
                    style: theme.textTheme.bodyMedium?.copyWith(
                      color: colors.muted,
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
