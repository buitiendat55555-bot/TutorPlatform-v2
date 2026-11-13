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
