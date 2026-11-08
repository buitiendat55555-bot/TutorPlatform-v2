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

  @override
  String get discoverGreeting => 'Bạn muốn học gì hôm nay?';

  @override
  String get discoverSearchHint => 'Tìm gia sư, môn học…';

  @override
  String get discoverSubjects => 'Môn học';

  @override
  String get discoverFeatured => 'Gia sư nổi bật';

  @override
  String get discoverSeeAll => 'Xem tất cả';

  @override
  String get discoverLoginPrompt =>
      'Đăng nhập để đặt lịch và nhắn tin với gia sư.';

  @override
  String get discoverNoSubjects => 'Chưa có môn học nào.';

  @override
  String get discoverNoTutors => 'Chưa có gia sư nào được duyệt.';

  @override
  String get searchTitle => 'Tìm gia sư';

  @override
  String get searchFilters => 'Bộ lọc';

  @override
  String searchFiltersCount(String count) {
    return 'Bộ lọc · $count';
  }

  @override
  String searchResultCount(String count) {
    return '$count gia sư';
  }

  @override
  String get searchEmptyTitle => 'Không có gia sư khớp';

  @override
  String get searchEmptyBody => 'Thử bỏ bớt bộ lọc hoặc đổi từ khoá.';

  @override
  String get searchClearFilters => 'Xoá bộ lọc';

  @override
  String get searchLoadMoreError => 'Không tải thêm được. Chạm để thử lại.';

  @override
  String get filterTitle => 'Bộ lọc';

  @override
  String get filterSubject => 'Môn học';

  @override
  String get filterGrade => 'Cấp học';

  @override
  String get filterAll => 'Tất cả';

  @override
  String get filterPrice => 'Học phí mỗi giờ';

  @override
  String get filterPriceAny => 'Không giới hạn';

  @override
  String filterPriceRange(String min, String max) {
    return '$min – $max';
  }

  @override
  String filterPriceFrom(String min) {
    return 'Từ $min';
  }

  @override
  String filterPriceUpTo(String max) {
    return 'Tới $max';
  }

  @override
  String get filterRating => 'Đánh giá';

  @override
  String filterRatingAtLeast(String value) {
    return 'Từ $value sao';
  }

  @override
  String get filterMode => 'Hình thức';

  @override
  String get filterArea => 'Khu vực';

  @override
  String get filterAreaHint => 'Quận, thành phố…';

  @override
  String get filterSort => 'Sắp xếp';

  @override
  String get filterApply => 'Áp dụng';

  @override
  String get sortRating => 'Đánh giá cao nhất';

  @override
  String get sortPriceAsc => 'Giá thấp đến cao';

  @override
  String get sortPriceDesc => 'Giá cao đến thấp';

  @override
  String get sortExperience => 'Nhiều kinh nghiệm nhất';

  @override
  String get sortNewest => 'Mới tham gia';

  @override
  String get modeOnline => 'Online';

  @override
  String get modeOffline => 'Tại nhà';

  @override
  String get modeBoth => 'Online và tại nhà';

  @override
  String tutorPerHour(String price) {
    return '$price/giờ';
  }

  @override
  String tutorYears(String years) {
    return '$years năm kinh nghiệm';
  }

  @override
  String get tutorNoReviews => 'Chưa có đánh giá';

  @override
  String tutorRatingLabel(String rating, String count) {
    return 'Đánh giá $rating trên 5, $count lượt';
  }

  @override
  String get profileAbout => 'Giới thiệu';

  @override
  String get profileNoBio => 'Gia sư chưa viết phần giới thiệu.';

  @override
  String get profileSubjects => 'Môn dạy';

  @override
  String get profileAvailability => 'Lịch rảnh hằng tuần';

  @override
  String get profileAvailabilityNote => 'Theo giờ Việt Nam';

  @override
  String get profileNoAvailability => 'Gia sư chưa mở lịch rảnh.';

  @override
  String get profileReviews => 'Đánh giá';

  @override
  String get profileNoReviews => 'Chưa có đánh giá nào.';

  @override
  String get profileMoreReviews => 'Xem thêm đánh giá';

  @override
  String get profileVideo => 'Video giới thiệu';

  @override
  String get profileOpenVideo => 'Xem video';

  @override
  String get profileVideoFailed => 'Không mở được video.';

  @override
  String get profileBook => 'Đặt lịch';

  @override
  String get profileNotFoundTitle => 'Không tìm thấy gia sư';

  @override
  String get profileNotFoundBody =>
      'Hồ sơ này không tồn tại hoặc chưa được duyệt.';

  @override
  String get profileBackToSearch => 'Về trang tìm gia sư';

  @override
  String get dayLong0 => 'Chủ nhật';

  @override
  String get dayLong1 => 'Thứ hai';

  @override
  String get dayLong2 => 'Thứ ba';

  @override
  String get dayLong3 => 'Thứ tư';

  @override
  String get dayLong4 => 'Thứ năm';

  @override
  String get dayLong5 => 'Thứ sáu';

  @override
  String get dayLong6 => 'Thứ bảy';

  @override
  String get dayShort0 => 'CN';

  @override
  String get dayShort1 => 'T2';

  @override
  String get dayShort2 => 'T3';

  @override
  String get dayShort3 => 'T4';

  @override
  String get dayShort4 => 'T5';

  @override
  String get dayShort5 => 'T6';

  @override
  String get dayShort6 => 'T7';

  @override
  String bookTitle(String name) {
    return 'Đặt lịch với $name';
  }

  @override
  String bookStepLabel(String step) {
    return 'Bước $step/3';
  }

  @override
  String get bookStepSubject => 'Môn học';

  @override
  String get bookStepTime => 'Thời gian';

  @override
  String get bookStepReview => 'Xem lại';

  @override
  String get bookSubjectLegend => 'Chọn môn và cấp học';

  @override
  String get bookModeLegend => 'Hình thức học';

  @override
  String get bookModeOnlineTitle => 'Học online';

  @override
  String get bookModeOnlineHint =>
      'Vào phòng học trực tuyến ngay trong ứng dụng.';

  @override
  String get bookModeOfflineTitle => 'Học tại nhà';

  @override
  String bookModeOfflineHint(String area) {
    return 'Học trực tiếp, khu vực $area.';
  }

  @override
  String get bookModeOfflineHintNoArea =>
      'Học trực tiếp, gia sư sẽ trao đổi địa điểm.';

  @override
  String get bookDuration => 'Thời lượng mỗi buổi';

  @override
  String bookDurationOption(String hours) {
    return '$hours giờ';
  }

  @override
  String get bookRepeat => 'Lặp lại hằng tuần';

  @override
  String get bookRepeatWeeks => 'Số tuần';

  @override
  String bookWeeksOption(String weeks) {
    return '$weeks tuần';
  }

  @override
  String get bookPickSlot => 'Chọn giờ bắt đầu';

  @override
  String get bookTimezone => 'Giờ Việt Nam (UTC+7)';

  @override
  String get bookPrevWeek => 'Tuần trước';

  @override
  String get bookNextWeek => 'Tuần sau';

  @override
  String bookWeekRange(String from, String to) {
    return '$from – $to';
  }

  @override
  String get bookNoSlotsDay => 'Không còn giờ trống';

  @override
  String get bookNoSlotsWeek => 'Tuần này không còn giờ trống. Thử tuần sau.';

  @override
  String get bookSlotRequired => 'Hãy chọn một khung giờ.';

  @override
  String get bookSlotsErrorTitle => 'Không tải được lịch bận của gia sư';

  @override
  String get bookReviewTitle => 'Xem lại lịch của bạn';

  @override
  String get bookReviewNote =>
      'Bạn chưa bị trừ tiền. Sau khi tạo lịch, bạn có 15 phút để thanh toán và giữ chỗ.';

  @override
  String get bookSessions => 'Các buổi học';

  @override
  String get bookEdit => 'Sửa';

  @override
  String get bookContinue => 'Tiếp tục';

  @override
  String get bookBack => 'Quay lại';

  @override
  String get bookSubmit => 'Đặt lịch';

  @override
  String get bookSubmitting => 'Đang đặt…';

  @override
  String get bookTotal => 'Tổng cộng';

  @override
  String bookSessionCount(String count) {
    return '$count buổi';
  }

  @override
  String get bookNotBookable =>
      'Gia sư này chưa có môn dạy hoặc chưa mở lịch rảnh nên chưa đặt được.';

  @override
  String get bookSlotRefreshed =>
      'Mình đã tải lại các giờ trống, bạn chọn lại giờ nhé.';

  @override
  String get bookNotChosen => 'Chưa chọn giờ';

  @override
  String bookHourlyRate(String rate) {
    return 'Học phí $rate/giờ';
  }

  @override
  String bookSlotSelected(String slot) {
    return 'Đã chọn: $slot';
  }

  @override
  String get checkoutTitle => 'Thanh toán';

  @override
  String get checkoutMethod => 'Chọn cách thanh toán';

  @override
  String get checkoutVnpay => 'VNPay';

  @override
  String get checkoutVnpayHint =>
      'Thẻ ATM, QR hoặc thẻ quốc tế qua cổng VNPay.';

  @override
  String checkoutWallet(String balance) {
    return 'Ví TutorPlatform · $balance';
  }

  @override
  String get checkoutWalletPlain => 'Ví TutorPlatform';

  @override
  String get checkoutWalletHint =>
      'Trừ trực tiếp từ số dư, không cần chuyển khoản.';

  @override
  String checkoutWalletInsufficient(String missing) {
    return 'Thiếu $missing. Chọn VNPay để thanh toán.';
  }

  @override
  String get checkoutWalletUnavailable => 'Không đọc được số dư ví.';

  @override
  String get checkoutPolicy =>
      'Tiền được giữ an toàn trong ví escrow và chỉ chuyển cho gia sư sau khi buổi học hoàn thành. Huỷ sớm hơn 24 giờ được hoàn đủ.';

  @override
  String checkoutPay(String amount) {
    return 'Thanh toán $amount';
  }

  @override
  String get checkoutPaying => 'Đang xử lý…';

  @override
  String checkoutHold(String time) {
    return 'Giữ chỗ còn $time';
  }

  @override
  String get checkoutExpiredTitle => 'Hết thời gian giữ chỗ';

  @override
  String get checkoutExpiredBody =>
      'Lịch này đã quá hạn thanh toán và được nhả lại cho người khác. Bạn đặt lại giờ khác nhé.';

  @override
  String get checkoutRebook => 'Đặt lại';

  @override
  String get checkoutAlreadyPaidTitle => 'Lịch này đã được thanh toán';

  @override
  String get checkoutAlreadyPaidBody =>
      'Bạn có thể xem chi tiết trong Lịch học.';

  @override
  String get checkoutNotPayableTitle => 'Lịch này không thể thanh toán';

  @override
  String get checkoutNotPayableBody =>
      'Lịch đã bị huỷ, bị từ chối hoặc hết hạn.';

  @override
  String get checkoutUnsafeUrl =>
      'Đường dẫn thanh toán không an toàn nên mình không mở.';

  @override
  String get payWebTitle => 'Cổng thanh toán';

  @override
  String get payWebClose => 'Đóng cổng thanh toán';

  @override
  String get payWebLeaveTitle => 'Bạn chưa thanh toán xong?';

  @override
  String get payWebLeaveBody =>
      'Nếu đã thanh toán, mình sẽ kiểm tra lại kết quả. Nếu chưa, bạn vẫn thanh toán lại được trong thời gian giữ chỗ.';

  @override
  String get payWebStay => 'Tiếp tục thanh toán';

  @override
  String get payWebLeave => 'Thoát và kiểm tra';

  @override
  String get payWebLoadFailed => 'Không tải được trang thanh toán.';

  @override
  String get payWebBlocked =>
      'Mình đã chặn một liên kết không thuộc cổng thanh toán.';

  @override
  String get resultPendingTitle => 'Đang xác nhận thanh toán…';

  @override
  String get resultPendingBody =>
      'Cổng thanh toán đang báo kết quả về hệ thống, thường mất vài giây.';

  @override
  String get resultSuccessTitle => 'Thanh toán thành công';

  @override
  String resultSuccessBody(String amount) {
    return 'Đã nhận $amount. Lịch học của bạn đang chờ gia sư xác nhận.';
  }

  @override
  String get resultFailedTitle => 'Thanh toán chưa thành công';

  @override
  String get resultFailedBody =>
      'Bạn chưa bị trừ tiền. Thử lại hoặc chọn cách thanh toán khác.';

  @override
  String get resultExpiredTitle => 'Giao dịch đã hết hạn';

  @override
  String get resultExpiredBody =>
      'Giao dịch này quá hạn nên không còn hiệu lực. Bạn có thể thanh toán lại nếu lịch còn giữ chỗ.';

  @override
  String get resultTimeoutTitle => 'Chưa nhận được kết quả';

  @override
  String get resultTimeoutBody =>
      'Chưa nhận được kết quả thanh toán. Xem lại trong Lịch học sau ít phút; nếu đã bị trừ tiền, hệ thống sẽ tự cập nhật.';

  @override
  String get resultInvalidTitle => 'Thiếu mã giao dịch';

  @override
  String get resultInvalidBody =>
      'Đường dẫn này không có mã giao dịch để kiểm tra.';

  @override
  String get resultViewBookings => 'Xem lịch học';

  @override
  String get resultViewBooking => 'Xem chi tiết lịch';

  @override
  String get resultRetry => 'Thanh toán lại';

  @override
  String outcomeReference(String reference) {
    return 'Mã giao dịch: $reference';
  }

  @override
  String get paymentResponse24 => 'Bạn đã huỷ giao dịch trên cổng thanh toán.';

  @override
  String get paymentResponse11 => 'Hết thời gian chờ thanh toán.';

  @override
  String get paymentResponse51 => 'Tài khoản không đủ số dư.';

  @override
  String get paymentResponse65 =>
      'Tài khoản vượt hạn mức giao dịch trong ngày.';

  @override
  String get paymentResponse75 => 'Ngân hàng đang bảo trì.';

  @override
  String get paymentResponse79 =>
      'Nhập sai mật khẩu thanh toán quá số lần cho phép.';

  @override
  String get bookingDetailTitle => 'Chi tiết lịch học';

  @override
  String get tutorPerHourSuffix => '/giờ';

  @override
  String bookSlotFree(String time) {
    return '$time, còn trống';
  }

  @override
  String bookSlotUnavailable(String time) {
    return '$time, không chọn được';
  }

  @override
  String get bookWeeksDecrease => 'Giảm số tuần';

  @override
  String get bookWeeksIncrease => 'Tăng số tuần';

  @override
  String get bookDayFull => 'Hết giờ trống';

  @override
  String get bookRepeatHint =>
      'Cùng giờ mỗi tuần, tiền thanh toán một lần cho cả các buổi.';

  @override
  String get bookLoadingTutor => 'Đang tải thông tin gia sư…';

  @override
  String get checkoutLeaveTitle => 'Rời trang thanh toán?';

  @override
  String get checkoutPaidWithWalletTitle => 'Thanh toán thành công';

  @override
  String checkoutPaidWithWalletBody(String amount) {
    return 'Đã trừ $amount từ ví. Lịch học của bạn đang chờ gia sư xác nhận.';
  }

  @override
  String get checkoutRedirecting => 'Đang mở cổng thanh toán…';
}
