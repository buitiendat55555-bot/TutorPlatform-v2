import 'package:flutter/material.dart';
import 'package:tutorplatform/core/config/env.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/sketch_avatar.dart';

/// Ảnh đại diện. Có [imageUrl] (đường dẫn API tương đối, kèm `?v=` để đổi ảnh
/// thì tự bỏ cache) thì tải ảnh thật; null, đang tải hoặc lỗi thì hiện chân
/// dung vẽ tay [SketchAvatar] theo tên (không dùng chữ cái trên nền gradient);
/// không có tên thì biểu tượng người.
///
/// Ảnh được `ImageCache` của Flutter giữ trong bộ nhớ và giải mã ở đúng cỡ
/// hiển thị (`cacheWidth`).
class AppAvatar extends StatelessWidget {
  const new({
    this.size = 48,
    this.semanticLabel,
    this.imageUrl,
    this.headers,
    super.key,
  });

  final double size;
  final String? semanticLabel;
  final String? imageUrl;

  /// Header cho ảnh cần đăng nhập (`/api/users/{id}/avatar`).
  final Map<String, String>? headers;

  @override
  Widget build(BuildContext context) {
    final radius = BorderRadius.circular(
      size <= 40 ? size / 2 : AppRadius.avatar,
    );
    final seed = semanticLabel?.trim() ?? '';
    // Đợt 12: có tên ⇒ chân dung vẽ tay trên ô vở (cùng tên luôn cùng hình);
    // không có tên mới dùng biểu tượng người.
    final placeholder = seed.isNotEmpty
        ? SketchAvatar(seed: seed, size: size, radius: radius)
        : DecoratedBox(
            decoration: BoxDecoration(
              color: context.appColors.primarySoft,
              borderRadius: radius,
            ),
            child: Icon(
              AppIcons.user,
              size: size * 0.5,
              color: Theme.of(context).colorScheme.primary,
            ),
          );
    final url = imageUrl;
    final dpr = MediaQuery.devicePixelRatioOf(context);
    return Semantics(
      label: semanticLabel,
      image: true,
      child: SizedBox(
        width: size,
        height: size,
        child: url == null || url.isEmpty
            ? placeholder
            : ClipRRect(
                borderRadius: radius,
                child: Image.network(
                  resolveApiUrl(url),
                  headers: headers,
                  width: size,
                  height: size,
                  fit: BoxFit.cover,
                  cacheWidth: (size * dpr).round(),
                  excludeFromSemantics: true,
                  frameBuilder: (context, child, frame, sync) =>
                      frame == null && !sync ? placeholder : child,
                  errorBuilder: (context, error, stack) => placeholder,
                ),
              ),
      ),
    );
  }
}
