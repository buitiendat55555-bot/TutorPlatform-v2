import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/motion.dart';

/// Khối nền nhạt đúng hình dạng nội dung sắp tới, có ánh sáng lướt qua
/// (shimmer, Đợt 16 — `flutter_animate`). Tôn trọng "giảm chuyển động" của
/// hệ điều hành: khối đứng yên.
class Skeleton extends StatelessWidget {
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
  Widget build(BuildContext context) {
    final color = context.appColors.primarySoft;
    return ExcludeSemantics(
      child: Container(
        width: width,
        height: height,
        decoration: BoxDecoration(
          color: color,
          borderRadius: BorderRadius.circular(radius ?? AppRadius.control),
        ),
      ).loadingShimmer(context),
    );
  }
}
