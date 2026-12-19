import 'package:flutter/material.dart';
import 'package:tutorplatform/l10n/generated/app_strings_vi.dart';

/// Thay ô xám mặc định của Flutter ở bản release khi một widget ném lỗi lúc
/// dựng: hiện lời nhắn tiếng Việt ngay tại chỗ, phần còn lại của màn vẫn dùng
/// được. Bản debug giữ màn đỏ để lộ lỗi khi phát triển.
Widget releaseErrorWidget(FlutterErrorDetails details) => const _ReleaseError();

class _ReleaseError extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => Directionality(
    textDirection: TextDirection.ltr,
    child: ColoredBox(
      color: const Color(0xFFF4F1EA),
      child: Center(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Text(
            AppStringsVi().errorWidgetFallback,
            textAlign: TextAlign.center,
            style: const TextStyle(color: Color(0xFF3B3A36), fontSize: 15),
          ),
        ),
      ),
    ),
  );
}
