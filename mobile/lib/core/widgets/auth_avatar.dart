import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/widgets/app_avatar.dart';

part 'auth_avatar.g.dart';

/// Header `Authorization` cho ảnh đại diện cần đăng nhập
/// (`/api/users/{id}/avatar`). Không có token hoặc lỗi thì null.
@riverpod
Future<Map<String, String>?> avatarHeaders(Ref ref) async {
  try {
    final token = await ref.watch(tokenRefresherProvider).validAccessToken();
    return token == null ? null : {'Authorization': 'Bearer $token'};
  } on Object {
    return null;
  }
}

/// [AppAvatar] cho ảnh của người dùng khác (cần token). Chưa có token thì
/// hiện hình mặc định thay vì gọi API và nhận 401; ảnh lỗi cũng rơi về mặc định
/// (do [AppAvatar] xử lý).
class AuthAvatar extends ConsumerWidget {
  const new({
    required this.imageUrl,
    this.size = 48,
    this.semanticLabel,
    super.key,
  });

  final String? imageUrl;
  final double size;
  final String? semanticLabel;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final headers = imageUrl == null
        ? null
        : ref.watch(avatarHeadersProvider).value;
    return AppAvatar(
      size: size,
      semanticLabel: semanticLabel,
      imageUrl: headers == null ? null : imageUrl,
      headers: headers,
    );
  }
}
