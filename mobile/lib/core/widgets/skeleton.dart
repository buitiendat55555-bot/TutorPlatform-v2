import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Khối xám nhấp nháy nhẹ (opacity) đúng hình dạng nội dung sắp tới. Tôn
/// trọng "giảm chuyển động" của hệ điều hành.
class Skeleton extends StatefulWidget {
  const new({this.width, this.height = 16, this.radius, super.key});

  /// Hình tròn (ảnh đại diện) cho cạnh [size].
  const new circle({required double size, super.key})
    : width = size,
      height = size,
      radius = size / 2;

  final double? width;
  final double height;
  final double? radius;

  @override
  State<Skeleton> createState() => _SkeletonState();
}

class _SkeletonState extends State<Skeleton>
    with SingleTickerProviderStateMixin {
  late final AnimationController _controller = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 900),
  );

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (MediaQuery.disableAnimationsOf(context)) {
      _controller.stop();
    } else if (!_controller.isAnimating) {
      _controller.repeat(reverse: true);
    }
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final color = context.appColors.primarySoft;
    return ExcludeSemantics(
      child: FadeTransition(
        opacity: Tween<double>(begin: 0.55, end: 1).animate(_controller),
        child: Container(
          width: widget.width,
          height: widget.height,
          decoration: BoxDecoration(
            color: color,
            borderRadius: BorderRadius.circular(
              widget.radius ?? AppRadius.control,
            ),
          ),
        ),
      ),
    );
  }
}
