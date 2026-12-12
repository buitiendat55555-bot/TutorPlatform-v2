import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/core/widgets/ds/pressable.dart';
import 'package:tutorplatform/core/widgets/sketch_avatar.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Nút tròn điều khiển (mic, camera, đổi camera, loa, gác máy). 56 dp;
/// [off] = đang tắt (nền `surfaceAlt`, icon gạch chéo màu `error`, viền
/// `error`); [danger] dùng cho hành động kết thúc (nền `error`).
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

  static const double size = 56;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = context.appColors;
    final Color bg;
    final Color fg;
    final Color border;
    if (danger) {
      bg = scheme.error;
      fg = scheme.onError;
      border = scheme.error;
    } else if (off) {
      bg = colors.surfaceAlt;
      fg = scheme.error;
      border = scheme.error;
    } else {
      bg = colors.primarySoft;
      fg = scheme.primary;
      border = scheme.primary.withValues(alpha: 0.3);
    }
    final enabled = onPressed != null;
    return Semantics(
      button: true,
      enabled: enabled,
      label: label,
      child: Tooltip(
        message: label,
        child: Opacity(
          opacity: enabled ? 1 : 0.5,
          child: Pressable(
            onTap: onPressed,
            pressedScale: 0.92,
            borderRadius: BorderRadius.circular(size),
            child: Container(
              width: size,
              height: size,
              decoration: BoxDecoration(
                color: bg,
                shape: BoxShape.circle,
                border: Border.all(color: border, width: off ? 1.5 : 1),
              ),
              child: Icon(icon, color: fg, size: 26),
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

/// Khung một ô video: nền `surfaceAlt`, bo [radius], viền [borderColor]
/// (mình = `primary`, giơ tay = `accent`, còn lại = viền thường).
class VideoFrame extends StatelessWidget {
  const new({
    required this.child,
    this.radius = AppRadius.card,
    this.borderColor,
    this.borderWidth = 1,
    super.key,
  });

  final Widget child;
  final double radius;
  final Color? borderColor;
  final double borderWidth;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final br = BorderRadius.circular(radius);
    return ClipRRect(
      borderRadius: br,
      child: DecoratedBox(
        decoration: BoxDecoration(
          color: context.appColors.surfaceAlt,
          border: Border.all(
            color: borderColor ?? scheme.outline,
            width: borderWidth,
          ),
          borderRadius: br,
        ),
        child: child,
      ),
    );
  }
}

/// Nhãn tên dạng viên mờ nằm đè lên video.
class NamePill extends StatelessWidget {
  const new(this.text, {this.icon, this.iconColor, super.key});

  final String text;
  final IconData? icon;
  final Color? iconColor;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    return Container(
      padding: const EdgeInsets.symmetric(
        horizontal: AppSpacing.sm,
        vertical: AppSpacing.xs,
      ),
      decoration: BoxDecoration(
        color: scheme.surface.withValues(alpha: 0.82),
        borderRadius: BorderRadius.circular(AppRadius.pill),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (icon != null) ...[
            Icon(icon, size: 14, color: iconColor ?? scheme.onSurface),
            const SizedBox(width: AppSpacing.xs),
          ],
          Flexible(
            child: Text(
              text,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: theme.textTheme.labelSmall?.copyWith(
                color: scheme.onSurface,
                fontWeight: FontWeight.w600,
              ),
            ),
          ),
        ],
      ),
    );
  }
}

/// Huy hiệu "giơ tay" (vàng mai, icon tay) ở góc ô video.
class HandBadge extends StatelessWidget {
  const new({this.size = 28, super.key});

  final double size;

  @override
  Widget build(BuildContext context) {
    final colors = context.appColors;
    return Container(
      width: size,
      height: size,
      decoration: BoxDecoration(color: colors.accent, shape: BoxShape.circle),
      child: Icon(
        AppIcons.hand,
        size: size * 0.64,
        color: colors.accentForeground,
      ),
    );
  }
}

/// Ô video khi chưa có hình (Đợt 12): trang vở ô li + chân dung vẽ tay theo
/// tên ([SketchAvatar]) + tên viết tay + trạng thái, thay cho khối màu phẳng
/// với một chữ cái. Cỡ chân dung theo ô (lưới lớp nhóm có ô nhỏ).
class NoVideoCard extends StatelessWidget {
  const new({required this.name, this.status, this.showName = true, super.key});

  /// Họ tên thật (hạt giống của chân dung; ô của mình vẫn dùng tên thật).
  final String name;
  final String? status;

  /// Ô lớp nhóm đã có nhãn tên ở góc ⇒ không viết lại tên.
  final bool showName;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    return NotebookBackground(
      fadeBottom: false,
      margin: 14,
      child: LayoutBuilder(
        builder: (context, box) {
          final side = math.min(box.maxWidth, box.maxHeight);
          final avatar = (side * 0.42).clamp(36.0, 132.0);
          final roomy = box.maxHeight >= avatar + 72;
          return Center(
            child: SingleChildScrollView(
              physics: const NeverScrollableScrollPhysics(),
              padding: const EdgeInsets.all(AppSpacing.sm),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  SketchAvatar(
                    seed: name,
                    size: avatar,
                    radius: BorderRadius.circular(avatar * 0.28),
                  ),
                  if (showName && roomy) ...[
                    const SizedBox(height: AppSpacing.sm),
                    HandNote(
                      name,
                      size: 26,
                      textAlign: TextAlign.center,
                      maxLines: 2,
                    ),
                  ],
                  if (status case final text? when roomy) ...[
                    const SizedBox(height: AppSpacing.xs),
                    Text(
                      text,
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      textAlign: TextAlign.center,
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: colors.muted,
                      ),
                    ),
                  ],
                ],
              ),
            ),
          );
        },
      ),
    );
  }
}
