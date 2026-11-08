import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Nút tròn điều khiển (mic, camera, đổi camera, loa, gác máy). Vùng chạm
/// 48 dp; [off] = đang tắt (nền viền, gạch chéo qua icon khác); [danger] dùng
/// cho hành động kết thúc.
class RoundControl extends StatelessWidget {
  const new({
    required this.icon,
    required this.label,
    required this.onPressed,
    this.off = false,
    this.danger = false,
    super.key,
  });

  final IconData icon;
  final String label;
  final VoidCallback? onPressed;
  final bool off;
  final bool danger;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final Color bg;
    final Color fg;
    if (danger) {
      bg = scheme.error;
      fg = scheme.onError;
    } else if (off) {
      bg = scheme.surface;
      fg = scheme.onSurface;
    } else {
      bg = context.appColors.primarySoft;
      fg = scheme.primary;
    }
    return Semantics(
      button: true,
      enabled: onPressed != null,
      label: label,
      child: Tooltip(
        message: label,
        child: Material(
          color: onPressed == null ? bg.withValues(alpha: 0.5) : bg,
          shape: CircleBorder(
            side: BorderSide(color: danger ? bg : scheme.outline),
          ),
          child: InkWell(
            customBorder: const CircleBorder(),
            onTap: onPressed,
            child: SizedBox(
              width: 52,
              height: 52,
              child: Icon(icon, color: fg, size: 24),
            ),
          ),
        ),
      ),
    );
  }
}

/// Hộp giải thích TRƯỚC khi xin quyền camera/micro. `true` = đồng ý để hệ
/// thống hỏi; `false`/đóng = để sau (vẫn vào lớp được).
Future<bool> showMediaRationale(BuildContext context) async {
  final l10n = context.l10n;
  final ok = await showDialog<bool>(
    context: context,
    builder: (ctx) {
      final theme = Theme.of(ctx);
      Widget line(IconData icon, String text) => Padding(
        padding: const EdgeInsets.only(bottom: AppSpacing.sm),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Icon(icon, size: 20, color: theme.colorScheme.primary),
            const SizedBox(width: AppSpacing.md),
            Expanded(child: Text(text, style: theme.textTheme.bodyMedium)),
          ],
        ),
      );
      return AlertDialog(
        title: Text(l10n.classroomRationaleTitle),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            line(AppIcons.videoCamera, l10n.classroomRationaleCamera),
            line(AppIcons.microphone, l10n.classroomRationaleMic),
            const SizedBox(height: AppSpacing.xs),
            Text(
              l10n.classroomRationaleNote,
              style: theme.textTheme.bodySmall?.copyWith(
                color: ctx.appColors.muted,
              ),
            ),
          ],
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: Text(l10n.classroomRationaleLater),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            child: Text(l10n.classroomRationaleContinue),
          ),
        ],
      );
    },
  );
  return ok ?? false;
}
