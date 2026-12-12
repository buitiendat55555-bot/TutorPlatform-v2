import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Màn chờ lúc khôi phục phiên. Mất mạng khi refresh thì phiên vẫn được giữ và
/// có nút thử lại (không bị đăng xuất oan).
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
    // Đợt 10: màn đầu tiên hội đồng thấy ⇒ có tên app + một câu giới thiệu
    // thật (không còn khung xương như nội dung bị lỗi).
    return Scaffold(
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.xl),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const Spacer(flex: 2),
              Icon(
                AppIcons.bookOpenText,
                size: 48,
                color: theme.colorScheme.primary,
              ),
              const SizedBox(height: AppSpacing.lg),
              Text(l10n.appName, style: theme.textTheme.displaySmall),
              const SizedBox(height: AppSpacing.sm),
              Text(
                l10n.splashTagline,
                style: theme.textTheme.bodyLarge?.copyWith(color: colors.muted),
              ),
              const Spacer(flex: 3),
              ClipRRect(
                borderRadius: BorderRadius.circular(2),
                child: LinearProgressIndicator(
                  minHeight: 3,
                  backgroundColor: theme.colorScheme.outline,
                  // Giảm chuyển động: thanh đứng yên thay vì chạy.
                  value: MediaQuery.disableAnimationsOf(context) ? 0.35 : null,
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
    );
  }
}
