import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/pressable.dart';

enum PaperTone {
  /// Thẻ thường: nền surface, viền 1px.
  plain,

  /// Thẻ quan trọng: thêm "mép dày" 3px phía dưới như nhãn vở dán.
  raised,

  /// Thẻ nhấn: nền `primarySoft`, mép màu primary nhạt.
  soft,

  /// Thẻ hero: nền `primary`, chữ `onPrimary`, mép `primaryStrong`.
  primary,

  /// Vùng lõm: nền `surfaceAlt`, không viền.
  sunken,
}

/// Thẻ giấy (docs/design/DINH-HUONG-GIAO-DIEN.md mục 5): viền 1px + mép dày
/// thay cho bóng mờ. [onTap] ⇒ có phản hồi chạm (thu nhỏ nhẹ).
class PaperCard extends StatelessWidget {
  const new({
    required this.child,
    this.tone = PaperTone.plain,
    this.padding = const EdgeInsets.all(AppSpacing.lg),
    this.radius = AppRadius.card,
    this.onTap,
    this.semanticLabel,
    this.clip = false,
    super.key,
  });

  final Widget child;
  final PaperTone tone;
  final EdgeInsetsGeometry padding;
  final double radius;
  final VoidCallback? onTap;
  final String? semanticLabel;

  /// Cắt nội dung theo bo góc (ảnh tràn mép).
  final bool clip;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = context.appColors;
    final (bg, border, edge) = switch (tone) {
      PaperTone.plain => (scheme.surface, scheme.outline, 0.0),
      PaperTone.raised => (scheme.surface, scheme.outline, AppRadius.edge),
      PaperTone.soft => (
        colors.primarySoft,
        scheme.primary.withValues(alpha: 0.25),
        AppRadius.edge,
      ),
      PaperTone.primary => (
        scheme.primary,
        colors.primaryStrong,
        AppRadius.edge,
      ),
      PaperTone.sunken => (colors.surfaceAlt, Colors.transparent, 0.0),
    };
    final br = BorderRadius.circular(radius);
    Widget content = Padding(padding: padding, child: child);
    if (tone == PaperTone.primary) {
      content = DefaultTextStyle.merge(
        style: TextStyle(color: scheme.onPrimary),
        child: IconTheme.merge(
          data: IconThemeData(color: scheme.onPrimary),
          child: content,
        ),
      );
    }
    if (clip) content = ClipRRect(borderRadius: br, child: content);
    final decorated = DecoratedBox(
      decoration: BoxDecoration(
        color: bg,
        borderRadius: br,
        border: Border(
          top: BorderSide(color: border),
          left: BorderSide(color: border),
          right: BorderSide(color: border),
          bottom: BorderSide(color: border, width: 1 + edge),
        ),
      ),
      child: content,
    );
    if (onTap == null) {
      return semanticLabel == null
          ? decorated
          : Semantics(label: semanticLabel, child: decorated);
    }
    return Pressable(
      onTap: onTap,
      borderRadius: br,
      semanticLabel: semanticLabel,
      pressedScale: 0.98,
      child: decorated,
    );
  }
}
