import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

/// Phản hồi chạm: khi ngón tay đặt xuống, (1) phủ một lớp màu mờ lên TRÊN
/// nội dung (đổi màu — thấy được cả trên thẻ đục, nơi gợn sóng của `InkWell`
/// bị nền thẻ che), (2) thu nhỏ còn [pressedScale] trong 100 ms; nhấc lên thì
/// trả lại. Không đổi bố cục (chỉ `transform` + lớp phủ).
/// Giảm chuyển động ⇒ không thu nhỏ, lớp phủ hiện/tắt tức thì (vẫn có phản
/// hồi, Đợt 12).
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

  /// Độ đục lớp phủ khi nhấn (theo "state layer" của Material: 10%).
  static const double pressedOverlayOpacity = 0.10;

  /// Khoá tìm lớp phủ trong test.
  static const Key overlayKey = ValueKey('pressable-overlay');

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
    final overlay = Theme.of(context).colorScheme.onSurface
        .withValues(alpha: Pressable.pressedOverlayOpacity);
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
            child: Stack(
              fit: StackFit.passthrough,
              children: [
                widget.child,
                Positioned.fill(
                  child: IgnorePointer(
                    child: AnimatedOpacity(
                      key: Pressable.overlayKey,
                      opacity: _down ? 1 : 0,
                      duration: reduce
                          ? Duration.zero
                          : const Duration(milliseconds: 80),
                      child: DecoratedBox(
                        decoration: BoxDecoration(
                          color: overlay,
                          borderRadius: widget.borderRadius,
                        ),
                      ),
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
