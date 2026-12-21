import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_transitions.dart';
import 'package:tutorplatform/core/widgets/ds/pressable.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/classroom/domain/reactions.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/media_widgets.dart';
import 'package:tutorplatform/l10n/l10n.dart';

IconData reactionIcon(ReactionKind kind) => switch (kind) {
  ReactionKind.understood => AppIcons.thumbsUp,
  ReactionKind.slowDown => AppIcons.hourglass,
  ReactionKind.raiseHand || ReactionKind.lowerHand => AppIcons.hand,
};

String reactionLabel(BuildContext context, ReactionKind kind) {
  final l10n = context.l10n;
  return switch (kind) {
    ReactionKind.understood => l10n.reactUnderstood,
    ReactionKind.slowDown => l10n.reactSlowDown,
    ReactionKind.raiseHand => l10n.reactRaiseHand,
    ReactionKind.lowerHand => l10n.reactLowerHand,
  };
}

/// Thanh phản hồi nhanh của học viên: "Đã hiểu", "Chậm lại", "Giơ tay"/"Hạ
/// tay". Rung nhẹ khi bấm.
class ReactionBar extends StatelessWidget {
  const new({
    required this.reactions,
    required this.onSend,
    this.trailing,
    super.key,
  });

  final ReactionsController reactions;
  final Future<bool> Function(ReactionKind kind) onSend;

  /// Nút thêm cuối hàng (Đợt 12, lớp nhóm: "Em chưa hiểu" dạng icon để cả
  /// thanh gọn một hàng).
  final Widget? trailing;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Semantics(
      container: true,
      label: l10n.reactBarLabel,
      child: ListenableBuilder(
        listenable: reactions,
        builder: (context, _) {
          final raised = reactions.handRaised;
          Widget button(ReactionKind kind, {bool selected = false}) => Expanded(
            child: _ReactionButton(
              icon: reactionIcon(kind),
              label: reactionLabel(context, kind),
              selected: selected,
              onTap: () async {
                unawaited(HapticFeedback.selectionClick());
                if (await onSend(kind)) reactions.sent(kind);
              },
            ),
          );
          return Row(
            children: [
              button(ReactionKind.understood),
              const SizedBox(width: AppSpacing.sm),
              button(ReactionKind.slowDown),
              const SizedBox(width: AppSpacing.sm),
              button(
                raised ? ReactionKind.lowerHand : ReactionKind.raiseHand,
                selected: raised,
              ),
              if (trailing case final t?) ...[
                const SizedBox(width: AppSpacing.sm),
                t,
              ],
            ],
          );
        },
      ),
    );
  }
}

class _ReactionButton extends StatelessWidget {
  const new({
    required this.icon,
    required this.label,
    required this.onTap,
    this.selected = false,
  });

  final IconData icon;
  final String label;
  final VoidCallback onTap;
  final bool selected;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final fg = selected ? scheme.onPrimary : scheme.primary;
    final shape = BorderRadius.circular(AppRadius.pill);
    return Semantics(
      button: true,
      selected: selected,
      label: label,
      excludeSemantics: true,
      child: Pressable(
        onTap: onTap,
        borderRadius: shape,
        pressedScale: 0.95,
        child: AnimatedContainer(
          duration: AppMotion.short,
          curve: AppMotion.emphasized,
          constraints: const BoxConstraints(minHeight: 48),
          padding: const EdgeInsets.symmetric(
            horizontal: AppSpacing.xs,
            vertical: AppSpacing.sm,
          ),
          decoration: BoxDecoration(
            color: selected ? scheme.primary : context.appColors.primarySoft,
            borderRadius: shape,
            border: Border.all(
              color: scheme.primary.withValues(alpha: selected ? 1 : 0.3),
            ),
          ),
          child: Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Icon(icon, size: 20, color: fg),
              const SizedBox(width: AppSpacing.xs),
              Flexible(
                child: Text(
                  label,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: theme.textTheme.labelMedium?.copyWith(
                    color: fg,
                    fontWeight: FontWeight.w700,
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

/// Phía gia sư: thanh "Mức hiểu bài" + dải "đang giơ tay" (chạm để hạ tay).
class UnderstandingPanel extends StatelessWidget {
  const new({
    required this.reactions,
    required this.studentName,
    required this.onLowerHand,
    this.nameOf,
    this.onLowerHandOf,
    super.key,
  });

  final ReactionsController reactions;
  final String studentName;
  final VoidCallback onLowerHand;

  /// Lớp nhóm: tên học viên theo id (dòng "… đang giơ tay" cho từng người).
  final String Function(String userId)? nameOf;

  /// Lớp nhóm: hạ tay đúng một học viên. Có giá trị ⇒ mỗi người một dòng.
  final void Function(String userId)? onLowerHandOf;

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: reactions,
      builder: (context, _) => TickingNow(
        // Trọng số giảm theo thời gian: dựng lại để thanh tự tụt dần.
        interval: const Duration(seconds: 10),
        builder: (context, _) => _panel(context),
      ),
    );
  }

  Widget _panel(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final colors = context.appColors;
    final level = reactions.level;
    final color = level == null
        ? colors.muted
        : level < 0.4
        ? scheme.error
        : level < 0.65
        ? colors.warning
        : colors.success;
    final reduce = MediaQuery.disableAnimationsOf(context);
    final valueText = level == null
        ? l10n.meterNoSignal
        : l10n.meterValue((level * 100).round());
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        if (onLowerHandOf case final lowerOf?)
          for (final id in reactions.raisedBy)
            _handRow(
              context,
              nameOf?.call(id) ?? studentName,
              () => lowerOf(id),
            )
        else if (reactions.handRaised)
          _handRow(context, studentName, onLowerHand),
        _meter(context, level, color, valueText, reduce),
      ],
    );
  }

  Widget _handRow(BuildContext context, String name, VoidCallback onLower) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final colors = context.appColors;
    return Padding(
      padding: const EdgeInsets.only(bottom: AppSpacing.sm),
      child: Material(
        color: colors.accent.withValues(alpha: 0.16),
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(AppRadius.pill),
          side: BorderSide(color: colors.accent, width: 1.5),
        ),
        child: InkWell(
          borderRadius: BorderRadius.circular(AppRadius.control),
          onTap: () {
            unawaited(HapticFeedback.selectionClick());
            onLower();
          },
          child: Padding(
            padding: const EdgeInsets.symmetric(
              horizontal: AppSpacing.md,
              vertical: AppSpacing.sm,
            ),
            child: Row(
              children: [
                const HandBadge(),
                const SizedBox(width: AppSpacing.sm),
                Expanded(
                  child: Text(
                    l10n.handRaisedBanner(name),
                    style: theme.textTheme.bodyMedium,
                  ),
                ),
                Text(
                  l10n.reactLowerHand,
                  style: theme.textTheme.labelLarge?.copyWith(
                    color: scheme.primary,
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }

  Widget _meter(
    BuildContext context,
    double? level,
    Color color,
    String valueText,
    bool reduce,
  ) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final colors = context.appColors;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Semantics(
          label: '${l10n.meterTitle}: $valueText',
          excludeSemantics: true,
          child: Row(
            children: [
              Text(l10n.meterTitle, style: theme.textTheme.labelMedium),
              const SizedBox(width: AppSpacing.md),
              // Đợt 12: chưa có tín hiệu thì không vẽ thanh rỗng, chỉ ghi chữ
              // (co lại, cắt khi chật); trước đây ô 52 dp cắt thành "Chưa…".
              if (level == null)
                Expanded(
                  child: Text(
                    l10n.meterNoSignal,
                    textAlign: TextAlign.right,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: theme.textTheme.labelMedium?.copyWith(
                      color: colors.muted,
                    ),
                  ),
                )
              else ...[
                Expanded(
                  child: ClipRRect(
                    borderRadius: BorderRadius.circular(4),
                    child: SizedBox(
                      height: 8,
                      child: Stack(
                        fit: StackFit.expand,
                        children: [
                          ColoredBox(color: scheme.outline),
                          TweenAnimationBuilder<double>(
                            tween: Tween(end: level),
                            duration: reduce
                                ? Duration.zero
                                : const Duration(milliseconds: 250),
                            curve: SoftPageTransitionsBuilder.easing,
                            builder: (context, v, _) => FractionallySizedBox(
                              alignment: Alignment.centerLeft,
                              widthFactor: v.clamp(0, 1),
                              child: ColoredBox(color: color),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
                const SizedBox(width: AppSpacing.md),
                SizedBox(
                  width: 52,
                  child: Text(
                    l10n.meterValue((level * 100).round()),
                    textAlign: TextAlign.right,
                    maxLines: 1,
                    style: theme.textTheme.labelMedium?.copyWith(
                      color: color,
                      fontFeatures: const [FontFeature.tabularFigures()],
                    ),
                  ),
                ),
              ],
            ],
          ),
        ),
        if (level != null)
          Padding(
            padding: const EdgeInsets.only(top: AppSpacing.xs),
            child: Text(
              l10n.meterCounts(
                reactions.countOf(ReactionKind.understood),
                reactions.countOf(ReactionKind.slowDown),
              ),
              style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
            ),
          ),
      ],
    );
  }
}

/// Lớp biểu tượng cảm xúc bay lên (gia sư). Chỉ animate opacity + transform;
/// giảm chuyển động ⇒ hiện tại chỗ rồi mờ đi.
class FloatingReactionsLayer extends StatefulWidget {
  const new({required this.reactions, super.key});

  final ReactionsController reactions;

  static const Duration lifetime = Duration(milliseconds: 1800);

  @override
  State<FloatingReactionsLayer> createState() => _FloatingReactionsLayerState();
}

class _FloatingReactionsLayerState extends State<FloatingReactionsLayer> {
  final List<(int, ClassReaction)> _items = [];
  StreamSubscription<ClassReaction>? _sub;
  int _seq = 0;

  @override
  void initState() {
    super.initState();
    _sub = widget.reactions.floating.listen((r) {
      if (!mounted) return;
      // Giới hạn số bong bóng cùng lúc để không che bài giảng.
      setState(() {
        if (_items.length >= 8) _items.removeAt(0);
        _items.add((_seq++, r));
      });
    });
  }

  @override
  void dispose() {
    unawaited(_sub?.cancel());
    super.dispose();
  }

  void _remove(int id) {
    if (!mounted) return;
    setState(() => _items.removeWhere((e) => e.$1 == id));
  }

  @override
  Widget build(BuildContext context) {
    return IgnorePointer(
      child: LayoutBuilder(
        builder: (context, c) => Stack(
          children: [
            for (final (i, (id, r)) in _items.indexed)
              Positioned(
                // Xuất phát trên vùng nút điều khiển video, xếp thành một cột
                // gọn sát mép phải theo thứ tự đến (Đợt 12: viên nhỏ, không
                // so le, đỡ che ô video).
                right: AppSpacing.lg,
                bottom: c.maxHeight * 0.3 + i * 40.0,
                child: _Bubble(
                  key: ValueKey(id),
                  reaction: r,
                  rise: c.maxHeight * 0.4,
                  onDone: () => _remove(id),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

class _Bubble extends StatefulWidget {
  const new({
    required this.reaction,
    required this.rise,
    required this.onDone,
    super.key,
  });

  final ClassReaction reaction;
  final double rise;
  final VoidCallback onDone;

  @override
  State<_Bubble> createState() => _BubbleState();
}

class _BubbleState extends State<_Bubble> with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: FloatingReactionsLayer.lifetime,
    // Giảm chuyển động: vẫn hiện đủ lâu để đọc (chỉ không bay lên).
    animationBehavior: AnimationBehavior.preserve,
  );

  @override
  void initState() {
    super.initState();
    unawaited(_c.forward().whenComplete(widget.onDone));
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final reduce = MediaQuery.disableAnimationsOf(context);
    final scheme = Theme.of(context).colorScheme;
    final kind = widget.reaction.kind;
    final color = switch (kind) {
      ReactionKind.understood => context.appColors.success,
      ReactionKind.slowDown => context.appColors.warning,
      _ => context.appColors.accent,
    };
    return Semantics(
      liveRegion: true,
      label: reactionLabel(context, kind),
      child: AnimatedBuilder(
        animation: _c,
        builder: (context, child) {
          final t = _c.value;
          final opacity = t < 0.7 ? 1.0 : (1 - (t - 0.7) / 0.3);
          return Opacity(
            opacity: opacity.clamp(0, 1),
            child: Transform.translate(
              offset: Offset(
                0,
                reduce ? 0 : -widget.rise * Curves.easeOut.transform(t),
              ),
              child: child,
            ),
          );
        },
        child: Container(
          padding: const EdgeInsets.symmetric(
            horizontal: AppSpacing.sm + 2,
            vertical: AppSpacing.xs + 1,
          ),
          decoration: BoxDecoration(
            color: scheme.surface.withValues(alpha: 0.92),
            borderRadius: BorderRadius.circular(AppRadius.pill),
            border: Border.all(color: color, width: 1.25),
          ),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              Icon(reactionIcon(kind), size: 16, color: color),
              const SizedBox(width: AppSpacing.xs),
              Text(
                reactionLabel(context, kind),
                style: Theme.of(context).textTheme.labelMedium,
              ),
            ],
          ),
        ),
      ),
    );
  }
}
