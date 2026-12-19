import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/app_avatar.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
import 'package:tutorplatform/features/account/domain/avatar_rules.dart';
import 'package:tutorplatform/features/account/presentation/widgets/role_switcher.dart';
import 'package:tutorplatform/features/account/presentation/widgets/theme_mode_picker.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/assignments_entry.dart';
import 'package:tutorplatform/features/blog/presentation/widgets/blog_entry.dart';
import 'package:tutorplatform/features/chat/data/attachment_services.dart';
import 'package:tutorplatform/features/gamification/presentation/widgets/level_chip.dart';
import 'package:tutorplatform/features/group_classes/presentation/widgets/group_classes_entry.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_bell.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Tab Tài khoản: thông tin, đổi vai trò, đăng xuất. Chỉ phục vụ người đã
/// đăng nhập (router chuyển khách tới đăng nhập).
class AccountScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<AccountScreen> createState() => _AccountScreenState();
}

class _AccountScreenState extends ConsumerState<AccountScreen> {
  bool _signingOut = false;
  bool _avatarBusy = false;
  String? _avatarError;
  Map<String, String>? _avatarHeaders;

  @override
  void initState() {
    super.initState();
    // Làm mới hồ sơ nền (lỗi bị bỏ qua).
    unawaited(
      Future<void>.microtask(
        () => ref.read(authControllerProvider.notifier).refreshProfile(),
      ),
    );
    unawaited(_loadAvatarHeaders());
  }

  /// Ảnh tài khoản (`/api/users/{id}/avatar`) cần đăng nhập.
  Future<void> _loadAvatarHeaders() async {
    try {
      final token = await ref.read(tokenRefresherProvider).validAccessToken();
      if (mounted && token != null) {
        setState(() => _avatarHeaders = {'Authorization': 'Bearer $token'});
      }
    } on Object {
      // Không có token: hiện hình mặc định.
    }
  }

  Future<void> _changeAvatar() async {
    final l10n = context.l10n;
    final picker = ref.read(attachmentPickerProvider);
    final controller = ref.read(authControllerProvider.notifier);
    setState(() => _avatarError = null);
    try {
      final picked = await picker.pickImage();
      if (picked == null) return;
      final problem = validateAvatar(picked.name, picked.size);
      if (problem != null) {
        setState(() {
          _avatarError = switch (problem) {
            AvatarProblem.type => l10n.accountAvatarBadType,
            AvatarProblem.tooLarge => l10n.accountAvatarTooLarge,
            AvatarProblem.empty => l10n.accountAvatarEmpty,
          };
        });
        return;
      }
      final bytes = await picked.read();
      if (!mounted) return;
      setState(() => _avatarBusy = true);
      await controller.changeAvatar(bytes, picked.name);
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(l10n.accountAvatarUpdated)));
    } on Object catch (e) {
      if (mounted) setState(() => _avatarError = errorMessage(e));
    } finally {
      if (mounted) setState(() => _avatarBusy = false);
    }
  }

  Future<void> _removeAvatar() async {
    final l10n = context.l10n;
    setState(() {
      _avatarBusy = true;
      _avatarError = null;
    });
    try {
      await ref.read(authControllerProvider.notifier).removeAvatar();
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(l10n.accountAvatarRemoved)));
    } on Object catch (e) {
      if (mounted) setState(() => _avatarError = errorMessage(e));
    } finally {
      if (mounted) setState(() => _avatarBusy = false);
    }
  }

  Future<void> _signOut() async {
    setState(() => _signingOut = true);
    await ref.read(authControllerProvider.notifier).signOut();
    if (mounted) {
      setState(() => _signingOut = false);
      context.go(AppRoutes.login);
    }
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authControllerProvider);
    final l10n = context.l10n;
    final theme = Theme.of(context);
    if (auth is! AuthAuthenticated) return const SizedBox.shrink();

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.accountTitle),
        actions: const [NotificationBell()],
      ),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.only(bottom: AppSpacing.xl),
          children: [
            // Đợt 11: đầu trang là dải giấy ô li như trang chủ; ảnh lớn hơn.
            NotebookBackground(
              child: Padding(
                padding: const EdgeInsets.fromLTRB(
                  AppSpacing.page,
                  AppSpacing.sm,
                  AppSpacing.page,
                  AppSpacing.lg,
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        AppAvatar(
                          size: 80,
                          semanticLabel: auth.user.fullName,
                          imageUrl: auth.user.avatarUrl,
                          headers: _avatarHeaders,
                        ),
                        const SizedBox(width: AppSpacing.lg),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                auth.user.fullName,
                                style: theme.textTheme.headlineSmall,
                              ),
                              const SizedBox(height: AppSpacing.xs),
                              Text(
                                // Đợt 17: email dài chỉ ngắt trước "@", không
                                // ngắt giữa tên miền (sau dấu chấm).
                                breakableEmail(auth.user.email),
                                style: theme.textTheme.bodyMedium?.copyWith(
                                  color: context.appColors.muted,
                                ),
                              ),
                              const SizedBox(height: AppSpacing.sm),
                              // Đợt 12: vai trò là nhãn, không phải ô nhập.
                              RoleChip(label: auth.activeRole.label(l10n)),
                            ],
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: AppSpacing.md),
                    Wrap(
                      spacing: AppSpacing.sm,
                      children: [
                        OutlinedButton(
                          onPressed: _avatarBusy ? null : _changeAvatar,
                          child: Text(
                            _avatarBusy
                                ? l10n.accountAvatarBusy
                                : auth.user.avatarUrl == null
                                ? l10n.accountAvatarAdd
                                : l10n.accountAvatarChange,
                          ),
                        ),
                        if (auth.user.avatarUrl != null)
                          TextButton(
                            onPressed: _avatarBusy ? null : _removeAvatar,
                            child: Text(l10n.accountAvatarRemove),
                          ),
                      ],
                    ),
                    if (_avatarError != null)
                      Padding(
                        padding: const EdgeInsets.only(top: AppSpacing.sm),
                        child: Text(
                          _avatarError!,
                          style: theme.textTheme.bodySmall?.copyWith(
                            color: theme.colorScheme.error,
                          ),
                        ),
                      ),
                  ],
                ),
              ),
            ),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: AppSpacing.page),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  // Chỉ tài khoản có hai vai trò mới thấy ô chuyển vai trò.
                  if (auth.roles.length > 1) ...[
                    const PaperCard(child: RoleSwitcher()),
                    const SizedBox(height: AppSpacing.lg),
                  ],
                  const ThemeModePicker(),
                  const SizedBox(height: AppSpacing.lg),
                  const LevelChip(),
                  const SizedBox(height: AppSpacing.sm),
                  AssignmentsEntry(forTutor: auth.activeRole == AppRole.tutor),
                  const SizedBox(height: AppSpacing.sm),
                  const GroupClassesEntry(),
                  const SizedBox(height: AppSpacing.sm),
                  const BlogEntry(),
                  const SizedBox(height: AppSpacing.xl),
                  OutlinedButton.icon(
                    style: OutlinedButton.styleFrom(
                      foregroundColor: theme.colorScheme.error,
                      minimumSize: const Size.fromHeight(48),
                    ),
                    onPressed: _signingOut ? null : _signOut,
                    icon: const Icon(AppIcons.signOut, size: 20),
                    label: Text(
                      _signingOut ? l10n.accountLoggingOut : l10n.accountLogout,
                    ),
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

/// Email hiển thị: cho phép xuống dòng trước "@" (U+200B), cấm xuống dòng sau
/// dấu chấm của tên miền (U+2060) — tránh "…tutorplatform.\nlocal".
String breakableEmail(String email) {
  final at = email.indexOf('@');
  if (at <= 0) return email;
  final domain = email.substring(at + 1).replaceAll('.', '.⁠');
  return '${email.substring(0, at)}​@$domain';
}
