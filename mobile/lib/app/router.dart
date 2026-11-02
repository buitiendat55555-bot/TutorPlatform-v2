import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/features/home/home_screen.dart';

abstract final class AppRoutes {
  static const String home = '/';
}

/// Router của ứng dụng; đặt trong provider để sau này đọc trạng thái đăng nhập
/// cho `redirect`.
final routerProvider = Provider<GoRouter>((ref) {
  final router = GoRouter(
    routes: [
      GoRoute(
        path: AppRoutes.home,
        builder: (context, state) => const HomeScreen(),
      ),
    ],
  );
  ref.onDispose(router.dispose);
  return router;
});
