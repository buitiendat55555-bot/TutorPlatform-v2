import 'package:flutter/material.dart';

/// [TabBar] cuộn ngang có gợi ý (Đợt 12): khi còn tab bị khuất, mép phía đó
/// mờ dần để người dùng biết vuốt được, thay vì tab cuối bị cắt cụt.
///
/// Theo dõi `ScrollMetricsNotification`/`ScrollNotification` của thanh cuộn bên
/// trong TabBar; không đụng vào hành vi chọn tab.
class ScrollHintTabBar extends StatefulWidget implements PreferredSizeWidget {
  const new({required this.tabBar, super.key});

  final TabBar tabBar;

  /// Bề rộng vùng mờ ở mép.
  static const double fade = 32;

  @override
  Size get preferredSize => tabBar.preferredSize;

  @override
  State<ScrollHintTabBar> createState() => ScrollHintTabBarState();
}

@visibleForTesting
class ScrollHintTabBarState extends State<ScrollHintTabBar> {
  /// Còn tab khuất bên trái / bên phải.
  bool before = false;
  bool after = false;

  bool _update(ScrollMetrics m) {
    if (m.axis != Axis.horizontal) return false;
    final b = m.extentBefore > 0.5;
    final a = m.extentAfter > 0.5;
    if (b != before || a != after) {
      setState(() {
        before = b;
        after = a;
      });
    }
    return false;
  }

  @override
  Widget build(BuildContext context) {
    final bar = NotificationListener<ScrollMetricsNotification>(
      onNotification: (n) => _update(n.metrics),
      child: NotificationListener<ScrollNotification>(
        onNotification: (n) => _update(n.metrics),
        child: widget.tabBar,
      ),
    );
    if (!before && !after) return bar;
    return ShaderMask(
      blendMode: BlendMode.dstIn,
      shaderCallback: (r) {
        final f = (ScrollHintTabBar.fade / r.width).clamp(0.0, 0.5);
        return LinearGradient(
          colors: [
            if (before) Colors.transparent else Colors.white,
            Colors.white,
            Colors.white,
            if (after) Colors.transparent else Colors.white,
          ],
          stops: [0, f, 1 - f, 1],
        ).createShader(r);
      },
      child: bar,
    );
  }
}
