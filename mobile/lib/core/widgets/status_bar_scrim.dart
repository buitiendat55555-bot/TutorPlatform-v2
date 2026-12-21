import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Nền dưới thanh trạng thái cho màn cuộn tràn viền (trang chủ học viên, gia
/// sư): khi đã cuộn khỏi đầu trang, phủ một dải màu nền để giờ, pin không đè
/// lên thẻ đang trôi qua (Đợt 12, thấy trên máy ảo). Ở đầu trang dải trong
/// suốt để giấy ô li của phần chào vẫn liền tới mép trên.
///
/// Chỉ nghe cuộn dọc của danh sách chính (`depth == 0`); hàng cuộn ngang lồng
/// bên trong (môn học…) không bật dải.
class StatusBarScrim extends StatefulWidget {
  const new({required this.child, super.key});

  final Widget child;

  @override
  State<StatusBarScrim> createState() => _StatusBarScrimState();
}

class _StatusBarScrimState extends State<StatusBarScrim> {
  bool _scrolled = false;

  bool _onScroll(ScrollNotification n) {
    if (n.depth == 0 && n.metrics.axis == Axis.vertical) {
      final scrolled = n.metrics.pixels > 0;
      if (scrolled != _scrolled) setState(() => _scrolled = scrolled);
    }
    return false;
  }

  @override
  Widget build(BuildContext context) {
    final top = MediaQuery.paddingOf(context).top;
    return NotificationListener<ScrollNotification>(
      onNotification: _onScroll,
      child: Stack(
        children: [
          widget.child,
          Positioned(
            top: 0,
            left: 0,
            right: 0,
            height: top,
            child: IgnorePointer(
              child: AnimatedOpacity(
                key: const ValueKey('status-bar-scrim'),
                opacity: _scrolled ? 1 : 0,
                duration: MediaQuery.disableAnimationsOf(context)
                    ? Duration.zero
                    : AppMotion.short,
                child: ColoredBox(
                  color: Theme.of(context).scaffoldBackgroundColor,
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}
