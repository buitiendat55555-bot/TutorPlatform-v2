import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_transitions.dart';

/// Chuyển giữa các bước của một màn (đang tải → sẵn sàng → đang chạy → kết
/// quả) theo skill `ui-design-system` mục 7: mờ dần + trượt lên 8px, 220ms,
/// easing thương hiệu. Bước mới phải có [stageKey] khác bước cũ. Khi hệ điều
/// hành bật "giảm chuyển động" thì đổi ngay, không hiệu ứng.
class StageSwitcher extends StatelessWidget {
  const new({required this.stageKey, required this.child, super.key});

  /// Khoá của bước hiện tại (ví dụ tên enum của giai đoạn).
  final Object stageKey;
  final Widget child;

  static const duration = Duration(milliseconds: 220);

  @override
  Widget build(BuildContext context) {
    final keyed = KeyedSubtree(key: ValueKey(stageKey), child: child);
    if (MediaQuery.disableAnimationsOf(context)) return keyed;
    return AnimatedSwitcher(
      duration: duration,
      switchInCurve: SoftPageTransitionsBuilder.easing,
      switchOutCurve: Curves.easeOut,
      // Bước cũ mờ đi tại chỗ, bước mới đè lên: không nhảy bố cục. `passthrough`
      // giữ nguyên ràng buộc của cha (không nới chiều ngang ⇒ không lệch trái).
      layoutBuilder: (current, previous) => Stack(
        alignment: Alignment.topCenter,
        fit: StackFit.passthrough,
        children: [...previous, ?current],
      ),
      transitionBuilder: (child, animation) => FadeTransition(
        opacity: animation,
        child: SlideTransition(
          position: Tween<Offset>(
            begin: const Offset(0, 0.015),
            end: Offset.zero,
          ).animate(animation),
          child: child,
        ),
      ),
      child: keyed,
    );
  }
}
