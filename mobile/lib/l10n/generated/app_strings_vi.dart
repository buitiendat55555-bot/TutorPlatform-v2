// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_strings.dart';

// ignore_for_file: type=lint

/// The translations for Vietnamese (`vi`).
class AppStringsVi extends AppStrings {
  AppStringsVi([String locale = 'vi']) : super(locale);

  @override
  String get appName => 'TutorPlatform';

  @override
  String get homeTagline =>
      'Tìm gia sư phù hợp, đặt lịch và học cùng trợ giảng AI chạy ngay trên máy của bạn.';

  @override
  String get homeFindTutor => 'Tìm gia sư';

  @override
  String get homeComingSoon => 'Tính năng tìm gia sư đang được xây dựng.';

  @override
  String get homeLogin => 'Đăng nhập';

  @override
  String get homeRegister => 'Tạo tài khoản';

  @override
  String get commonRetry => 'Thử lại';

  @override
  String get commonCancel => 'Huỷ';

  @override
  String get commonClose => 'Đóng';

  @override
  String get commonLoading => 'Đang tải…';

  @override
  String get commonEmptyTitle => 'Chưa có gì ở đây';

  @override
  String get commonErrorTitle => 'Không tải được dữ liệu';

  @override
  String get commonBack => 'Quay lại';

  @override
  String get commonComingSoon => 'Sắp có';

  @override
  String get navExplore => 'Khám phá';

  @override
  String get navSchedule => 'Lịch học';

  @override
  String get navMessages => 'Tin nhắn';

  @override
  String get navWallet => 'Ví';

  @override
  String get navAccount => 'Tài khoản';

  @override
  String get navTutorOverview => 'Tổng quan';

  @override
  String get navTutorSchedule => 'Lịch dạy';

  @override
  String get placeholderBody =>
      'Màn hình này sẽ có trong các bước tiếp theo của giai đoạn 6.';

  @override
  String get sessionChecking => 'Đang kiểm tra phiên đăng nhập…';

  @override
  String get sessionOfflineTitle => 'Chưa kết nối được máy chủ';

  @override
  String get sessionOfflineBody =>
      'Phiên đăng nhập của bạn vẫn được giữ. Kiểm tra mạng rồi thử lại.';

  @override
  String get sessionExpired =>
      'Phiên đăng nhập đã hết hạn. Bạn đăng nhập lại nhé.';

  @override
  String get forbiddenTitle => 'Bạn không có quyền xem trang này';

  @override
  String get forbiddenBody =>
      'Trang này dành cho vai trò khác. Quay về trang chủ của bạn.';

  @override
  String get forbiddenHome => 'Về trang chủ';

  @override
  String get adminTitle => 'Quản trị dùng trên web';

  @override
  String get adminBody =>
      'Các thao tác quản trị chưa có trên ứng dụng di động. Hãy mở trang web TutorPlatform trên máy tính.';

  @override
  String get fieldEmail => 'Email';

  @override
  String get fieldEmailHint => 'ban@vidu.vn';

  @override
  String get fieldPassword => 'Mật khẩu';

  @override
  String get fieldFullName => 'Họ và tên';

  @override
  String get fieldFullNameHint => 'Nguyễn Minh Anh';

  @override
  String get fieldPasswordHint => 'Ít nhất 8 ký tự, có ít nhất một chữ số.';

  @override
  String get showPassword => 'Hiện mật khẩu';

  @override
  String get hidePassword => 'Ẩn mật khẩu';

  @override
  String get validationEmailRequired => 'Vui lòng nhập email.';

  @override
  String get validationEmailInvalid => 'Email chưa đúng định dạng.';

  @override
  String get validationPasswordRequired => 'Vui lòng nhập mật khẩu.';

  @override
  String get validationPasswordMin => 'Mật khẩu cần ít nhất 8 ký tự.';

  @override
  String get validationPasswordMax => 'Mật khẩu tối đa 128 ký tự.';

  @override
  String get validationPasswordDigit => 'Mật khẩu cần có ít nhất một chữ số.';

  @override
  String get validationFullNameLength => 'Họ và tên cần từ 2 đến 100 ký tự.';

  @override
  String get loginTitle => 'Đăng nhập';

  @override
  String get loginDescription =>
      'Chào mừng bạn quay lại. Đăng nhập để xem lịch học và tin nhắn.';

  @override
  String get loginForgot => 'Quên mật khẩu?';

  @override
  String get loginSubmit => 'Đăng nhập';

  @override
  String get loginNoAccount => 'Chưa có tài khoản?';

  @override
  String get loginRegister => 'Đăng ký';

  @override
  String get loginResendConfirmation => 'Gửi lại email xác nhận';

  @override
  String get loginResendSent =>
      'Đã gửi lại email xác nhận. Kiểm tra hộp thư (cả mục thư rác) nhé.';

  @override
  String get registerTitle => 'Tạo tài khoản';

  @override
  String get registerDescription =>
      'Miễn phí. Bạn cần xác nhận email trước khi đăng nhập.';

  @override
  String get registerRoleLegend => 'Bạn muốn';

  @override
  String get registerRoleStudent => 'Tôi muốn học';

  @override
  String get registerRoleStudentBody => 'Tìm gia sư, đặt lịch, ôn bài cùng AI.';

  @override
  String get registerRoleTutor => 'Tôi muốn dạy';

  @override
  String get registerRoleTutorBody => 'Lập hồ sơ, mở lịch rảnh, nhận học viên.';

  @override
  String get registerSubmit => 'Tạo tài khoản';

  @override
  String get registerHasAccount => 'Đã có tài khoản?';

  @override
  String get registerLogin => 'Đăng nhập';

  @override
  String get checkEmailTitle => 'Kiểm tra email của bạn';

  @override
  String checkEmailBody(String email) {
    return 'Chúng tôi đã gửi liên kết xác nhận tới $email. Mở liên kết đó trên điện thoại này, nhập lại mật khẩu để kích hoạt tài khoản rồi quay lại ứng dụng đăng nhập.';
  }

  @override
  String get checkEmailNote =>
      'Không thấy thư? Xem mục thư rác hoặc gửi lại sau ít phút.';

  @override
  String get checkEmailResend => 'Gửi lại email';

  @override
  String get checkEmailResent => 'Đã gửi lại email xác nhận.';

  @override
  String get checkEmailBackToLogin => 'Về trang đăng nhập';

  @override
  String get forgotTitle => 'Quên mật khẩu';

  @override
  String get forgotDescription =>
      'Nhập email đã đăng ký, chúng tôi sẽ gửi liên kết đặt lại mật khẩu. Liên kết mở trên trang web.';

  @override
  String get forgotSubmit => 'Gửi liên kết';

  @override
  String get forgotSentTitle => 'Đã gửi hướng dẫn';

  @override
  String forgotSentBody(String email) {
    return 'Nếu $email đã đăng ký, bạn sẽ nhận được thư có liên kết đặt lại mật khẩu trong vài phút.';
  }

  @override
  String get forgotBackToLogin => 'Về trang đăng nhập';

  @override
  String get accountTitle => 'Tài khoản';

  @override
  String get accountEmail => 'Email';

  @override
  String get accountRoles => 'Vai trò';

  @override
  String get accountSwitchRole => 'Đổi vai trò';

  @override
  String accountCurrentRole(String role) {
    return 'Đang dùng vai trò $role';
  }

  @override
  String get accountLogout => 'Đăng xuất';

  @override
  String get accountLoggingOut => 'Đang đăng xuất…';

  @override
  String get roleStudent => 'Học viên';

  @override
  String get roleTutor => 'Gia sư';

  @override
  String get roleAdmin => 'Quản trị';

  @override
  String accountMemberSince(String date) {
    return 'Tham gia từ $date';
  }
}
