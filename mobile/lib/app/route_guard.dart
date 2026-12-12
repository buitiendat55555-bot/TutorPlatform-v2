import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/auth/safe_next.dart';

abstract final class AppRoutes {
  static const splash = '/khoi-dong';
  static const home = '/';
  static const login = '/dang-nhap';
  static const register = '/dang-ky';
  static const forgotPassword = '/quen-mat-khau';
  static const checkEmail = '/kiem-tra-email';
  static const forbidden = '/khong-co-quyen';
  static const admin = '/quan-tri';
  static const search = '/tim-gia-su';
  static const studentSchedule = '/hoc-vien/lich-hoc';
  static const tutorHome = '/gia-su-cua-toi';
  static const tutorSchedule = '/gia-su-cua-toi/lich-day';
  static const messages = '/tin-nhan';
  static const wallet = '/vi';
  static const withdrawals = '/vi/rut-tien';
  static const aiAssistant = '/tro-giang';
  static const aiDocuments = '/tro-giang/tai-lieu';

  /// Trình xem tài liệu: `chunks` = id đoạn đã biết, `focus` = đoạn cần tới.
  static String aiDocumentViewer(
    String documentId, {
    List<String> chunkIds = const [],
    String? focusChunkId,
  }) => Uri(
    path: '$aiDocuments/$documentId',
    queryParameters: {
      if (chunkIds.isNotEmpty) 'chunks': chunkIds.join(','),
      'focus': ?focusChunkId,
    },
  ).toString();

  static const aiStudy = '/tro-giang/on-tap';
  static const aiHomework = '/tro-giang/chup-bai';
  static const aiVoice = '/tro-giang/hoi-bang-giong';

  /// Bài ôn từ một buổi học đã xong (Đợt 7): `sessionId` là buổi 1-1 hoặc
  /// lớp nhóm; `title` chỉ để hiển thị (môn · ngày).
  static const sessionReview = '/on-buoi-hoc';

  static String sessionReviewOf(String sessionId, {String? title}) => Uri(
    path: '$sessionReview/$sessionId',
    // Không có tiêu đề ⇒ không để đuôi '?' rỗng (đường dẫn từ thông báo).
    queryParameters: title == null ? null : {'title': title},
  ).toString();
  static const aiTutorMatch = '/tim-gia-su/goi-y';
  static const account = '/tai-khoan';
  static const achievements = '/thanh-tich';
  static const focus = '/tap-trung';
  static const assignments = '/bai-tap';
  static const groupClasses = '/lop-nhom';
  static const blog = '/blog';
  static const quizBattle = '/dau-tri';

  static String quizBattleMatch(String matchId) => '$quizBattle/tran/$matchId';

  /// Các trang chỉ dành cho khách (đã đăng nhập thì chuyển đi).
  static const Set<String> authPages = {
    login,
    register,
    forgotPassword,
    checkEmail,
  };
}

bool _isPublic(String path) =>
    path == AppRoutes.home ||
    path == AppRoutes.search ||
    path == AppRoutes.blog ||
    path.startsWith('/blog/') ||
    path.startsWith('/gia-su/') ||
    AppRoutes.authPages.contains(path);

AppRole? _requiredRole(String path) {
  if (path == '/hoc-vien' ||
      path.startsWith('/hoc-vien/') ||
      path.startsWith('/dat-lich/') ||
      path == AppRoutes.quizBattle ||
      path.startsWith('${AppRoutes.quizBattle}/') ||
      path == AppRoutes.aiTutorMatch ||
      path.startsWith('${AppRoutes.sessionReview}/') ||
      path == AppRoutes.focus) {
    return AppRole.student;
  }
  if (path == AppRoutes.tutorHome ||
      path.startsWith('${AppRoutes.tutorHome}/')) {
    return AppRole.tutor;
  }
  if (path == AppRoutes.withdrawals) return AppRole.tutor;
  if (path == AppRoutes.admin || path.startsWith('${AppRoutes.admin}/')) {
    return AppRole.admin;
  }
  return null;
}

/// Quy tắc chuyển hướng (thuần, dễ test). Trả `null` nếu ở lại [location].
String? computeRedirect(AuthState auth, Uri location) {
  final path = location.path;
  final full = location.toString();

  switch (auth) {
    case AuthUnknown():
      if (path == AppRoutes.splash) return null;
      return '${AppRoutes.splash}?next=${Uri.encodeQueryComponent(full)}';

    case AuthAnonymous():
      if (path == AppRoutes.splash) {
        return safeNext(location.queryParameters['next']) ?? AppRoutes.home;
      }
      if (_isPublic(path)) return null;
      return loginLocation(full);

    case AuthAuthenticated(:final user, :final activeRole):
      if (path == AppRoutes.splash || AppRoutes.authPages.contains(path)) {
        final next = safeNext(location.queryParameters['next']);
        // Đợt 12: `next` còn lại từ tài khoản trước (vd. trang gia sư) mà vai
        // trò mới không mở được ⇒ về trang chủ của vai trò, không dừng ở
        // "Bạn không có quyền xem trang này".
        final allowed =
            next != null &&
            switch (_requiredRole(Uri.parse(next).path)) {
              null => true,
              final r => user.roles.contains(r.wireName),
            };
        return !allowed || next == AppRoutes.home
            ? activeRole.homePath
            : next;
      }
      // Quản trị chỉ có một màn trên mobile.
      if (activeRole == AppRole.admin && path != AppRoutes.admin) {
        return AppRoutes.admin;
      }
      final required = _requiredRole(path);
      if (required != null && !user.roles.contains(required.wireName)) {
        return AppRoutes.forbidden;
      }
      return null;
  }
}
