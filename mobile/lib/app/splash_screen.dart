import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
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

    return Scaffold(
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.xl),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const SizedBox(height: AppSpacing.huge),
              Icon(
                AppIcons.bookOpenText,
                size: 40,
                color: Theme.of(context).colorScheme.primary,
              ),
              const SizedBox(height: AppSpacing.xl),
              const Skeleton(width: 200, height: 28),
              const SizedBox(height: AppSpacing.md),
              const Skeleton(height: 14),
              const SizedBox(height: AppSpacing.sm),
              const Skeleton(width: 240, height: 14),
              const Spacer(),
              Semantics(
                liveRegion: true,
                child: Text(
                  l10n.sessionChecking,
                  style: Theme.of(context).textTheme.bodyMedium
                      ?.copyWith(color: context.appColors.muted),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
