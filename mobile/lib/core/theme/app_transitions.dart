import 'package:animations/animations.dart';
import 'package:flutter/cupertino.dart';
import 'package:flutter/material.dart';

/// Chuyển trang theo Material motion (gói `animations`, Đợt 16): trục chung
/// ngang — trang mới trượt vào 30px + hiện dần, trang cũ lùi ra và mờ đi, cùng
/// nhịp với route (300ms). Khi hệ điều hành bật "giảm chuyển động", trang hiện
/// ngay không hiệu ứng.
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
    return SharedAxisTransition(
      animation: animation,
      secondaryAnimation: secondaryAnimation,
      transitionType: SharedAxisTransitionType.horizontal,
      // Giữ nền theo theme (giấy vở/bảng đen) thay vì trắng mặc định.
      fillColor: Theme.of(context).scaffoldBackgroundColor,
      child: child,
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
