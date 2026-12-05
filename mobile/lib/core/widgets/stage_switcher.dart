import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_transitions.dart';

/// Chuyển giữa các bước của một màn (đang tải → sẵn sàng → đang chạy → kết
/// quả) theo skill `ui-design-system` mục 7: mờ dần + nâng lên [rise] px,
/// [duration], easing thương hiệu. Bước mới phải có [stageKey] khác bước cũ.
/// Bước đang rời đi không nhận chạm. Khi hệ điều hành bật "giảm chuyển động"
/// thì đổi ngay, không hiệu ứng.
class StageSwitcher extends StatelessWidget {
  const new({required this.stageKey, required this.child, super.key});

  /// Khoá của bước hiện tại (ví dụ tên enum của giai đoạn).
  final Object stageKey;
  final Widget child;

  static const duration = Duration(milliseconds: 220);

  /// Khoảng nâng lên (px) của bước mới.
  static const rise = 8.0;

  @override
  Widget build(BuildContext context) {
    final keyed = KeyedSubtree(key: ValueKey(stageKey), child: child);
    if (MediaQuery.disableAnimationsOf(context)) return keyed;
    return AnimatedSwitcher(
      duration: duration,
      switchInCurve: SoftPageTransitionsBuilder.easing,
      switchOutCurve: Curves.easeOut,
      // Bước cũ mờ đi tại chỗ, bước mới đè lên: không nhảy bố cục.
      // `passthrough` giữ nguyên ràng buộc của cha như khi không có hiệu ứng.
      layoutBuilder: (current, previous) => Stack(
        alignment: Alignment.topCenter,
        fit: StackFit.passthrough,
        children: [...previous, ?current],
      ),
      transitionBuilder: (child, animation) => FadeTransition(
        opacity: animation,
        child: _Rise(animation: animation, child: child),
      ),
      child: keyed,
    );
  }
}

/// Nâng bước mới từ [StageSwitcher.rise] px về 0 (đúng số px, không theo tỉ
/// lệ chiều cao); bước đang chạy ngược (rời đi) bỏ qua chạm.
class _Rise extends AnimatedWidget {
  const new({required Animation<double> animation, required this.child})
    : super(listenable: animation);

  final Widget child;

  @override
  Widget build(BuildContext context) {
    final animation = listenable as Animation<double>;
    return IgnorePointer(
      ignoring: animation.status == AnimationStatus.reverse,
      child: Transform.translate(
        offset: Offset(0, StageSwitcher.rise * (1 - animation.value)),
        child: child,
      ),
    );
  }
}
