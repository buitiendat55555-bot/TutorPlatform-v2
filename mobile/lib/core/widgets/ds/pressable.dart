import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

/// Phản hồi chạm tinh tế: thu nhỏ còn [pressedScale] trong 100 ms khi ngón tay
/// đặt xuống, bật lại khi nhấc lên. Không đổi bố cục (chỉ `transform`).
/// Giảm chuyển động ⇒ không thu nhỏ.
class Pressable extends StatefulWidget {
  const new({
    required this.child,
    this.onTap,
    this.onLongPress,
    this.pressedScale = 0.97,
    this.haptic = false,
    this.borderRadius,
    this.semanticLabel,
    super.key,
  });

  final Widget child;
  final VoidCallback? onTap;
  final VoidCallback? onLongPress;
  final double pressedScale;

  /// Rung nhẹ khi chạm (dùng cho hành động quan trọng).
  final bool haptic;
  final BorderRadius? borderRadius;
  final String? semanticLabel;

  @override
  State<Pressable> createState() => _PressableState();
}

class _PressableState extends State<Pressable> {
  bool _down = false;

  void _set(bool v) {
    if (_down != v) setState(() => _down = v);
  }

  @override
  Widget build(BuildContext context) {
    final reduce = MediaQuery.disableAnimationsOf(context);
    final enabled = widget.onTap != null || widget.onLongPress != null;
    return Semantics(
      button: enabled,
      label: widget.semanticLabel,
      child: AnimatedScale(
        scale: _down && !reduce ? widget.pressedScale : 1,
        duration: const Duration(milliseconds: 100),
        curve: Curves.easeOut,
        child: Material(
          type: MaterialType.transparency,
          child: InkWell(
            borderRadius: widget.borderRadius,
            onTap: widget.onTap == null
                ? null
                : () {
                    if (widget.haptic) unawaited(HapticFeedback.lightImpact());
                    widget.onTap!();
                  },
            onLongPress: widget.onLongPress,
            onHighlightChanged: enabled ? _set : null,
            child: widget.child,
          ),
        ),
      ),
    );
  }
}
