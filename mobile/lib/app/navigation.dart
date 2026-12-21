import 'package:flutter/widgets.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';

/// Đường dẫn gốc của các nhánh trong `StatefulShellRoute` (thanh điều hướng
/// dưới). Thứ tự không quan trọng; phải khớp `router.dart`.
const Set<String> shellBranchPaths = {
  AppRoutes.home,
  AppRoutes.studentSchedule,
  AppRoutes.tutorHome,
  AppRoutes.tutorSchedule,
  AppRoutes.messages,
  AppRoutes.wallet,
  AppRoutes.account,
};

/// `true` nếu [location] trỏ vào một nhánh của khung điều hướng dưới.
bool isShellLocation(String location) =>
    shellBranchPaths.contains(Uri.parse(location).path);

/// Mở [location] an toàn — dùng cho mọi đích đến "động" (thông báo, push nền,
/// widget màn hình chính, kết quả AI…):
///
/// - Đích nằm trong khung điều hướng dưới ⇒ `go` (chuyển tab). `push` một
///   route của `StatefulShellRoute` khi khung đã có trên ngăn xếp tạo trang
///   khung thứ hai cùng `pageKey`/`navigatorKey` ⇒ Navigator assert
///   `!keyReservation.contains(key)` (màn đỏ ở bản debug, màn xám ở release).
/// - Đích trùng màn đang ở trên cùng (bấm thông báo hai lần, bấm lại thông báo
///   của chính màn đang mở) ⇒ bỏ qua, không chồng thêm bản sao.
/// - Còn lại ⇒ `push` để nút quay lại về đúng chỗ cũ.
Future<T?> openLocation<T extends Object?>(GoRouter router, String location) {
  final current = router.routerDelegate.currentConfiguration;
  if (current.isNotEmpty && current.uri.toString() == location) {
    return Future<T?>.value();
  }
  if (isShellLocation(location)) {
    router.go(location);
    return Future<T?>.value();
  }
  return router.push<T>(location);
}

/// Như [openLocation] nhưng lấy router từ [context].
Future<T?> openLocationFrom<T extends Object?>(
  BuildContext context,
  String location,
) => openLocation<T>(GoRouter.of(context), location);
