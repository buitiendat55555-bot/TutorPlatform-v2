import 'package:flutter/cupertino.dart';
import 'package:flutter/material.dart';

/// Chuyển trang nhẹ theo skill `ui-design-system` mục 7: chỉ `opacity` +
/// `transform` (trượt lên 16px), easing `cubic-bezier(0.2, 0.8, 0.2, 1)`,
/// chạy trong ~210ms đầu của route (MaterialPage là 300ms). Khi hệ điều hành
/// bật "giảm chuyển động", trang hiện ngay không hiệu ứng.
class SoftPageTransitionsBuilder extends PageTransitionsBuilder {
  const new();

  static const Curve easing = Cubic(0.2, 0.8, 0.2, 1);

  @override
  Widget buildTransitions<T>(
    PageRoute<T> route,
    BuildContext context,
    Animation<double> animation,
    Animation<double> secondaryAnimation,
    Widget child,
  ) {
    if (MediaQuery.disableAnimationsOf(context)) return child;
    final curved = CurvedAnimation(
      parent: animation,
      curve: const Interval(0, 0.7, curve: easing),
      reverseCurve: const Interval(0.3, 1, curve: easing),
    );
    return FadeTransition(
      opacity: curved,
      child: SlideTransition(
        position: Tween<Offset>(
          begin: const Offset(0, 0.02),
          end: Offset.zero,
        ).animate(curved),
        child: child,
      ),
    );
  }
}

/// Dùng cho mọi nền tảng Material; iOS giữ vuốt-lùi của Cupertino.
const PageTransitionsTheme appPageTransitions = PageTransitionsTheme(
  builders: {
    TargetPlatform.android: SoftPageTransitionsBuilder(),
    TargetPlatform.fuchsia: SoftPageTransitionsBuilder(),
    TargetPlatform.linux: SoftPageTransitionsBuilder(),
    TargetPlatform.windows: SoftPageTransitionsBuilder(),
    TargetPlatform.macOS: SoftPageTransitionsBuilder(),
    TargetPlatform.iOS: CupertinoPageTransitionsBuilder(),
  },
);

/// Đổi tab dưới: nội dung tab mới mờ dần vào + trượt lên 8px trong 200ms
/// (giữ nguyên trạng thái các tab vì chỉ animate lớp hiển thị). Giảm chuyển
/// động ⇒ đổi ngay.
class TabFadeThrough extends StatefulWidget {
  const new({required this.index, required this.child, super.key});

  final int index;
  final Widget child;

  @override
  State<TabFadeThrough> createState() => _TabFadeThroughState();
}

class _TabFadeThroughState extends State<TabFadeThrough>
    with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 200),
    value: 1,
  );
  late final Animation<double> _curve = CurvedAnimation(
    parent: _c,
    curve: SoftPageTransitionsBuilder.easing,
  );

  @override
  void didUpdateWidget(TabFadeThrough old) {
    super.didUpdateWidget(old);
    if (old.index != widget.index && !MediaQuery.disableAnimationsOf(context)) {
      _c.forward(from: 0);
    }
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => FadeTransition(
    opacity: _curve,
    child: SlideTransition(
      position: Tween<Offset>(
        begin: const Offset(0, 0.01),
        end: Offset.zero,
      ).animate(_curve),
      child: widget.child,
    ),
  );
}
