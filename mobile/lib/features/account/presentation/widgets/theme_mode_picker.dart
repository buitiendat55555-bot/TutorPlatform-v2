import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/theme_mode_controller.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Chọn giao diện: theo hệ thống / sáng / tối (lưu lại cho lần mở sau).
class ThemeModePicker extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final mode = ref.watch(themeModeProvider);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(l10n.accountThemeTitle, style: theme.textTheme.titleMedium),
        const SizedBox(height: AppSpacing.sm),
        SegmentedButton<ThemeMode>(
          showSelectedIcon: false,
          segments: [
            ButtonSegment(
              value: ThemeMode.system,
              icon: const Icon(AppIcons.circleHalf, size: 20),
              label: Text(l10n.accountThemeSystem),
            ),
            ButtonSegment(
              value: ThemeMode.light,
              icon: const Icon(AppIcons.sun, size: 20),
              label: Text(l10n.accountThemeLight),
            ),
            ButtonSegment(
              value: ThemeMode.dark,
              icon: const Icon(AppIcons.moon, size: 20),
              label: Text(l10n.accountThemeDark),
            ),
          ],
          selected: {mode},
          onSelectionChanged: (s) {
            unawaited(HapticFeedback.selectionClick());
            unawaited(ref.read(themeModeProvider.notifier).set(s.first));
          },
        ),
      ],
    );
  }
}
