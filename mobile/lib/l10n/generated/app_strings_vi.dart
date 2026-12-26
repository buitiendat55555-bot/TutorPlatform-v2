// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_strings.dart';

// ignore_for_file: type=lint

/// The translations for Vietnamese (`vi`).
class AppStringsVi extends AppStrings {
  AppStringsVi([String locale = 'vi']) : super(locale);

  @override
  String get appName => 'Gia Sư Việt';

  @override
  String get brandSlogan => 'Học đâu, hiểu đó!';

  @override
  String get authNoteLogin => 'Vào học thôi!';

  @override
  String get authNoteRegister => 'Chào bạn mới!';

  @override
  String get splashNote => 'Mở vở ra nào…';

  @override
  String get homeTagline =>
      'Tìm gia sư phù hợp, đặt lịch và học cùng trợ giảng AI mọi lúc.';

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
  String get splashTagline =>
      'Tìm gia sư, học trực tuyến và hỏi trợ giảng AI chạy cục bộ — không gửi dữ liệu ra ngoài.';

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
      'Các thao tác quản trị chưa có trên ứng dụng di động. Hãy mở trang web Gia Sư Việt trên máy tính.';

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
  String get googleDivider => 'hoặc';

  @override
  String get googleContinue => 'Tiếp tục với Google';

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
  String get registerDescription => 'Miễn phí, chỉ mất chưa đầy một phút.';

  @override
  String get accountReadyTitle => 'Tài khoản đã sẵn sàng';

  @override
  String accountReadyBody(String email) {
    return 'Tài khoản $email đã được tạo. Đăng nhập để bắt đầu.';
  }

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
  String get accountAvatarChange => 'Đổi ảnh';

  @override
  String get accountAvatarAdd => 'Thêm ảnh';

  @override
  String get accountAvatarRemove => 'Xoá ảnh';

  @override
  String get accountAvatarBusy => 'Đang xử lý…';

  @override
  String get accountAvatarUpdated => 'Đã cập nhật ảnh đại diện.';

  @override
  String get accountAvatarRemoved => 'Đã xoá ảnh đại diện.';

  @override
  String get accountAvatarBadType => 'Chỉ nhận ảnh PNG, JPEG hoặc WebP.';

  @override
  String get accountAvatarTooLarge =>
      'Ảnh vượt quá 2 MB. Hãy chọn ảnh nhỏ hơn.';

  @override
  String get accountAvatarEmpty => 'Tệp ảnh trống.';

  @override
  String tutorAvailableToday(String time) {
    return 'Trống hôm nay $time';
  }

  @override
  String tutorAvailableTomorrow(String time) {
    return 'Trống ngày mai $time';
  }

  @override
  String tutorAvailableOn(String date, String time) {
    return 'Trống $date $time';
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
  String get discoverGreeting => 'Hôm nay học gì?';

  @override
  String homeHello(String name) {
    return 'Chào $name,';
  }

  @override
  String get homeHelloGuest => 'Chào bạn,';

  @override
  String get homeQuickTitle => 'Học cùng trợ giảng';

  @override
  String get homeQuickHomework => 'Chụp bài';

  @override
  String get homeQuickHomeworkHint => 'Gợi ý từng bước';

  @override
  String get homeQuickVoice => 'Hỏi bằng giọng';

  @override
  String get homeQuickVoiceHint => 'Nói là hiểu';

  @override
  String get homeQuickStudy => 'Thẻ ôn';

  @override
  String get homeQuickStudyHint => 'Quiz, flashcard';

  @override
  String get homeQuickFocus => 'Tập trung';

  @override
  String get homeQuickFocusHint => '25 phút trồng cây';

  @override
  String get aiCardBadge => 'Chạy ngay trên máy, không cần mạng';

  @override
  String get discoverSearchHint => 'Tìm gia sư, môn học…';

  @override
  String get searchHintShort => 'Tên hoặc môn học';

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
  String profileTagline(String subject) {
    return 'Gia sư $subject';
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
  String bookReviewNote(String minutes) {
    return 'Bạn chưa bị trừ tiền. Sau khi tạo lịch, bạn có $minutes phút để thanh toán và giữ chỗ.';
  }

  @override
  String get bookDiscount => 'Giảm giá';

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
  String get bookTuition => 'Học phí';

  @override
  String bookDiscountLine(String code) {
    return 'Giảm giá ($code)';
  }

  @override
  String get bookPayable => 'Phải trả';

  @override
  String get bookCouponLabel => 'Mã giảm giá';

  @override
  String get bookCouponHint => 'Nhập mã nếu bạn có';

  @override
  String get bookCouponApply => 'Áp dụng';

  @override
  String get bookCouponChecking => 'Đang kiểm tra…';

  @override
  String get bookCouponRemove => 'Gỡ mã';

  @override
  String bookCouponApplied(String code, String amount) {
    return 'Đã áp mã $code: giảm $amount';
  }

  @override
  String get bookCouponTooMany =>
      'Bạn thử mã hơi nhiều lần. Chờ một phút rồi thử lại nhé.';

  @override
  String get bookCouponFloorNote =>
      'Bạn luôn trả tối thiểu 10.000đ cho mỗi lịch.';

  @override
  String resultCouponNote(String code, String amount) {
    return 'Đã áp mã $code, giảm $amount.';
  }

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
    return 'Ví Gia Sư Việt · $balance';
  }

  @override
  String get checkoutWalletPlain => 'Ví Gia Sư Việt';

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
  String checkoutPolicy(String hours) {
    return 'Tiền được giữ an toàn trong ví escrow và chỉ chuyển cho gia sư sau khi buổi học hoàn thành. Huỷ sớm hơn $hours giờ được hoàn đủ.';
  }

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
  String get resultCreditedTitle => 'Đã nạp vào ví';

  @override
  String resultCreditedBody(String amount) {
    return '$amount đã được nạp vào ví của bạn vì lịch này không còn nhận thanh toán (hết thời gian giữ chỗ hoặc đã huỷ). Bạn có thể dùng số dư ví để đặt lịch mới.';
  }

  @override
  String get resultRebook => 'Đặt lịch lại';

  @override
  String get resultViewWallet => 'Xem ví';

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

  @override
  String get bookingsTitle => 'Lịch học';

  @override
  String get bookingsTabUpcoming => 'Sắp tới';

  @override
  String get bookingsTabPending => 'Chờ xác nhận';

  @override
  String get bookingsTabCompleted => 'Đã xong';

  @override
  String get bookingsTabCancelled => 'Đã huỷ';

  @override
  String get bookingsEndedFilterLabel => 'Loại lịch đã kết thúc';

  @override
  String get bookingsEndedCancelled => 'Đã huỷ';

  @override
  String get bookingsEndedRejected => 'Bị từ chối';

  @override
  String get bookingsEndedExpired => 'Hết hạn';

  @override
  String get bookingsAwaitingTitle => 'Đang giữ chỗ, chờ thanh toán';

  @override
  String get bookingsPay => 'Thanh toán';

  @override
  String get bookingsFindTutor => 'Tìm gia sư';

  @override
  String bookingsSubjectGrade(String subject, String grade) {
    return '$subject · $grade';
  }

  @override
  String bookingsWithTutor(String name) {
    return 'với $name';
  }

  @override
  String bookingsWithStudent(String name) {
    return 'Học viên $name';
  }

  @override
  String bookingsSessionCount(int count) {
    return '$count buổi';
  }

  @override
  String bookingsRecurringCount(int count) {
    return 'Định kỳ · $count buổi';
  }

  @override
  String get bookingsNoNextSession => 'Không còn buổi sắp tới';

  @override
  String bookingsMonthShort(int month) {
    return 'Th$month';
  }

  @override
  String get bookingsJoin => 'Vào lớp';

  @override
  String bookingsJoinOpensAt(String time) {
    return 'Mở lúc $time';
  }

  @override
  String get bookingsReviewed => 'Đã đánh giá';

  @override
  String get bookingsReview => 'Viết đánh giá';

  @override
  String get bookingsEmptyUpcomingTitle => 'Chưa có buổi học sắp tới';

  @override
  String get bookingsEmptyUpcomingBody =>
      'Tìm một gia sư phù hợp và đặt buổi đầu tiên.';

  @override
  String get bookingsEmptyPendingTitle => 'Không có lịch chờ xác nhận';

  @override
  String get bookingsEmptyPendingBody =>
      'Lịch mới đặt sẽ nằm ở đây tới khi gia sư xác nhận.';

  @override
  String get bookingsEmptyCompletedTitle => 'Chưa có buổi học nào hoàn thành';

  @override
  String get bookingsEmptyCompletedBody =>
      'Sau mỗi buổi học, bạn có thể đánh giá gia sư tại đây.';

  @override
  String get bookingsEmptyCancelledTitle => 'Không có lịch nào ở mục này';

  @override
  String get bookingsEmptyCancelledBody =>
      'Lịch bị huỷ, bị từ chối hoặc hết hạn giữ chỗ sẽ hiện ở đây.';

  @override
  String get bookingStatusAwaitingPayment => 'Chờ thanh toán';

  @override
  String get bookingStatusPending => 'Chờ xác nhận';

  @override
  String get bookingStatusConfirmed => 'Đã xác nhận';

  @override
  String get bookingStatusCompleted => 'Hoàn thành';

  @override
  String get bookingStatusCancelled => 'Đã huỷ';

  @override
  String get bookingStatusRejected => 'Bị từ chối';

  @override
  String get bookingStatusExpired => 'Hết hạn';

  @override
  String get bookingStatusUnknown => 'Không rõ';

  @override
  String get sessionStatusUpcoming => 'Sắp tới';

  @override
  String get sessionStatusLive => 'Đang diễn ra';

  @override
  String get sessionStatusScheduled => 'Đã lên lịch';

  @override
  String get sessionStatusAwaitingClose => 'Chờ gia sư chốt buổi';

  @override
  String get sessionStatusCompleted => 'Hoàn thành';

  @override
  String get sessionStatusCancelled => 'Đã huỷ';

  @override
  String get sessionStatusNoShow => 'Vắng mặt';

  @override
  String get payoutUnpaid => 'Chưa thanh toán';

  @override
  String get payoutHeld => 'Đang giữ';

  @override
  String get payoutReleasePending => 'Chờ giải ngân';

  @override
  String get payoutReleased => 'Đã giải ngân';

  @override
  String get payoutRefunded => 'Đã hoàn tiền';

  @override
  String get payoutDisputed => 'Đang khiếu nại';

  @override
  String get detailBack => 'Lịch học';

  @override
  String get detailSessionsTitle => 'Các buổi học';

  @override
  String get detailPaymentTitle => 'Thanh toán';

  @override
  String get detailTotal => 'Tổng';

  @override
  String get detailHeld => 'Đang giữ';

  @override
  String get detailReleased => 'Đã giải ngân';

  @override
  String get detailRefunded => 'Đã hoàn';

  @override
  String get detailHourlyRate => 'Học phí';

  @override
  String detailPerHour(String rate) {
    return '$rate/giờ';
  }

  @override
  String get detailMode => 'Hình thức';

  @override
  String get detailModeOnline => 'Online';

  @override
  String get detailModeOffline => 'Tại nhà';

  @override
  String get detailTypeSingle => 'Một buổi';

  @override
  String get detailTypeRecurring => 'Định kỳ hằng tuần';

  @override
  String get detailCreatedAt => 'Đặt lúc';

  @override
  String get detailPay => 'Thanh toán ngay';

  @override
  String get detailCancel => 'Huỷ lịch';

  @override
  String detailCancelledAt(String time) {
    return 'Huỷ lúc $time.';
  }

  @override
  String get detailCancelledByStudent => 'Bạn đã huỷ lịch này.';

  @override
  String get detailCancelledByTutor => 'Gia sư đã huỷ lịch này.';

  @override
  String detailReason(String reason) {
    return 'Lý do: $reason';
  }

  @override
  String get detailRejectedInfo =>
      'Gia sư đã từ chối lịch này. Học phí đã hoàn về ví của bạn.';

  @override
  String get detailRejectedInfoTutor =>
      'Bạn đã từ chối lịch này. Học phí đã hoàn về ví học viên.';

  @override
  String get detailAwaitingPaymentInfo =>
      'Khung giờ đang được giữ cho bạn. Thanh toán để gửi yêu cầu tới gia sư.';

  @override
  String get detailAwaitingPaymentInfoTutor =>
      'Học viên đang giữ chỗ và chưa thanh toán. Yêu cầu chỉ tới bạn sau khi thanh toán xong.';

  @override
  String get detailPendingInfo =>
      'Đã thanh toán. Gia sư sẽ xác nhận trong 48 giờ, quá hạn tự hoàn tiền.';

  @override
  String get detailPendingInfoTutor =>
      'Yêu cầu đang chờ bạn xác nhận hoặc từ chối.';

  @override
  String get detailExpiredInfo =>
      'Lịch hết hạn: chưa thanh toán kịp hoặc gia sư chưa xác nhận trong 48 giờ.';

  @override
  String get detailReviewTitle => 'Đánh giá';

  @override
  String get detailReviewDone => 'Bạn đã đánh giá lịch học này. Cảm ơn bạn!';

  @override
  String get detailReviewHint =>
      'Chia sẻ cảm nhận sau buổi học để giúp học viên khác chọn gia sư.';

  @override
  String get detailReviewLocked =>
      'Bạn đánh giá được sau khi có ít nhất một buổi hoàn thành.';

  @override
  String get detailReportIssue => 'Báo vấn đề';

  @override
  String get detailDisputeOpen => 'Đã gửi khiếu nại, đang chờ quản trị xử lý.';

  @override
  String detailDisputeUntil(String time) {
    return 'Khiếu nại được tới $time';
  }

  @override
  String get detailNotFound => 'Không tìm thấy lịch học này.';

  @override
  String get detailBackToList => 'Về Lịch học';

  @override
  String get cancelTitle => 'Huỷ lịch học này?';

  @override
  String cancelPolicy(String hours) {
    return 'Lịch chờ xác nhận: huỷ lúc nào cũng được hoàn 100%. Lịch đã xác nhận: huỷ trước giờ học ít nhất $hours giờ được hoàn 100% các buổi chưa học.';
  }

  @override
  String get cancelRefund => 'Số tiền hoàn về ví';

  @override
  String get cancelRefundNone => 'Lịch chưa thanh toán, không có khoản hoàn.';

  @override
  String cancelSessionsCount(int count) {
    return '$count buổi sẽ bị huỷ';
  }

  @override
  String get cancelReasonLabel => 'Lý do (không bắt buộc)';

  @override
  String get cancelReasonHint => 'Ví dụ: trùng lịch thi ở trường';

  @override
  String get cancelReasonTooLong => 'Lý do tối đa 1000 ký tự.';

  @override
  String cancelWindowPassed(String hours) {
    return 'Buổi gần nhất bắt đầu trong vòng $hours giờ nên không còn huỷ được.';
  }

  @override
  String get cancelKeep => 'Giữ lịch';

  @override
  String get cancelConfirm => 'Huỷ lịch';

  @override
  String get cancelSubmitting => 'Đang huỷ…';

  @override
  String get cancelSuccess => 'Đã huỷ lịch học.';

  @override
  String cancelSuccessRefund(String amount) {
    return 'Đã huỷ lịch. $amount đã hoàn về ví của bạn.';
  }

  @override
  String get reviewTitle => 'Đánh giá gia sư';

  @override
  String reviewDescription(String name) {
    return 'Đánh giá của bạn hiển thị công khai trên hồ sơ của $name.';
  }

  @override
  String get reviewRatingLabel => 'Chấm điểm';

  @override
  String reviewStars(int count) {
    return '$count sao';
  }

  @override
  String get reviewRatingRequired => 'Chọn số sao từ 1 đến 5.';

  @override
  String get reviewCommentLabel => 'Nhận xét (không bắt buộc)';

  @override
  String get reviewCommentHint => 'Gia sư giảng dễ hiểu, đúng giờ…';

  @override
  String get reviewCommentTooLong => 'Nhận xét tối đa 2000 ký tự.';

  @override
  String get reviewSubmit => 'Gửi đánh giá';

  @override
  String get reviewSubmitting => 'Đang gửi…';

  @override
  String get reviewSuccess => 'Đã gửi đánh giá. Cảm ơn bạn!';

  @override
  String get disputeTitle => 'Báo vấn đề về buổi học';

  @override
  String disputeDescription(String hours, String when) {
    return 'Khiếu nại dừng việc chuyển tiền buổi $when cho gia sư tới khi quản trị xem xét. Bạn khiếu nại được trong $hours giờ sau buổi học.';
  }

  @override
  String get disputeReasonLabel => 'Chuyện gì đã xảy ra?';

  @override
  String get disputeReasonHint =>
      'Ví dụ: gia sư không vào lớp, buổi học kết thúc sớm 30 phút…';

  @override
  String get disputeReasonRequired => 'Vui lòng mô tả vấn đề.';

  @override
  String get disputeReasonTooLong => 'Mô tả tối đa 2000 ký tự.';

  @override
  String get disputeSubmit => 'Gửi khiếu nại';

  @override
  String get disputeSubmitting => 'Đang gửi…';

  @override
  String get disputeSuccess =>
      'Đã gửi khiếu nại. Quản trị sẽ phản hồi qua thông báo.';

  @override
  String get classroomPlaceholderTitle => 'Phòng học';

  @override
  String get walletTitle => 'Ví';

  @override
  String get walletAvailable => 'Dùng được';

  @override
  String get walletEscrow => 'Đang giữ';

  @override
  String get walletWithdrawalHold => 'Chờ rút';

  @override
  String get walletBalanceLabel => 'Số dư ví';

  @override
  String get walletTransactionsTitle => 'Lịch sử giao dịch';

  @override
  String get walletEmptyTitle => 'Chưa có giao dịch nào';

  @override
  String get walletEmptyBody =>
      'Thanh toán, hoàn tiền và giải ngân sẽ hiện ở đây.';

  @override
  String get walletViewBooking => 'Xem lịch học';

  @override
  String walletBalanceAfter(String amount) {
    return 'Số dư sau: $amount';
  }

  @override
  String get walletLoadMoreFailed => 'Không tải thêm được giao dịch.';

  @override
  String get walletJournalDeposit => 'Đang giữ';

  @override
  String get walletJournalWalletPayment => 'Đang giữ';

  @override
  String get walletJournalDepositToWallet => 'Nạp ví';

  @override
  String get walletJournalRelease => 'Đã giải ngân';

  @override
  String get walletJournalRefund => 'Hoàn tiền';

  @override
  String get walletJournalWithdrawalRequest => 'Chờ rút';

  @override
  String get walletJournalWithdrawalPaid => 'Đã rút';

  @override
  String get walletJournalWithdrawalReturned => 'Trả lại';

  @override
  String get walletJournalUnknown => 'Khác';

  @override
  String get walletAccountAvailable => 'Dùng được';

  @override
  String get walletAccountEscrow => 'Đang giữ';

  @override
  String get walletAccountWithdrawalHold => 'Chờ rút';

  @override
  String get walletAccountPlatformRevenue => 'Doanh thu';

  @override
  String get walletAccountGatewayClearing => 'Cổng thanh toán';

  @override
  String get walletAccountPayoutClearing => 'Chi trả';

  @override
  String get walletAccountUnknown => 'Khác';

  @override
  String get walletLoginPrompt => 'Đăng nhập để xem ví của bạn.';

  @override
  String get notificationsTitle => 'Thông báo';

  @override
  String get notificationsMarkAll => 'Đánh dấu đã đọc hết';

  @override
  String get notificationsView => 'Xem';

  @override
  String get notificationsMore => 'Xem thêm';

  @override
  String get notificationsEmptyTitle => 'Chưa có thông báo';

  @override
  String get notificationsEmptyBody =>
      'Thông báo về lịch học, thanh toán và tin nhắn sẽ hiện ở đây.';

  @override
  String get notificationsBell => 'Thông báo';

  @override
  String notificationsBellUnread(int count) {
    return 'Thông báo, $count chưa đọc';
  }

  @override
  String get notificationsUnreadMark => 'Chưa đọc';

  @override
  String get chatEmptyTitle => 'Chưa có tin nhắn nào';

  @override
  String get chatEmptyBody =>
      'Hãy hỏi gia sư về lịch và cách học trước khi đặt.';

  @override
  String get aiMatchExamplesTitle => 'Thử kể như thế này:';

  @override
  String get aiMatchExample1 =>
      'Em lớp 9 yếu phương trình, muốn học buổi tối, dưới 300 nghìn';

  @override
  String get aiMatchExample2 =>
      'Con lớp 3 cần gia sư Toán dạy tại nhà ở Hà Nội';

  @override
  String get aiMatchExample3 => 'Luyện IELTS Speaking online cho người đi làm';

  @override
  String get chatEmptyBodyTutor =>
      'Học viên nhắn hỏi lịch hoặc bài học sẽ hiện ở đây. Bạn cũng có thể nhắn từ chi tiết một buổi dạy.';

  @override
  String get chatFindTutor => 'Tìm gia sư';

  @override
  String get chatLoginPrompt => 'Đăng nhập để nhắn tin với gia sư.';

  @override
  String get chatYouPrefix => 'Bạn: ';

  @override
  String get chatPreviewImage => '[Ảnh]';

  @override
  String get chatPreviewFile => '[Tệp]';

  @override
  String get chatNoMessagesYet => 'Chưa có tin nhắn';

  @override
  String get chatNotFoundTitle => 'Không tìm thấy cuộc trò chuyện';

  @override
  String get chatNotFoundBody =>
      'Cuộc trò chuyện không tồn tại hoặc bạn không thuộc cuộc trò chuyện này.';

  @override
  String get chatBackToList => 'Về tin nhắn';

  @override
  String get chatThreadEmpty => 'Hãy gửi lời chào đầu tiên.';

  @override
  String get chatComposerHint => 'Nhập tin nhắn…';

  @override
  String chatComposerLabel(String name) {
    return 'Tin nhắn cho $name';
  }

  @override
  String get chatSend => 'Gửi';

  @override
  String get chatAttach => 'Đính kèm';

  @override
  String get chatAttachImage => 'Ảnh';

  @override
  String get chatAttachFile => 'Tệp';

  @override
  String get chatRemoveAttachment => 'Bỏ tệp đính kèm';

  @override
  String chatTyping(String name) {
    return '$name đang nhập…';
  }

  @override
  String get chatSending => 'Đang gửi…';

  @override
  String get chatUploading => 'Đang tải tệp lên…';

  @override
  String get chatFailed => 'Chưa gửi được';

  @override
  String get chatRetry => 'Gửi lại';

  @override
  String get chatDiscard => 'Bỏ';

  @override
  String get chatSeen => 'Đã xem';

  @override
  String get chatReconnecting => 'Đang kết nối lại…';

  @override
  String get chatLoadMoreError => 'Không tải thêm được tin nhắn.';

  @override
  String get chatFileType =>
      'Chỉ gửi được ảnh (JPG, PNG, WebP, GIF), PDF, DOCX, XLSX, PPTX hoặc TXT.';

  @override
  String get chatFileTooLarge => 'Tệp vượt quá 10 MB.';

  @override
  String get chatFileEmpty => 'Tệp rỗng.';

  @override
  String get chatTooLong => 'Tin nhắn tối đa 4000 ký tự.';

  @override
  String get chatPickFailed => 'Không đọc được tệp đã chọn.';

  @override
  String get chatDownload => 'Tải về';

  @override
  String get chatDownloadFailed => 'Không tải được tệp đính kèm.';

  @override
  String get chatSaved => 'Đã lưu tệp.';

  @override
  String get chatImageFailed => 'Không hiển thị được ảnh';

  @override
  String get chatMessageTutor => 'Nhắn tin';

  @override
  String get chatMessageStudent => 'Nhắn tin cho học viên';

  @override
  String get chatViewProfile => 'Xem hồ sơ';

  @override
  String get chatRoleTutor => 'Gia sư';

  @override
  String get chatRoleStudent => 'Học viên';

  @override
  String get chatToday => 'Hôm nay';

  @override
  String get chatYesterday => 'Hôm qua';

  @override
  String get chatLinkFailed => 'Không mở được đường dẫn.';

  @override
  String chatLinkConfirmTitle(String host) {
    return 'Mở liên kết tới $host?';
  }

  @override
  String get chatLinkConfirmBody =>
      'Liên kết do người khác gửi. Chỉ mở nếu bạn tin tưởng.';

  @override
  String get chatLinkInsecure =>
      'Liên kết này dùng http, không được mã hoá. Đừng nhập mật khẩu hay thông tin nhạy cảm.';

  @override
  String get chatLinkOpen => 'Mở';

  @override
  String get chatTitleFallback => 'Cuộc trò chuyện';

  @override
  String get classroomLobbyTitle => 'Sảnh phòng học';

  @override
  String classroomTitleLine(String subject, String name) {
    return '$subject · $name';
  }

  @override
  String get classroomLobbyWaitingTitle => 'Chưa tới giờ vào lớp';

  @override
  String get classroomLobbyOpenTitle => 'Phòng học đã mở';

  @override
  String get classroomLobbyOpenBody =>
      'Đã đến giờ học. Bấm Vào lớp khi bạn sẵn sàng.';

  @override
  String classroomOpensAt(String time) {
    return 'Mở lúc $time';
  }

  @override
  String get classroomCountdownLabel => 'Còn';

  @override
  String get classroomJoin => 'Vào lớp';

  @override
  String get classroomJoinNoMediaHint =>
      'Bạn vẫn có thể vào lớp chỉ với bảng trắng và nghe giọng đối phương.';

  @override
  String get classroomChecking => 'Đang kiểm tra thiết bị…';

  @override
  String get classroomPreviewNoCamera => 'Chưa có hình từ camera';

  @override
  String get classroomPreviewCameraOff => 'Camera đang tắt';

  @override
  String get classroomMicMute => 'Tắt micro';

  @override
  String get classroomMicUnmute => 'Bật micro';

  @override
  String get classroomCamOff => 'Tắt camera';

  @override
  String get classroomCamOn => 'Bật camera';

  @override
  String get classroomSwitchCamera => 'Đổi camera trước/sau';

  @override
  String get classroomSpeakerOn => 'Dùng loa ngoài';

  @override
  String get classroomSpeakerOff => 'Dùng loa trong';

  @override
  String get classroomPermTitle => 'Cho phép camera và micro';

  @override
  String get classroomPermBody =>
      'Để thầy cô và học viên thấy và nghe nhau, ứng dụng cần dùng camera và micro. Chỉ khi bạn đồng ý, hệ thống mới hỏi quyền.';

  @override
  String get classroomPermAllow => 'Cho phép';

  @override
  String get classroomRationaleTitle => 'Vì sao cần quyền này?';

  @override
  String get classroomRationaleCamera =>
      'Camera: để đối phương nhìn thấy bạn trong buổi học.';

  @override
  String get classroomRationaleMic => 'Micro: để hai bên trò chuyện với nhau.';

  @override
  String get classroomRationaleNote =>
      'Hình và tiếng chỉ truyền trực tiếp giữa hai người trong buổi học, không được ghi lại.';

  @override
  String get classroomRationaleContinue => 'Tiếp tục';

  @override
  String get classroomRationaleLater => 'Để sau';

  @override
  String get classroomPermDeniedTitle => 'Chưa có quyền camera hoặc micro';

  @override
  String get classroomPermDeniedBody =>
      'Bạn đã từ chối quyền. Mở cài đặt để cấp lại, hoặc vào lớp mà không bật camera và micro.';

  @override
  String get classroomOpenSettings => 'Mở cài đặt';

  @override
  String get classroomPermPartialBody =>
      'Còn thiếu quyền camera hoặc micro. Bạn vẫn có thể vào lớp.';

  @override
  String get classroomMediaMissing =>
      'Không mở được camera hoặc micro (đang bận hoặc không có). Bạn vẫn vào lớp được.';

  @override
  String get classroomMediaPending =>
      'Chưa nhận được hình từ camera. Hãy trả lời hộp xin quyền của hệ thống.';

  @override
  String get classroomFallbackLink => 'Mở phòng học dự phòng';

  @override
  String get classroomTabVideo => 'Video';

  @override
  String get classroomTabBoard => 'Bảng trắng';

  @override
  String get classroomLeave => 'Rời lớp';

  @override
  String get classroomLeaveTitle => 'Rời lớp học?';

  @override
  String get classroomLeaveBody =>
      'Bạn có thể vào lại trong thời gian cho phép.';

  @override
  String get classroomLeaveStay => 'Ở lại';

  @override
  String classroomRemaining(int minutes) {
    return 'Còn $minutes phút';
  }

  @override
  String classroomOvertime(int minutes) {
    return 'Quá giờ $minutes phút';
  }

  @override
  String get classroomStatusConnected => 'Đã kết nối';

  @override
  String get classroomStatusConnecting => 'Đang kết nối…';

  @override
  String get classroomStatusReconnecting => 'Đang kết nối lại…';

  @override
  String get classroomStatusDisconnected => 'Mất kết nối';

  @override
  String get classroomStatusLimited =>
      'Quá nhiều kết nối đang mở. Đóng bớt thiết bị khác rồi thử lại.';

  @override
  String classroomPeerWaiting(String name) {
    return 'Đang chờ $name vào lớp…';
  }

  @override
  String get classroomVideoConnecting => 'Đang kết nối video…';

  @override
  String get classroomReconnectingBanner =>
      'Mạng chập chờn — đang tự kết nối lại. Bảng trắng, lời giảng và kiểm tra nhanh sẽ tự đồng bộ khi có mạng.';

  @override
  String get classroomDisconnectedBanner =>
      'Mất kết nối tới máy chủ. App vẫn đang thử lại — kiểm tra Wi-Fi hoặc bấm Thử lại.';

  @override
  String get classroomVideoReconnecting =>
      'Hình và tiếng đang gián đoạn — đang nối lại video…';

  @override
  String get classroomReconnected => 'Đã kết nối lại lớp học.';

  @override
  String get classroomVideoLost =>
      'Mất hình khá lâu. Bạn có thể thử phòng học dự phòng.';

  @override
  String get classroomCallEnded => 'Bạn đã dừng cuộc gọi video.';

  @override
  String get classroomCallAgain => 'Gọi lại';

  @override
  String get classroomHangup => 'Dừng video';

  @override
  String get classroomVideoUnsupported =>
      'Thiết bị không hỗ trợ video. Bạn vẫn dùng được bảng trắng.';

  @override
  String get classroomVideoElsewhere =>
      'Video đang mở ở thiết bị khác. Máy này vẫn dùng được bảng trắng.';

  @override
  String get classroomYou => 'Bạn';

  @override
  String classroomNoVideoFromPeer(String name) {
    return '$name chưa bật camera';
  }

  @override
  String classroomPeerJoined(String name) {
    return '$name đã vào lớp';
  }

  @override
  String classroomPeerLeft(String name) {
    return '$name đã rời lớp';
  }

  @override
  String get classroomBoardCleared => 'Bảng đã được xoá';

  @override
  String classroomSaved(int count) {
    return 'Đã lưu ảnh bảng ($count nét)';
  }

  @override
  String get classroomEndedTitle => 'Buổi học đã kết thúc';

  @override
  String get classroomEndedBody => 'Đã quá thời gian vào lớp của buổi này.';

  @override
  String get classroomEndedUnavailable =>
      'Buổi học không còn mở (đã huỷ hoặc hoàn tiền).';

  @override
  String get classroomBackToSchedule => 'Về lịch học';

  @override
  String get classroomErrorTitle => 'Không tải được phòng học';

  @override
  String get classroomNotFound => 'Không tìm thấy buổi học này.';

  @override
  String get classroomBoardLabel => 'Bảng trắng cộng tác';

  @override
  String get classroomToolbarLabel => 'Công cụ bảng trắng';

  @override
  String get classroomToolPen => 'Bút';

  @override
  String get classroomToolHighlighter => 'Bút nhấn';

  @override
  String get classroomToolEraser => 'Tẩy';

  @override
  String get classroomToolLine => 'Đường thẳng';

  @override
  String get classroomToolRect => 'Hình chữ nhật';

  @override
  String get classroomToolEllipse => 'Hình elip';

  @override
  String get classroomToolText => 'Chữ';

  @override
  String get classroomColorInk => 'Đen';

  @override
  String get classroomColorMoss => 'Xanh rêu';

  @override
  String get classroomColorClay => 'Cam đất';

  @override
  String get classroomColorRed => 'Đỏ';

  @override
  String get classroomColorBlue => 'Xanh dương';

  @override
  String get classroomColorYellow => 'Vàng';

  @override
  String get classroomUndo => 'Hoàn tác';

  @override
  String get classroomClear => 'Xoá bảng';

  @override
  String get classroomSave => 'Lưu ảnh bảng';

  @override
  String get classroomClearConfirmTitle => 'Xoá toàn bộ bảng?';

  @override
  String get classroomClearConfirmBody =>
      'Cả hai bên sẽ không còn thấy nét vẽ. Ảnh bảng được lưu lại trước khi xoá.';

  @override
  String get classroomTextPrompt => 'Nhập chữ';

  @override
  String get classroomTextAdd => 'Thêm';

  @override
  String get classroomRotateHint =>
      'Xoay ngang điện thoại để có bảng rộng hơn.';

  @override
  String get classroomBoardJoining => 'Đang vào phòng…';

  @override
  String tutorHomeGreeting(String name) {
    return 'Chào $name,';
  }

  @override
  String get tutorHomeGreetingNoName => 'Chào thầy cô,';

  @override
  String get tutorHomeNote => 'Hôm nay dạy gì nào?';

  @override
  String get tutorHomeProfileApproved => 'Hồ sơ đã được duyệt';

  @override
  String get tutorHomeProfilePending => 'Hồ sơ đang chờ duyệt';

  @override
  String get tutorHomeProfileRejected => 'Hồ sơ bị từ chối';

  @override
  String get tutorHomeProfileNone => 'Bạn chưa tạo hồ sơ gia sư';

  @override
  String get tutorHomeProfileWebNote =>
      'Hồ sơ, bằng cấp và lịch rảnh được quản lý trên web.';

  @override
  String tutorHomeProfileReason(String reason) {
    return 'Lý do: $reason';
  }

  @override
  String get tutorHomeBalanceTitle => 'Số dư dùng được';

  @override
  String get tutorHomeWithdraw => 'Rút tiền';

  @override
  String get tutorHomePendingTitle => 'Yêu cầu chờ xác nhận';

  @override
  String get tutorHomePendingEmpty => 'Không có yêu cầu nào đang chờ.';

  @override
  String get tutorHomeToCloseTitle => 'Cần chốt buổi';

  @override
  String get tutorHomeUpcomingTitle => 'Buổi sắp tới';

  @override
  String get tutorHomeUpcomingEmpty => 'Chưa có buổi dạy sắp tới.';

  @override
  String get tutorHomeSeeAll => 'Xem tất cả';

  @override
  String get teachingTabPending => 'Chờ xác nhận';

  @override
  String get teachingTabUpcoming => 'Sắp tới';

  @override
  String get teachingTabCompleted => 'Đã xong';

  @override
  String get teachingTabCancelled => 'Đã huỷ';

  @override
  String get teachingEmptyPendingTitle => 'Không có yêu cầu chờ xác nhận';

  @override
  String get teachingEmptyPendingBody =>
      'Khi học viên đặt và thanh toán, yêu cầu sẽ hiện ở đây.';

  @override
  String get teachingEmptyUpcomingTitle => 'Chưa có buổi dạy sắp tới';

  @override
  String get teachingEmptyUpcomingBody =>
      'Các lịch bạn đã xác nhận sẽ nằm ở đây.';

  @override
  String get teachingEmptyCompletedTitle => 'Chưa có lịch đã xong';

  @override
  String get teachingEmptyCompletedBody => 'Lịch hoàn tất sẽ được lưu ở đây.';

  @override
  String get teachingEmptyCancelledTitle => 'Không có lịch đã huỷ';

  @override
  String get teachingEmptyCancelledBody =>
      'Lịch bị huỷ, từ chối hoặc hết hạn sẽ hiện ở đây.';

  @override
  String get tutorPaidBar =>
      'Học viên đã thanh toán. Xác nhận để giữ lịch, hoặc từ chối để hoàn tiền cho học viên.';

  @override
  String get tutorConfirm => 'Xác nhận';

  @override
  String get tutorConfirming => 'Đang xác nhận…';

  @override
  String get tutorReject => 'Từ chối';

  @override
  String get tutorConfirmed =>
      'Đã xác nhận lịch. Học viên sẽ nhận được thông báo.';

  @override
  String get rejectTitle => 'Từ chối lịch học này?';

  @override
  String rejectBody(String amount, String name) {
    return 'Học phí $amount sẽ hoàn về ví của $name. Lý do được gửi kèm thông báo cho học viên.';
  }

  @override
  String get rejectReasonLabel => 'Lý do từ chối';

  @override
  String get rejectReasonHint =>
      'Ví dụ: tuần này mình có lịch công tác, bạn đặt lại tuần sau nhé.';

  @override
  String get rejectReasonRequired =>
      'Nhập lý do để học viên hiểu vì sao lịch bị từ chối.';

  @override
  String get rejectReasonTooLong => 'Lý do tối đa 1000 ký tự.';

  @override
  String get rejectKeep => 'Quay lại';

  @override
  String get rejectSubmit => 'Từ chối lịch';

  @override
  String get rejectSubmitting => 'Đang từ chối…';

  @override
  String get rejectDone => 'Đã từ chối lịch. Học phí đã hoàn về ví học viên.';

  @override
  String get closeCompleted => 'Hoàn thành';

  @override
  String get closeNoShow => 'Học viên vắng';

  @override
  String closeNotEnded(String time) {
    return 'Chốt được sau khi buổi kết thúc ($time).';
  }

  @override
  String get closeConfirmCompletedTitle => 'Chốt buổi đã hoàn thành?';

  @override
  String get closeConfirmNoShowTitle => 'Chốt học viên vắng mặt?';

  @override
  String closeConfirmBody(String hours, String when, String amount) {
    return 'Buổi $when. Học viên có $hours giờ để khiếu nại; sau đó $amount (trừ phí nền tảng) được giải ngân vào ví của bạn.';
  }

  @override
  String closeConfirmNoShowBody(String hours, String when) {
    return 'Chỉ chọn khi học viên không vào lớp. Buổi $when vẫn được tính phí; học viên có $hours giờ để khiếu nại.';
  }

  @override
  String get closeKeep => 'Quay lại';

  @override
  String get closeSubmit => 'Chốt buổi';

  @override
  String get closeSubmitting => 'Đang chốt…';

  @override
  String get closeDoneCompleted => 'Đã chốt buổi hoàn thành.';

  @override
  String get closeDoneNoShow => 'Đã chốt học viên vắng mặt.';

  @override
  String get walletWithdraw => 'Rút tiền';

  @override
  String get wdTitle => 'Rút tiền';

  @override
  String get wdDescription =>
      'Chuyển số dư dùng được về tài khoản ngân hàng. Quản trị duyệt và chuyển khoản thủ công.';

  @override
  String get wdBack => 'Ví';

  @override
  String get wdRequest => 'Yêu cầu rút tiền';

  @override
  String get wdPendingNote =>
      'Bạn đang có một yêu cầu chờ duyệt. Huỷ yêu cầu đó nếu muốn đổi số tiền hoặc tài khoản.';

  @override
  String wdNothing(String min) {
    return 'Số dư dùng được dưới mức rút tối thiểu $min.';
  }

  @override
  String get wdListTitle => 'Yêu cầu rút tiền';

  @override
  String get wdEmptyTitle => 'Chưa có yêu cầu rút tiền nào';

  @override
  String get wdEmptyBody =>
      'Khi buổi dạy được giải ngân, bạn rút số dư dùng được về ngân hàng tại đây.';

  @override
  String wdToAccount(String bank, String account, String holder) {
    return '$bank · $account · $holder';
  }

  @override
  String wdCreatedAt(String time) {
    return 'Gửi lúc $time';
  }

  @override
  String wdProcessedAt(String time) {
    return 'xử lý lúc $time';
  }

  @override
  String wdReference(String ref) {
    return 'Mã chuyển khoản: $ref';
  }

  @override
  String wdRejectedReason(String reason) {
    return 'Lý do từ chối: $reason';
  }

  @override
  String get wdStatusRequested => 'Chờ duyệt';

  @override
  String get wdStatusPaid => 'Đã chuyển khoản';

  @override
  String get wdStatusRejected => 'Bị từ chối';

  @override
  String get wdStatusCancelled => 'Đã huỷ';

  @override
  String get wdStatusUnknown => 'Không rõ';

  @override
  String get wdCancel => 'Huỷ yêu cầu';

  @override
  String get wdCancelTitle => 'Huỷ yêu cầu rút tiền?';

  @override
  String wdCancelBody(String amount) {
    return '$amount sẽ trở lại số dư dùng được của bạn.';
  }

  @override
  String get wdKeep => 'Giữ yêu cầu';

  @override
  String get wdCancelling => 'Đang huỷ…';

  @override
  String get wdCancelled => 'Đã huỷ yêu cầu. Tiền đã trở lại số dư dùng được.';

  @override
  String get wdSheetTitle => 'Rút tiền về ngân hàng';

  @override
  String wdSheetDescription(String available) {
    return 'Có thể rút tối đa $available. Tiền chuyển sang mục \"Chờ rút\" tới khi quản trị chuyển khoản.';
  }

  @override
  String get wdAmount => 'Số tiền (VND)';

  @override
  String wdAmountHint(String min) {
    return 'Tối thiểu $min, số nguyên.';
  }

  @override
  String wdAmountInvalid(String min) {
    return 'Nhập số tiền nguyên, tối thiểu $min.';
  }

  @override
  String wdAmountTooHigh(String available) {
    return 'Số tiền vượt số dư dùng được ($available).';
  }

  @override
  String get wdAll => 'Rút hết';

  @override
  String get wdBankName => 'Ngân hàng';

  @override
  String get wdBankNameHint => 'Ví dụ: Vietcombank';

  @override
  String get wdBankNameInvalid => 'Nhập tên ngân hàng (tối đa 100 ký tự).';

  @override
  String get wdBankAccount => 'Số tài khoản';

  @override
  String get wdBankAccountHint =>
      'Chỉ chữ số, 6–20 số. Sau khi gửi, số tài khoản chỉ hiện dạng đã che.';

  @override
  String get wdBankAccountInvalid => 'Số tài khoản gồm 6–20 chữ số.';

  @override
  String get wdHolder => 'Chủ tài khoản';

  @override
  String get wdHolderHint => 'Ví dụ: NGUYEN THI LAN';

  @override
  String get wdHolderInvalid => 'Nhập tên chủ tài khoản (tối đa 100 ký tự).';

  @override
  String get wdSubmit => 'Gửi yêu cầu';

  @override
  String get wdSubmitting => 'Đang gửi…';

  @override
  String wdSuccess(String amount) {
    return 'Đã gửi yêu cầu rút $amount. Quản trị sẽ xử lý sớm.';
  }

  @override
  String get aiTitle => 'Trợ giảng AI';

  @override
  String get aiCardTitle => 'Trợ giảng AI';

  @override
  String get aiCardSubtitle =>
      'Hỏi bài, ôn tập từ tài liệu buổi học, ngay trong ứng dụng.';

  @override
  String get aiOpen => 'Mở trợ giảng';

  @override
  String get aiLocalBadge =>
      'Trợ giảng AI · tự động lọc nội dung không phù hợp';

  @override
  String get aiNewChat => 'Cuộc trò chuyện mới';

  @override
  String get aiUntitled => 'Cuộc trò chuyện mới';

  @override
  String get aiLoginPrompt => 'Đăng nhập để hỏi trợ giảng';

  @override
  String get aiListEmptyTitle => 'Chưa có cuộc trò chuyện nào';

  @override
  String get aiListEmptyBody =>
      'Hỏi trợ giảng một bài toán, một khái niệm hoặc nhờ ôn lại tài liệu buổi học.';

  @override
  String get aiStartChat => 'Bắt đầu hỏi';

  @override
  String get aiToolsTitle => 'Công cụ học';

  @override
  String get aiChatsTitle => 'Cuộc trò chuyện';

  @override
  String get focusStamp => 'Xong!';

  @override
  String get focusNote => 'Cất điện thoại, mở vở ra!';

  @override
  String get aiEntryDocuments => 'Tài liệu';

  @override
  String get aiEntryDocumentsHint => 'Tải tài liệu lên để trợ giảng trích dẫn';

  @override
  String get aiEntryStudy => 'Ôn tập';

  @override
  String get aiEntryStudyHint => 'Câu trắc nghiệm và thẻ ghi nhớ đã tạo';

  @override
  String get aiEntryMatch => 'Gợi ý gia sư';

  @override
  String get aiEntryMatchHint => 'Mô tả nhu cầu, tìm gia sư phù hợp';

  @override
  String get aiDeleteChat => 'Xoá cuộc trò chuyện';

  @override
  String get aiDeleteChatConfirm =>
      'Xoá cuộc trò chuyện này cùng toàn bộ tin nhắn?';

  @override
  String get commonDelete => 'Xoá';

  @override
  String get aiBannerOffTitle => 'Trợ giảng đang tạm nghỉ';

  @override
  String get aiSlowFirstToken =>
      'Trợ giảng đang chậm hơn thường lệ (máy chạy mô hình đang bận hoặc vừa nạp model). Bạn chờ thêm chút, hoặc bấm Dừng rồi hỏi ngắn hơn.';

  @override
  String get aiBannerOffBody =>
      'Máy chạy mô hình chưa bật. Bạn vẫn xem được lịch sử và tải tài liệu lên.';

  @override
  String get aiBannerDisabled => 'Trợ giảng đang bị tắt trên hệ thống.';

  @override
  String get aiRecheck => 'Kiểm tra lại';

  @override
  String aiQuotaLeft(String remaining, String limit) {
    return 'Còn $remaining/$limit câu hỏi hôm nay';
  }

  @override
  String get aiQuotaOut => 'Bạn đã dùng hết lượt hôm nay, lượt mới lúc 00:00.';

  @override
  String get aiThreadFallback => 'Trợ giảng';

  @override
  String get aiBookingChip => 'Gắn với buổi học';

  @override
  String get aiThreadEmptyTitle => 'Hãy đặt câu hỏi đầu tiên';

  @override
  String get aiThreadEmptyBody =>
      'Chọn chế độ bên dưới: gợi ý, giải thích từng bước hoặc trả lời nhanh.';

  @override
  String get aiLoadOlder => 'Tải tin cũ hơn';

  @override
  String get aiModeHint => 'Gợi ý';

  @override
  String get aiModeExplain => 'Giải thích';

  @override
  String get aiModeAnswer => 'Trả lời nhanh';

  @override
  String get aiModeHintDesc =>
      'Mình sẽ gợi ý từng bước, không đưa đáp án ngay.';

  @override
  String get aiModeExplainDesc => 'Mình sẽ giải thích chi tiết từng bước.';

  @override
  String get aiModeAnswerDesc => 'Mình sẽ đưa câu trả lời gọn, kèm lý do ngắn.';

  @override
  String aiAnswerLabel(String mode) {
    return 'Trợ giảng · $mode';
  }

  @override
  String get aiComposerHint => 'Hỏi về bài học…';

  @override
  String get aiComposerOff => 'Trợ giảng đang tạm nghỉ';

  @override
  String get aiSend => 'Gửi';

  @override
  String get aiStop => 'Dừng';

  @override
  String get aiReadingDocs => 'Đang đọc tài liệu…';

  @override
  String get aiWriting => 'Đang soạn câu trả lời…';

  @override
  String get aiStopped => 'Đã dừng.';

  @override
  String get aiContinueAsking => 'Tiếp tục hỏi';

  @override
  String get aiModerated => 'Nội dung đã được lọc';

  @override
  String get aiNotGrounded => 'Không dựa trên tài liệu';

  @override
  String get aiNotGroundedPrefix => 'Tài liệu của bạn chưa nói về điều này.';

  @override
  String get aiSources => 'Nguồn';

  @override
  String aiCitationChip(String index) {
    return 'Nguồn $index';
  }

  @override
  String aiPageShort(String page) {
    return 'tr. $page';
  }

  @override
  String aiCitationPage(String page) {
    return 'Trang $page';
  }

  @override
  String get aiCitationFailed => 'Không mở được đoạn trích này.';

  @override
  String get aiCopy => 'Sao chép';

  @override
  String get aiCopied => 'Đã sao chép';

  @override
  String get aiDocsTitle => 'Tài liệu';

  @override
  String get aiDocsUpload => 'Tải tài liệu lên';

  @override
  String get aiDocsEmptyTitle => 'Chưa có tài liệu';

  @override
  String get aiDocsEmptyBody =>
      'Tải PDF, DOCX, Markdown hoặc văn bản để trợ giảng trích dẫn khi trả lời.';

  @override
  String get aiDocPending => 'Đang chờ';

  @override
  String get aiDocProcessing => 'Đang xử lý';

  @override
  String get aiDocReady => 'Sẵn sàng';

  @override
  String get aiDocFailed => 'Lỗi';

  @override
  String aiDocMeta(String pages, String chunks) {
    return '$pages trang · $chunks đoạn';
  }

  @override
  String get aiDocUploaded => 'Đã tải lên, đang xử lý.';

  @override
  String get aiDocDeleteConfirm => 'Xoá tài liệu này?';

  @override
  String get aiDocPickFailed => 'Không chọn được tệp.';

  @override
  String get aiStudyTitle => 'Ôn tập';

  @override
  String get aiStudyEmptyTitle => 'Chưa có bài ôn tập';

  @override
  String get aiStudyEmptyBody =>
      'Tạo câu trắc nghiệm hoặc thẻ ghi nhớ từ tài liệu hay một chủ đề.';

  @override
  String get aiStudyCreate => 'Tạo bài ôn tập';

  @override
  String get aiKindQuiz => 'Trắc nghiệm';

  @override
  String get aiKindFlashcards => 'Thẻ ghi nhớ';

  @override
  String get aiKindSummary => 'Tóm tắt buổi học';

  @override
  String get aiKindPlan => 'Kế hoạch học tập';

  @override
  String aiItemCount(String count) {
    return '$count mục';
  }

  @override
  String get aiGenTitle => 'Tạo bài ôn tập';

  @override
  String get aiGenKind => 'Loại';

  @override
  String get aiGenTopic => 'Chủ đề (tuỳ chọn)';

  @override
  String get aiGenTopicHint => 'Ví dụ: đạo hàm của hàm số hợp';

  @override
  String get aiGenDocs => 'Tài liệu nguồn';

  @override
  String get aiGenNoDocs =>
      'Chưa có tài liệu sẵn sàng. Bạn có thể nhập chủ đề.';

  @override
  String get aiGenSubmit => 'Tạo';

  @override
  String get aiGenCreating => 'Đang tạo, có thể mất vài chục giây…';

  @override
  String get aiGenNeedSource => 'Chọn tài liệu hoặc nhập chủ đề.';

  @override
  String aiQuizProgress(String n, String total) {
    return 'Câu $n/$total';
  }

  @override
  String get aiQuizNext => 'Câu tiếp';

  @override
  String get aiQuizSubmit => 'Nộp bài';

  @override
  String aiQuizScore(String score, String total) {
    return 'Đúng $score/$total câu';
  }

  @override
  String get aiQuizCorrect => 'Đúng';

  @override
  String get aiQuizWrong => 'Sai';

  @override
  String get aiQuizSkipped => 'Bỏ trống';

  @override
  String aiQuizCorrectAnswer(String answer) {
    return 'Đáp án đúng: $answer';
  }

  @override
  String get aiQuizRetry => 'Làm lại';

  @override
  String get aiQuizReview => 'Kết quả';

  @override
  String aiCardProgress(String n, String total) {
    return 'Thẻ $n/$total';
  }

  @override
  String get aiCardFlip => 'Chạm để lật thẻ';

  @override
  String get aiCardKnown => 'Đã nhớ';

  @override
  String get aiCardUnknown => 'Chưa nhớ';

  @override
  String aiCardDone(String known, String total) {
    return 'Đã xem hết bộ thẻ: nhớ $known/$total';
  }

  @override
  String get aiCardAgain => 'Ôn lại từ đầu';

  @override
  String get aiSummaryKeyPoints => 'Ý chính';

  @override
  String get aiSummaryTerms => 'Thuật ngữ';

  @override
  String get aiSummaryHomework => 'Bài tập về nhà';

  @override
  String aiPlanWeek(String week) {
    return 'Tuần $week';
  }

  @override
  String aiPlanMinutes(String minutes) {
    return '$minutes phút';
  }

  @override
  String get aiPlanTips => 'Lời khuyên';

  @override
  String get aiMatchTitle => 'Gợi ý gia sư';

  @override
  String get aiMatchLabel => 'Bạn cần học gì?';

  @override
  String get aiMatchHint =>
      'Ví dụ: Cần gia sư Toán lớp 11, học online, dưới 200k một giờ';

  @override
  String get aiMatchSubmit => 'Tìm gia sư';

  @override
  String get aiMatchSearching => 'Đang tìm gia sư phù hợp…';

  @override
  String get aiMatchEmpty =>
      'Chưa có gia sư khớp mô tả. Hãy thử mô tả khác hoặc dùng bộ lọc.';

  @override
  String get aiMatchFilters => 'Bộ lọc đã áp dụng';

  @override
  String aiMatchBudget(String amount) {
    return 'Tối đa $amount mỗi giờ';
  }

  @override
  String get aiMatchWhy => 'Phù hợp vì';

  @override
  String get aiMatchUseFilters => 'Dùng bộ lọc thường';

  @override
  String get aiVoiceTooltip => 'Hỏi bằng giọng nói';

  @override
  String get aiVoiceUnavailable => 'Chuyển giọng nói thành chữ chưa sẵn sàng';

  @override
  String get aiVoiceRationaleTitle => 'Cho phép dùng micro?';

  @override
  String get aiVoiceRationaleBody =>
      'Micro chỉ dùng khi bạn bấm ghi một câu hỏi. Âm thanh được chuyển thành chữ trên máy chủ của nền tảng và không được lưu lại.';

  @override
  String get aiVoiceAllow => 'Cho phép';

  @override
  String get aiVoiceDenied =>
      'Chưa có quyền dùng micro. Bạn vẫn có thể gõ câu hỏi.';

  @override
  String get aiVoiceDeniedForever =>
      'Quyền micro đã bị chặn. Mở cài đặt để bật lại.';

  @override
  String get aiVoiceOpenSettings => 'Mở cài đặt';

  @override
  String get aiVoiceRecording => 'Đang ghi âm';

  @override
  String get aiVoiceDone => 'Xong';

  @override
  String get aiVoiceTranscribing => 'Đang chuyển thành chữ…';

  @override
  String get aiVoiceFailed =>
      'Không chuyển được giọng nói. Thử lại hoặc gõ câu hỏi.';

  @override
  String get aiVoiceEmpty => 'Không nghe rõ lời nói. Thử lại nhé.';

  @override
  String aiVoiceTimer(String elapsed, String max) {
    return '$elapsed / $max';
  }

  @override
  String get aiAskAboutBooking => 'Hỏi trợ giảng về buổi này';

  @override
  String get agoJustNow => 'Vừa xong';

  @override
  String agoMinutes(String count) {
    return '$count phút trước';
  }

  @override
  String agoHours(String count) {
    return '$count giờ trước';
  }

  @override
  String relativeToday(String time) {
    return 'Hôm nay, $time';
  }

  @override
  String relativeYesterday(String time) {
    return 'Hôm qua, $time';
  }

  @override
  String relativeTomorrow(String time) {
    return 'Ngày mai, $time';
  }

  @override
  String get gamificationTitle => 'Thành tích';

  @override
  String get gamificationDescription =>
      'Điểm kinh nghiệm, cấp độ và huy hiệu bạn nhận được khi học và dạy.';

  @override
  String get gamificationErrorTitle => 'Chưa tải được thành tích';

  @override
  String get gamificationLoading => 'Đang tải thành tích…';

  @override
  String get gamificationLevelLabel => 'Cấp độ hiện tại';

  @override
  String gamificationLevelValue(String level) {
    return 'Cấp $level';
  }

  @override
  String gamificationTotalXp(String xp) {
    return '$xp XP';
  }

  @override
  String get gamificationTotalXpLabel => 'Tổng điểm';

  @override
  String gamificationProgressLabel(String next) {
    return 'Tiến độ lên cấp $next';
  }

  @override
  String gamificationProgressValue(String into, String width) {
    return '$into / $width XP';
  }

  @override
  String gamificationRemaining(String remaining, String next) {
    return 'Còn $remaining XP nữa để lên cấp $next.';
  }

  @override
  String get gamificationHowTo =>
      'Hoàn thành buổi học, viết đánh giá và nộp bài tập để nhận thêm điểm.';

  @override
  String gamificationChipText(String level, String xp) {
    return 'Cấp $level · $xp XP';
  }

  @override
  String gamificationChipLabel(String level, String xp) {
    return 'Thành tích: cấp $level, $xp XP';
  }

  @override
  String get gamificationBadgesTitle => 'Huy hiệu';

  @override
  String gamificationBadgesSummary(String earned, String total) {
    return 'Đã đạt $earned/$total';
  }

  @override
  String gamificationEarnedOn(String date) {
    return 'Đạt ngày $date';
  }

  @override
  String get gamificationNotEarned => 'Chưa đạt';

  @override
  String get gamificationBadgesEmptyTitle => 'Chưa có huy hiệu nào';

  @override
  String get gamificationBadgesEmptyBody =>
      'Huy hiệu dành cho vai trò của bạn sẽ hiện ở đây.';

  @override
  String get gamificationRecentTitle => 'Hoạt động gần đây';

  @override
  String gamificationRecentPoints(String points) {
    return '+$points XP';
  }

  @override
  String get gamificationRecentEmptyTitle => 'Chưa có điểm nào';

  @override
  String get gamificationRecentEmptyBody =>
      'Sau buổi học đầu tiên, điểm kinh nghiệm của bạn sẽ được ghi ở đây.';

  @override
  String get gamificationKindSessionCompleted => 'Hoàn thành buổi học';

  @override
  String get gamificationKindReviewGiven => 'Viết đánh giá';

  @override
  String get gamificationKindAssignmentSubmitted => 'Nộp bài tập';

  @override
  String get gamificationKindAssignmentGraded => 'Bài tập được chấm';

  @override
  String get gamificationKindFallback => 'Cộng điểm';

  @override
  String get assignmentsTitleStudent => 'Bài tập';

  @override
  String get assignmentsDescriptionStudent =>
      'Bài gia sư giao cho bạn: hạn nộp, bài làm và điểm.';

  @override
  String get assignmentsTitleTutor => 'Bài tập đã giao';

  @override
  String get assignmentsDescriptionTutor =>
      'Theo dõi bài nộp của học viên và chấm điểm cuối.';

  @override
  String get assignmentsLoading => 'Đang tải bài tập…';

  @override
  String get assignmentsErrorTitle => 'Chưa tải được danh sách bài tập';

  @override
  String get assignmentsFilterLabel => 'Lọc theo trạng thái';

  @override
  String get assignmentsFilterAll => 'Tất cả';

  @override
  String get assignmentsFilterOpen => 'Chưa nộp';

  @override
  String get assignmentsFilterSubmitted => 'Chờ chấm';

  @override
  String get assignmentsFilterGraded => 'Đã chấm';

  @override
  String get assignmentsStatusOpen => 'Chưa nộp';

  @override
  String get assignmentsStatusSubmitted => 'Đã nộp · chờ chấm';

  @override
  String get assignmentsStatusGraded => 'Đã chấm';

  @override
  String get assignmentsStatusOverdue => 'Quá hạn';

  @override
  String assignmentsDue(String date) {
    return 'Hạn $date';
  }

  @override
  String assignmentsSubjectWith(String subject, String name) {
    return '$subject · $name';
  }

  @override
  String assignmentsScoreValue(String score, String max) {
    return '$score/$max';
  }

  @override
  String get assignmentsScoreFinalLabel => 'Điểm';

  @override
  String get assignmentsScoreAiLabel => 'AI gợi ý';

  @override
  String assignmentsSubmittedOn(String date) {
    return 'Nộp $date';
  }

  @override
  String get assignmentsEmptyStudentAllTitle => 'Chưa có bài tập nào';

  @override
  String get assignmentsEmptyStudentAllBody =>
      'Khi gia sư giao bài sau buổi học, bài sẽ hiện ở đây kèm hạn nộp.';

  @override
  String get assignmentsEmptyStudentOpenTitle => 'Không còn bài nào cần nộp';

  @override
  String get assignmentsEmptyStudentOpenBody =>
      'Bạn đã nộp hết các bài được giao.';

  @override
  String get assignmentsEmptyStudentSubmittedTitle =>
      'Không có bài nào đang chờ chấm';

  @override
  String get assignmentsEmptyStudentSubmittedBody =>
      'Bài bạn nộp sẽ nằm ở đây tới khi gia sư chấm xong.';

  @override
  String get assignmentsEmptyStudentGradedTitle => 'Chưa có bài nào được chấm';

  @override
  String get assignmentsEmptyStudentGradedBody =>
      'Điểm và nhận xét sẽ hiện ở đây.';

  @override
  String get assignmentsEmptyTutorAllTitle => 'Bạn chưa giao bài tập nào';

  @override
  String get assignmentsEmptyTutorAllBody =>
      'Mở một lịch dạy rồi bấm \"Giao bài tập\" để gửi đề cho học viên.';

  @override
  String get assignmentsEmptyTutorOpenTitle => 'Không có bài nào đang chờ nộp';

  @override
  String get assignmentsEmptyTutorOpenBody => 'Học viên đã nộp hết các bài.';

  @override
  String get assignmentsEmptyTutorSubmittedTitle => 'Không có bài nào cần chấm';

  @override
  String get assignmentsEmptyTutorSubmittedBody =>
      'Khi học viên nộp bài, bài sẽ hiện ở đây.';

  @override
  String get assignmentsEmptyTutorGradedTitle => 'Chưa chấm bài nào';

  @override
  String get assignmentsEmptyTutorGradedBody =>
      'Bài đã chốt điểm cuối sẽ nằm ở đây.';

  @override
  String get assignmentsToTeaching => 'Mở lịch dạy';

  @override
  String get assignmentsDetailTitle => 'Chi tiết bài tập';

  @override
  String get assignmentsDetailLoading => 'Đang tải bài tập…';

  @override
  String get assignmentsNotFound => 'Không tìm thấy bài tập';

  @override
  String get assignmentsBackToList => 'Về danh sách bài tập';

  @override
  String assignmentsWithTutor(String subject, String name) {
    return '$subject · gia sư $name';
  }

  @override
  String assignmentsWithStudent(String subject, String name) {
    return '$subject · học viên $name';
  }

  @override
  String get assignmentsOpenBooking => 'Xem lịch học';

  @override
  String get assignmentsInstructionsTitle => 'Đề bài';

  @override
  String assignmentsAssignedOn(String date) {
    return 'Giao lúc $date';
  }

  @override
  String get assignmentsDueTitle => 'Hạn nộp';

  @override
  String assignmentsDueLeft(String time) {
    return 'Còn $time';
  }

  @override
  String assignmentsTimeLeftDays(String d, String h) {
    return '$d ngày $h giờ';
  }

  @override
  String assignmentsTimeLeftHours(String h, String m) {
    return '$h giờ $m phút';
  }

  @override
  String assignmentsTimeLeftMinutes(String m) {
    return '$m phút';
  }

  @override
  String get assignmentsOverdueStudent =>
      'Đã quá hạn nộp. Bạn không nộp hay sửa bài được nữa.';

  @override
  String get assignmentsOverdueTutor => 'Đã quá hạn nộp.';

  @override
  String get assignmentsOverdueSubmittedTutor =>
      'Đã quá hạn. Bạn vẫn chấm được bài đã nộp.';

  @override
  String get assignmentsSubmissionTitle => 'Bài làm';

  @override
  String assignmentsSubmittedAt(String date) {
    return 'Nộp lúc $date';
  }

  @override
  String get assignmentsNoSubmissionTutor => 'Học viên chưa nộp bài.';

  @override
  String get assignmentsNoSubmissionStudentLate => 'Bạn chưa nộp bài này.';

  @override
  String get assignmentsScoreTitle => 'Điểm cuối';

  @override
  String get assignmentsScorePendingStudent => 'Gia sư chưa chấm điểm cuối.';

  @override
  String get assignmentsScorePendingTutor => 'Bạn chưa chốt điểm cuối.';

  @override
  String assignmentsGradedAt(String date) {
    return 'Chấm lúc $date';
  }

  @override
  String get assignmentsTutorFeedback => 'Nhận xét của gia sư';

  @override
  String get assignmentsSubmitLabel => 'Bài làm của bạn';

  @override
  String get assignmentsSubmitPlaceholder =>
      'Trình bày lời giải, các bước làm và đáp án…';

  @override
  String assignmentsSubmitCounter(String count, String max) {
    return '$count/$max ký tự';
  }

  @override
  String get assignmentsSubmitButton => 'Nộp bài';

  @override
  String get assignmentsResubmitButton => 'Nộp lại';

  @override
  String get assignmentsSubmitting => 'Đang nộp…';

  @override
  String get assignmentsResubmitHint =>
      'Nộp lại sẽ thay bài cũ và xoá điểm AI sơ bộ trước đó.';

  @override
  String get assignmentsSubmitRequired => 'Bạn chưa viết bài làm.';

  @override
  String assignmentsSubmitTooLong(String max) {
    return 'Bài làm tối đa $max ký tự.';
  }

  @override
  String get assignmentsSubmitSuccess =>
      'Đã nộp bài. Gia sư sẽ nhận được thông báo.';

  @override
  String get assignmentsSubmitXpHint =>
      'Nộp bài giúp bạn nhận thêm điểm kinh nghiệm.';

  @override
  String get assignmentsAiTitle => 'AI chấm sơ bộ';

  @override
  String get assignmentsAiReferenceOnly => 'Chỉ tham khảo';

  @override
  String get assignmentsAiDisclaimer =>
      'Điểm do AI chấm chỉ để tham khảo. Điểm chính thức là điểm cuối của gia sư.';

  @override
  String get assignmentsAiIntro =>
      'AI đọc đề và bài làm rồi gợi ý điểm cùng nhận xét ngắn.';

  @override
  String get assignmentsAiNotSubmitted =>
      'Cần có bài nộp trước khi AI chấm sơ bộ.';

  @override
  String get assignmentsAiRun => 'AI chấm sơ bộ';

  @override
  String get assignmentsAiRerun => 'Chấm lại bằng AI';

  @override
  String get assignmentsAiRunning => 'AI đang chấm…';

  @override
  String get assignmentsAiRunningHint =>
      'Có thể mất khoảng một phút trên máy chạy mô hình.';

  @override
  String get assignmentsAiScoreLabel => 'AI gợi ý';

  @override
  String get assignmentsAiFeedback => 'Nhận xét của AI';

  @override
  String assignmentsAiGradedAt(String date) {
    return 'AI chấm lúc $date';
  }

  @override
  String get assignmentsAiOfflineTitle => 'Trợ giảng AI đang ngoại tuyến';

  @override
  String get assignmentsAiOfflineBody =>
      'Máy chạy mô hình chưa bật nên chưa chấm sơ bộ được. Nộp bài và chấm điểm cuối vẫn dùng bình thường.';

  @override
  String get assignmentsAiDisabledBody =>
      'AI đang tắt trên máy chủ này. Nộp bài và chấm điểm cuối vẫn dùng bình thường.';

  @override
  String get assignmentsAiQuotaBody =>
      'Bạn đã dùng hết lượt AI hôm nay, lượt mới lúc 00:00.';

  @override
  String get assignmentsAiInvalidOutput =>
      'AI trả kết quả chưa đúng định dạng. Bạn thử chấm lại nhé.';

  @override
  String get assignmentsAiSuccess =>
      'AI đã chấm sơ bộ. Điểm này chỉ để tham khảo.';

  @override
  String get assignmentsGradeTitle => 'Chấm điểm cuối';

  @override
  String assignmentsGradeDescription(String max) {
    return 'Điểm từ 0 đến $max, bước 0,5. Sau khi chốt, học viên không nộp lại được nữa.';
  }

  @override
  String get assignmentsGradeScore => 'Điểm';

  @override
  String get assignmentsGradeScoreHint => 'Ví dụ 8 hoặc 8,5';

  @override
  String assignmentsGradeUseAi(String score) {
    return 'Dùng điểm AI gợi ý ($score)';
  }

  @override
  String get assignmentsGradeFeedback => 'Nhận xét (không bắt buộc)';

  @override
  String get assignmentsGradeFeedbackHint =>
      'Điểm mạnh, chỗ cần sửa, gợi ý luyện thêm…';

  @override
  String get assignmentsGradeSubmit => 'Chốt điểm';

  @override
  String get assignmentsGradeSubmitting => 'Đang lưu…';

  @override
  String get assignmentsGradeScoreRequired => 'Nhập điểm.';

  @override
  String assignmentsGradeScoreInvalid(String max) {
    return 'Điểm phải từ 0 đến $max, bước 0,5.';
  }

  @override
  String assignmentsGradeFeedbackTooLong(String max) {
    return 'Nhận xét tối đa $max ký tự.';
  }

  @override
  String get assignmentsGradeSuccess =>
      'Đã chốt điểm và gửi nhận xét cho học viên.';

  @override
  String get assignmentsGradeNeedSubmission =>
      'Chấm được khi học viên đã nộp bài.';

  @override
  String get assignmentsCreateOpen => 'Giao bài tập';

  @override
  String get assignmentsCreateTitle => 'Giao bài tập';

  @override
  String assignmentsCreateDescription(String name, String subject) {
    return 'Bài giao cho $name, môn $subject. Thang điểm 10.';
  }

  @override
  String get assignmentsCreateFieldTitle => 'Tên bài';

  @override
  String get assignmentsCreateFieldTitleHint =>
      'Ví dụ: Luyện tập phương trình bậc hai';

  @override
  String get assignmentsCreateInstructions => 'Đề bài và yêu cầu';

  @override
  String get assignmentsCreateInstructionsHint =>
      'Nêu rõ câu hỏi, yêu cầu trình bày, tài liệu cần dùng…';

  @override
  String get assignmentsCreateDueDate => 'Ngày hạn nộp';

  @override
  String get assignmentsCreateDueTime => 'Giờ';

  @override
  String get assignmentsCreateDueHint => 'Theo giờ Việt Nam.';

  @override
  String get assignmentsCreatePickDate => 'Chọn ngày';

  @override
  String get assignmentsCreatePickTime => 'Chọn giờ';

  @override
  String get assignmentsCreateSubmit => 'Giao bài';

  @override
  String get assignmentsCreateSubmitting => 'Đang giao…';

  @override
  String get assignmentsCreateTitleRequired => 'Nhập tên bài.';

  @override
  String assignmentsCreateTitleTooLong(String max) {
    return 'Tên bài tối đa $max ký tự.';
  }

  @override
  String get assignmentsCreateInstructionsRequired => 'Nhập đề bài.';

  @override
  String assignmentsCreateInstructionsTooLong(String max) {
    return 'Đề bài tối đa $max ký tự.';
  }

  @override
  String get assignmentsCreateDueRequired => 'Chọn ngày và giờ hạn nộp.';

  @override
  String get assignmentsCreateDuePast => 'Hạn nộp phải ở tương lai.';

  @override
  String get assignmentsCreateSuccess =>
      'Đã giao bài tập. Học viên sẽ nhận được thông báo.';

  @override
  String get assignmentsCardTitle => 'Bài tập';

  @override
  String get assignmentsCardTutorHint =>
      'Giao bài sau buổi học để học viên luyện thêm. AI có thể chấm sơ bộ giúp bạn.';

  @override
  String get assignmentsCardTutorInactive =>
      'Chỉ giao được bài cho lịch đang chờ xác nhận, đã xác nhận hoặc đã hoàn thành.';

  @override
  String get assignmentsCardStudentHint =>
      'Bài gia sư giao sẽ có trong mục Bài tập.';

  @override
  String get assignmentsCardViewAll => 'Xem bài tập';

  @override
  String get assignmentsCardViewAllTutor => 'Xem bài đã giao';

  @override
  String get classroomAiOpen => 'Mở trợ giảng của buổi này';

  @override
  String get classroomAiTitle => 'Trợ giảng · Buổi này';

  @override
  String get classroomAiClose => 'Đóng trợ giảng';

  @override
  String get classroomAiPrivate =>
      'Chỉ bạn thấy. Câu hỏi không chia sẻ cho người cùng lớp.';

  @override
  String get classroomAiEmptyTitle => 'Hỏi nhanh về bài đang học';

  @override
  String get classroomAiEmptyBody =>
      'Trợ giảng dùng tài liệu của buổi này để trả lời và ghi nguồn.';

  @override
  String get classroomAiDocsLabel =>
      'Chỉ dùng các tài liệu này (không chọn = tất cả)';

  @override
  String get classroomAiDocsManage => 'Tài liệu của buổi';

  @override
  String get aiViewerFallbackTitle => 'Tài liệu';

  @override
  String get aiViewerOpen => 'Xem tài liệu';

  @override
  String get aiViewerSearchHint => 'Tìm trong tài liệu';

  @override
  String get aiViewerSearchClear => 'Xoá từ khoá';

  @override
  String get aiViewerSearchNone => 'Không có kết quả';

  @override
  String aiViewerSearchCount(String current, String total) {
    return '$current/$total';
  }

  @override
  String get aiViewerPrev => 'Kết quả trước';

  @override
  String get aiViewerNext => 'Kết quả sau';

  @override
  String get aiViewerCited => 'Đoạn được trích dẫn';

  @override
  String aiViewerPartialNote(String kind) {
    return 'Ứng dụng chưa mở trọn tệp $kind. Bạn đang xem các đoạn đã được trích dẫn trong câu trả lời.';
  }

  @override
  String get aiViewerProcessingTitle => 'Tài liệu đang được xử lý';

  @override
  String get aiViewerProcessingBody =>
      'Trợ giảng đang đọc và chia đoạn. Màn hình tự cập nhật khi xong.';

  @override
  String get aiViewerFailedTitle => 'Không đọc được tài liệu';

  @override
  String get aiViewerEmptyTitle => 'Chưa có đoạn nào để hiển thị';

  @override
  String get aiViewerEmptyBody =>
      'Hỏi trợ giảng về tài liệu này. Khi câu trả lời trích dẫn [n], đoạn đó sẽ hiện ở đây.';

  @override
  String get aiViewerFocusMissing =>
      'Không mở được đoạn được trích dẫn. Có thể tài liệu đã đổi hoặc bị xoá.';

  @override
  String get aiViewerKindPdf => 'PDF';

  @override
  String get aiViewerKindDocx => 'DOCX';

  @override
  String get aiViewerKindNote => 'ghi chú';

  @override
  String get blogTitle => 'Blog';

  @override
  String get blogDescription =>
      'Mẹo học, cách chọn gia sư và dùng trợ giảng AI.';

  @override
  String get blogSearchHint => 'Tìm theo tiêu đề hoặc tóm tắt';

  @override
  String get blogSearchClear => 'Xoá từ khoá';

  @override
  String get blogTagsLabel => 'Lọc theo chủ đề';

  @override
  String get blogTagAll => 'Tất cả';

  @override
  String get blogLoading => 'Đang tải bài viết…';

  @override
  String get blogEmptyTitle => 'Chưa có bài viết nào';

  @override
  String get blogEmptyBody =>
      'Các bài viết mới sẽ xuất hiện ở đây. Bạn quay lại sau nhé.';

  @override
  String get blogNoMatchTitle => 'Không có bài khớp tìm kiếm';

  @override
  String get blogNoMatchBody => 'Thử từ khoá khác hoặc bỏ lọc chủ đề.';

  @override
  String get blogClearFilters => 'Xem tất cả bài viết';

  @override
  String blogByline(String author, String date) {
    return '$author · $date';
  }

  @override
  String get blogPostTitle => 'Bài viết';

  @override
  String get blogPostLoading => 'Đang tải bài viết…';

  @override
  String get blogPostNotFoundTitle =>
      'Bài viết này không còn hoặc chưa được đăng';

  @override
  String get blogPostNotFoundBody =>
      'Có thể đường dẫn bị sai, hoặc bài đã được gỡ. Bạn xem các bài khác trong blog nhé.';

  @override
  String get blogBackToList => 'Tất cả bài viết';

  @override
  String get blogTagsOfPost => 'Chủ đề';

  @override
  String get blogImageBlocked =>
      'Ảnh không hiển thị vì không dùng địa chỉ https.';

  @override
  String get blogImageFailed => 'Chưa tải được ảnh.';

  @override
  String get blogEntryTitle => 'Blog';

  @override
  String get blogEntrySubtitle => 'Mẹo học và cách chọn gia sư';

  @override
  String get blogLoadMoreRetry => 'Thử tải thêm';

  @override
  String get gamificationKindQuizBattlePlayed => 'Chơi một trận đấu trí';

  @override
  String get gamificationKindQuizBattleWon => 'Thắng một trận đấu trí';

  @override
  String get battleTitle => 'Đấu trí';

  @override
  String get battleEntryTooltip => 'Đấu trí 1–1';

  @override
  String get battleTabPlay => 'Chơi';

  @override
  String get battleTabHistory => 'Lịch sử';

  @override
  String get battleTabLeaderboard => 'Xếp hạng';

  @override
  String get battleIntro =>
      'Đấu 5 câu trắc nghiệm với một học viên khác, mỗi câu 20 giây. Đúng và nhanh thì điểm cao hơn.';

  @override
  String get battleSubjectLabel => 'Chọn môn';

  @override
  String get battleAnySubject => 'Mọi môn';

  @override
  String get battleSubjectsError =>
      'Chưa tải được danh sách môn. Bạn vẫn đấu được ở mọi môn.';

  @override
  String get battleQuick => 'Ghép nhanh';

  @override
  String get battleCreate => 'Tạo phòng riêng';

  @override
  String get battleJoinTitle => 'Vào bằng mã';

  @override
  String get battleCodeLabel => 'Mã phòng';

  @override
  String get battleCodeHint => '6 ký tự';

  @override
  String get battleCodeInvalid => 'Mã phòng gồm 6 ký tự.';

  @override
  String get battleJoin => 'Vào phòng';

  @override
  String get battleHistoryEmptyTitle => 'Chưa có trận nào';

  @override
  String get battleHistoryEmptyBody =>
      'Ghép nhanh hoặc tạo phòng để đấu trận đầu tiên.';

  @override
  String battleHistoryVs(String name) {
    return 'Gặp $name';
  }

  @override
  String get battleHistoryNoOpponent => 'Chưa có đối thủ';

  @override
  String battleHistoryScore(String mine, String theirs) {
    return '$mine – $theirs';
  }

  @override
  String get battleHistoryRejoin => 'Vào lại';

  @override
  String get battleStatusWaiting => 'Đang chờ đối thủ';

  @override
  String get battleStatusInProgress => 'Đang đấu';

  @override
  String get battleStatusExpired => 'Hết hạn';

  @override
  String get battleStatusAbandoned => 'Bỏ dở';

  @override
  String get battleOutcomeWin => 'Thắng';

  @override
  String get battleOutcomeLoss => 'Thua';

  @override
  String get battleOutcomeDraw => 'Hoà';

  @override
  String get battlePeriodWeek => 'Tuần này';

  @override
  String get battlePeriodAll => 'Tất cả';

  @override
  String get battleLeaderboardEmptyTitle => 'Chưa có ai trên bảng';

  @override
  String get battleLeaderboardEmptyBody =>
      'Thắng một trận để có tên trên bảng xếp hạng.';

  @override
  String battleLeaderboardRecord(String wins, String matches) {
    return '$wins/$matches trận thắng';
  }

  @override
  String battleLeaderboardScore(String score) {
    return '$score điểm';
  }

  @override
  String battleLeaderboardRowLabel(
    String rank,
    String name,
    String record,
    String score,
  ) {
    return 'Hạng $rank, $name, $record, $score';
  }

  @override
  String get battleYou => 'Bạn';

  @override
  String get battleJoining => 'Đang vào phòng…';

  @override
  String get battleJoinFailedTitle => 'Chưa vào được phòng';

  @override
  String get battleUnavailableTitle => 'Không vào được phòng';

  @override
  String get battleUnavailableBody =>
      'Phòng không tồn tại, đã hết hạn hoặc bạn không phải người chơi của trận này.';

  @override
  String get battleBackToLobby => 'Về sảnh';

  @override
  String get battleRoomCode => 'Mã phòng';

  @override
  String battleRoomCodeSemantic(String code) {
    return 'Mã phòng: $code';
  }

  @override
  String get battleCopyCode => 'Sao chép mã';

  @override
  String battleCodeCopied(String code) {
    return 'Đã sao chép mã $code';
  }

  @override
  String get battleShareHint => 'Gửi mã này cho bạn bè để cùng đấu.';

  @override
  String get battleWaitingOpponent => 'Đang chờ đối thủ vào phòng…';

  @override
  String get battleWaitingNote => 'Cần đủ hai người, và cả hai bấm Sẵn sàng.';

  @override
  String battleOpponentJoined(String name) {
    return '$name đã vào phòng. Bấm Sẵn sàng khi bạn muốn bắt đầu.';
  }

  @override
  String battleReadyWaiting(String name) {
    return 'Bạn đã sẵn sàng. Chờ $name…';
  }

  @override
  String get battleReadyButton => 'Sẵn sàng';

  @override
  String get battleReadyDone => 'Đã sẵn sàng';

  @override
  String get battleReadyLabel => 'Sẵn sàng';

  @override
  String get battleNotReadyLabel => 'Chưa sẵn sàng';

  @override
  String get battleStartingIn => 'Bắt đầu sau';

  @override
  String get battleCountdownGo => 'Bắt đầu!';

  @override
  String battleCountdownSemantic(String seconds) {
    return 'Bắt đầu sau $seconds giây';
  }

  @override
  String get battleNextQuestion => 'Chờ câu tiếp theo…';

  @override
  String battleQuestionOf(String index, String total) {
    return 'Câu $index/$total';
  }

  @override
  String battleTimeLeftSemantic(String seconds) {
    return 'Còn $seconds giây';
  }

  @override
  String battleOptionLabel(String letter, String text) {
    return 'Đáp án $letter: $text';
  }

  @override
  String get battleOptionChosen => 'Bạn đã chọn';

  @override
  String get battleOptionCorrect => 'Đáp án đúng';

  @override
  String get battleOptionWrong => 'Bạn chọn sai';

  @override
  String get battlePickPrompt => 'Chọn một đáp án.';

  @override
  String get battleYouAnswered => 'Bạn đã chọn, chờ kết quả.';

  @override
  String battleOpponentAnswered(String name) {
    return '$name đã trả lời.';
  }

  @override
  String battleOpponentThinking(String name) {
    return '$name đang suy nghĩ…';
  }

  @override
  String get battleCorrect => 'Chính xác!';

  @override
  String get battleWrong => 'Chưa đúng';

  @override
  String get battleTimeUp => 'Hết giờ';

  @override
  String battlePointsGained(String points) {
    return '+$points điểm';
  }

  @override
  String get battleExplanation => 'Giải thích';

  @override
  String battleOpponentNoAnswer(String name) {
    return '$name không trả lời kịp.';
  }

  @override
  String battleOpponentCorrect(String name, String points) {
    return '$name trả lời đúng (+$points điểm).';
  }

  @override
  String battleOpponentWrongResult(String name) {
    return '$name trả lời sai.';
  }

  @override
  String get battleResultWin => 'Bạn thắng!';

  @override
  String get battleResultLoss => 'Bạn thua rồi';

  @override
  String get battleResultDraw => 'Hoà nhau';

  @override
  String get battleResultEnded => 'Trận đã kết thúc';

  @override
  String get battleResultWinByDisconnect => 'Đối thủ rời trận nên bạn thắng.';

  @override
  String get battleResultLossByDisconnect =>
      'Bạn mất kết nối quá lâu nên bị xử thua.';

  @override
  String get battleNoXpNote =>
      'Trận bỏ dở không tính điểm kinh nghiệm hay xếp hạng.';

  @override
  String battleCorrectCount(String count, String total) {
    return '$count/$total câu đúng';
  }

  @override
  String get battleWinnerTag => 'người thắng';

  @override
  String get battlePlayAgain => 'Đấu lại';

  @override
  String get battleReconnecting =>
      'Đang kết nối lại… Trận được giữ cho bạn trong 30 giây.';

  @override
  String get battleReconnectingShort => 'Đang kết nối lại…';

  @override
  String battleOpponentOffline(String name) {
    return '$name mất kết nối. Quá 30 giây chưa quay lại thì bạn thắng.';
  }

  @override
  String get battleLeaveTitle => 'Rời trận?';

  @override
  String get battleLeaveBody =>
      'Rời giữa trận, bạn sẽ bị xử thua nếu không quay lại trong 30 giây.';

  @override
  String get battleLeaveStay => 'Ở lại';

  @override
  String get battleLeaveConfirm => 'Rời trận';

  @override
  String get breakTimerOpen => 'Đồng hồ giải lao';

  @override
  String get breakTimerSetupHint =>
      'Cả lớp cùng thấy đồng hồ. Hết giờ học, mọi máy reo, rung và hiện bài tập mắt.';

  @override
  String get breakTimerStudy => 'Học';

  @override
  String get breakTimerRest => 'Nghỉ';

  @override
  String breakTimerMinutes(int minutes) {
    return '$minutes phút';
  }

  @override
  String get breakTimerPresets => 'Chu kỳ gợi ý';

  @override
  String get breakTimerPresetQuick => '1 / 1 · thử nhanh';

  @override
  String breakTimerDecrease(String label) {
    return 'Giảm $label';
  }

  @override
  String breakTimerIncrease(String label) {
    return 'Tăng $label';
  }

  @override
  String get breakTimerStart => 'Bắt đầu';

  @override
  String get breakTimerRestart => 'Đặt lại từ đầu';

  @override
  String get breakTimerStop => 'Dừng đồng hồ';

  @override
  String get breakTimerPhaseStudy => 'Đang học';

  @override
  String get breakTimerPhaseRest => 'Giải lao';

  @override
  String breakTimerChipSemantics(String phase, String time) {
    return '$phase, còn $time. Chạm để xem, kéo để di chuyển.';
  }

  @override
  String breakTimerStudentInfo(int study, int rest) {
    return 'Gia sư đặt $study phút học, $rest phút nghỉ. Máy bạn sẽ reo và rung khi đổi giờ, kể cả khi app ở nền.';
  }

  @override
  String get breakTimerStarted => 'Đã bật đồng hồ giải lao cho cả lớp';

  @override
  String get breakTimerStopped => 'Đã dừng đồng hồ giải lao';

  @override
  String get breakAlertIssuesTitle =>
      'Chuông hết giờ có thể không reo khi bạn rời app';

  @override
  String get breakAlertIssuesHide => 'Ẩn hướng dẫn';

  @override
  String get breakAlertIssueNotifications =>
      'Chưa cho phép thông báo: rời app hoặc tắt màn hình sẽ không có chuông.';

  @override
  String get breakAlertIssueExact =>
      'Chưa cho phép báo thức chính xác: máy ngủ có thể reo trễ vài phút.';

  @override
  String get breakAlertIssueFullScreen =>
      'Chưa cho phép hiện toàn màn hình: tắt màn hình chỉ có chuông, không bật màn nghỉ.';

  @override
  String get breakAlertIssueFix => 'Cho phép';

  @override
  String get breakNotifChannel => 'Đồng hồ giải lao';

  @override
  String get breakNotifChannelDesc =>
      'Báo giờ nghỉ và giờ học lại trong phòng học';

  @override
  String get breakNotifRestTitle => 'Đến giờ giải lao';

  @override
  String get breakNotifRestBody =>
      'Rời mắt khỏi màn hình và làm vài bài tập mắt nhé.';

  @override
  String get breakNotifStudyTitle => 'Hết giờ nghỉ';

  @override
  String get breakNotifStudyBody => 'Quay lại lớp học tiếp nào.';

  @override
  String get breakScreenTitle => 'Giải lao';

  @override
  String breakScreenRemaining(String time) {
    return 'Còn $time rồi học tiếp';
  }

  @override
  String breakScreenStep(int current, int total) {
    return 'Bài $current/$total';
  }

  @override
  String get breakScreenBack => 'Quay lại lớp';

  @override
  String get breakScreenNext => 'Bài tiếp';

  @override
  String get eyeFarTitle => 'Nhìn xa';

  @override
  String get eyeFarBody => 'Nhìn một vật cách bạn khoảng 6 mét trong 20 giây.';

  @override
  String get eyeBlinkTitle => 'Chớp mắt chậm';

  @override
  String get eyeBlinkBody => 'Chớp mắt thật chậm 10 lần cho mắt đỡ khô.';

  @override
  String get eyeFollowTitle => 'Dõi theo chấm';

  @override
  String get eyeFollowBody => 'Giữ đầu yên, chỉ đưa mắt theo chấm tròn.';

  @override
  String get eyePalmTitle => 'Ủ ấm mắt';

  @override
  String get eyePalmBody =>
      'Xoa hai lòng bàn tay cho ấm rồi áp nhẹ lên mắt đang nhắm.';

  @override
  String get reactUnderstood => 'Đã hiểu';

  @override
  String get reactSlowDown => 'Chậm lại';

  @override
  String get reactRaiseHand => 'Giơ tay';

  @override
  String get reactLowerHand => 'Hạ tay';

  @override
  String get reactBarLabel => 'Phản hồi nhanh cho gia sư';

  @override
  String get meterTitle => 'Mức hiểu bài';

  @override
  String get meterNoSignal => 'Chưa có tín hiệu';

  @override
  String meterValue(int percent) {
    return '$percent%';
  }

  @override
  String meterCounts(int understood, int slow) {
    return '$understood đã hiểu · $slow chậm lại (5 phút gần nhất)';
  }

  @override
  String handRaisedBanner(String name) {
    return '$name đang giơ tay';
  }

  @override
  String get handRaisedMine => 'Bạn đang giơ tay — gia sư đã thấy.';

  @override
  String get accountThemeTitle => 'Giao diện';

  @override
  String get accountThemeSystem => 'Theo máy';

  @override
  String get accountThemeLight => 'Sáng';

  @override
  String get accountThemeDark => 'Tối';

  @override
  String get classToolsMenu => 'Công cụ lớp';

  @override
  String get lectureConsentTitle => 'Gia sư đang ghi lời giảng';

  @override
  String get lectureConsentBody =>
      'Giọng của gia sư được chép thành chữ trên máy chủ của lớp để bạn bấm \"Em chưa hiểu\" và nhận tóm tắt buổi học. Giọng của bạn không được ghi, âm thanh không được lưu; phần chữ được giữ 30 ngày rồi tự xoá.';

  @override
  String get lectureConsentAccept => 'Đã hiểu, vào học';

  @override
  String get lectureConsentLeave => 'Rời lớp';

  @override
  String get lectureRecordStart => 'Ghi lời giảng';

  @override
  String get lectureRecordStop => 'Dừng ghi lời giảng';

  @override
  String get liveTranscriptTitle => 'Đang ghi lời giảng';

  @override
  String get liveTranscriptWaiting =>
      'Chờ câu đầu tiên… (máy chủ chép mỗi khúc ~15 giây)';

  @override
  String get liveTranscriptExpand => 'Mở lời giảng trực tiếp';

  @override
  String get liveTranscriptCollapse => 'Thu gọn lời giảng';

  @override
  String get lectureRecordingBanner =>
      'Đang ghi lời giảng — chỉ giọng gia sư, chép thành chữ trên máy chủ của lớp, không lưu âm thanh.';

  @override
  String get lectureRetrying => 'Mạng chập chờn, đang gửi lại đoạn lời giảng…';

  @override
  String get lectureMicFailed =>
      'Máy này không mở được micro để ghi lời giảng trong lúc gọi video.';

  @override
  String get lectureStopped => 'Đã dừng ghi lời giảng.';

  @override
  String get notUnderstoodButton => 'Em chưa hiểu — nhờ trợ giảng giảng lại';

  @override
  String get notUnderstoodQuestion =>
      'Em chưa hiểu phần thầy/cô vừa giảng. Giải thích lại giúp em từng bước nhé.';

  @override
  String get notUnderstoodNoLecture =>
      'Gia sư chưa bật \"Ghi lời giảng\" nên trợ giảng chưa biết thầy/cô vừa giảng gì. Gia sư đã nhận tín hiệu \"Chậm lại\".';

  @override
  String get notUnderstoodWaitingLecture =>
      'Lời giảng đang được chép (đoạn đầu cần khoảng 15–30 giây). Gia sư đã nhận tín hiệu \"Chậm lại\" — thử lại sau ít giây nhé.';

  @override
  String get notUnderstoodAskAnyway => 'Tự hỏi';

  @override
  String get lectureMicSilent =>
      'Micro không thu được tiếng. Máy ảo Android: Extended controls › Microphone › bật \"Virtual microphone uses host audio input\".';

  @override
  String get lectureMicSilentWithSample =>
      'Micro không thu được tiếng (máy ảo?). Dùng lời giảng ghi sẵn để demo.';

  @override
  String get lectureUseSample => 'Dùng lời giảng mẫu';

  @override
  String get lectureSampleOn =>
      'Đang phát lời giảng mẫu thay micro — vẫn chép bằng Whisper như thật.';

  @override
  String get lectureSampleBanner =>
      'Đang dùng lời giảng mẫu (bản ghi sẵn) thay micro.';

  @override
  String get groupMemberUnknown => 'Thành viên lớp';

  @override
  String groupRoomPeople(int count) {
    return '$count người';
  }

  @override
  String get groupTileCameraOff => 'Chưa bật camera';

  @override
  String get groupTileAbsent => 'Chưa vào lớp';

  @override
  String get groupTileTutor => 'Gia sư';

  @override
  String get groupTileHand => 'đang giơ tay';

  @override
  String get groupClassesTitle => 'Lớp học nhóm';

  @override
  String get groupClassesIntroStudent =>
      'Học cùng 2–4 bạn với một gia sư. Đặt chỗ trước giờ học, đến giờ vào phòng như buổi 1-1.';

  @override
  String get groupClassesIntroTutor =>
      'Mở lớp cho 2–4 học viên cùng lúc. Học viên đặt chỗ, bạn dạy tất cả trong một phòng chung.';

  @override
  String get groupClassesTabOpen => 'Đang mở';

  @override
  String get groupClassesTabMine => 'Lớp của tôi';

  @override
  String get groupClassesEmptyOpen => 'Chưa có lớp nhóm nào sắp diễn ra.';

  @override
  String get groupClassesEmptyMine => 'Bạn chưa có lớp nhóm nào.';

  @override
  String groupClassSeats(int left, int capacity) {
    return 'Còn $left/$capacity chỗ';
  }

  @override
  String get groupClassFull => 'Đã đủ chỗ';

  @override
  String groupClassPrice(String price) {
    return '$price / học viên';
  }

  @override
  String get groupClassFree => 'Miễn phí';

  @override
  String groupClassBy(String name) {
    return 'Gia sư $name';
  }

  @override
  String get groupClassEnroll => 'Đặt chỗ';

  @override
  String get groupClassLeave => 'Huỷ chỗ';

  @override
  String get groupClassJoin => 'Vào lớp';

  @override
  String get groupClassCancel => 'Huỷ lớp';

  @override
  String get groupClassCancelled => 'Đã huỷ';

  @override
  String get groupClassEnrolled =>
      'Đã đặt chỗ. Bạn vào lớp được từ 15 phút trước giờ học.';

  @override
  String get groupClassLeft => 'Đã huỷ chỗ.';

  @override
  String get groupClassCancelTitle => 'Huỷ lớp nhóm?';

  @override
  String get groupClassCancelBody =>
      'Học viên đã đặt chỗ sẽ nhận thông báo lớp bị huỷ.';

  @override
  String get groupClassKeep => 'Giữ lớp';

  @override
  String groupClassStudents(String names) {
    return 'Học viên: $names';
  }

  @override
  String get groupClassNoStudents => 'Chưa có học viên đặt chỗ.';

  @override
  String get groupClassCreate => 'Mở lớp';

  @override
  String get groupClassCreateTitle => 'Mở lớp học nhóm';

  @override
  String get groupClassFieldTitle => 'Tên lớp';

  @override
  String get groupClassFieldDescription => 'Mô tả (không bắt buộc)';

  @override
  String get groupClassFieldSubject => 'Môn học';

  @override
  String get groupClassFieldDate => 'Ngày học';

  @override
  String get groupClassFieldTime => 'Giờ bắt đầu';

  @override
  String get groupClassFieldDuration => 'Thời lượng';

  @override
  String groupClassMinutes(int minutes) {
    return '$minutes phút';
  }

  @override
  String get groupClassFieldCapacity => 'Số học viên tối đa';

  @override
  String get groupClassFieldPrice => 'Học phí mỗi học viên (đồng)';

  @override
  String get groupClassPriceNote =>
      'Đợt này ứng dụng chỉ hiển thị học phí, chưa thu tiền lớp nhóm.';

  @override
  String get groupClassTitleRequired => 'Nhập tên lớp (tối đa 120 ký tự).';

  @override
  String get groupClassPriceInvalid =>
      'Học phí là số nguyên từ 0 đến 5.000.000 đồng.';

  @override
  String get groupClassCreated => 'Đã mở lớp.';

  @override
  String groupAssistantTitle(String title) {
    return 'Lớp nhóm: $title';
  }

  @override
  String get liveQuizMenu => 'Kiểm tra nhanh';

  @override
  String get liveQuizTitle => 'Kiểm tra nhanh';

  @override
  String get liveQuizGenerating => 'Trợ giảng đang soạn 3 câu hỏi…';

  @override
  String get liveQuizGeneratingHint =>
      'Lấy từ khoảng 10 phút lời giảng gần nhất (chưa ghi thì từ tài liệu buổi học). Thường mất 20–60 giây.';

  @override
  String get liveQuizGetReady => 'Chuẩn bị!';

  @override
  String get liveQuizGetReadyHint =>
      '3 câu, mỗi câu 20 giây. Trả lời nhanh được thêm điểm.';

  @override
  String liveQuizQuestionOf(int current, int total) {
    return 'Câu $current/$total';
  }

  @override
  String get liveQuizSourceLecture => 'Từ lời giảng vừa rồi';

  @override
  String get liveQuizSourceMaterials => 'Từ tài liệu buổi học';

  @override
  String liveQuizAnswered(int count, int total) {
    return '$count/$total bạn đã trả lời';
  }

  @override
  String get liveQuizWaiting => 'Đã chọn. Chờ hết giờ để xem đáp án…';

  @override
  String liveQuizCorrect(int points) {
    return 'Chính xác! +$points điểm';
  }

  @override
  String get liveQuizWrong => 'Chưa đúng — xem giải thích nhé';

  @override
  String get liveQuizMissed => 'Bạn chưa kịp trả lời câu này';

  @override
  String liveQuizNextIn(int seconds) {
    return 'Câu tiếp theo sau $seconds giây';
  }

  @override
  String liveQuizResultIn(int seconds) {
    return 'Xem kết quả sau $seconds giây';
  }

  @override
  String liveQuizSecondsLeft(int seconds) {
    return '$seconds giây';
  }

  @override
  String get liveQuizLeaderboard => 'Bảng xếp hạng';

  @override
  String get liveQuizFinished => 'Kết quả kiểm tra nhanh';

  @override
  String get liveQuizWinnerYou => 'Bạn đứng đầu lớp!';

  @override
  String liveQuizWinner(String name) {
    return '$name đứng đầu lớp!';
  }

  @override
  String get liveQuizNoWinner => 'Chưa ai ghi điểm lần này.';

  @override
  String liveQuizPoints(int points) {
    return '$points điểm';
  }

  @override
  String liveQuizCorrectCount(int count) {
    return '$count câu đúng';
  }

  @override
  String get liveQuizYou => 'Bạn';

  @override
  String get liveQuizClose => 'Quay lại lớp';

  @override
  String get liveQuizStop => 'Dừng';

  @override
  String get liveQuizStopped => 'Gia sư đã dừng bài kiểm tra.';

  @override
  String get liveQuizAnswerKey => 'Đáp án đúng';

  @override
  String get liveQuizErrorTitle => 'Chưa soạn được câu hỏi';

  @override
  String get liveQuizRetry => 'Thử lại';

  @override
  String liveQuizOptionLabel(String letter, String text) {
    return 'Đáp án $letter: $text';
  }

  @override
  String get aiEntryHomework => 'Chụp bài tập';

  @override
  String get aiEntryHomeworkHint =>
      'Chụp đề bài, nhận gợi ý từng bước — không đưa đáp án ngay';

  @override
  String get hwTitle => 'Chụp bài tập';

  @override
  String get hwHeadline => 'Bí bài nào, chụp lên đây';

  @override
  String get hwIntro =>
      'Trợ giảng đọc đề trong ảnh rồi gợi ý từng bước để bạn tự giải. Đáp án chỉ hiện khi bạn đã xem hết gợi ý.';

  @override
  String get hwHow1 => 'Chụp rõ đề bài, đủ sáng, không bị nghiêng nhiều.';

  @override
  String get hwHow2 => 'Kiểm tra lại đề máy đọc được, sửa chỗ sai.';

  @override
  String get hwHow3 => 'Mở từng gợi ý, thử làm trước khi xem bước tiếp.';

  @override
  String get hwCamera => 'Chụp ảnh đề bài';

  @override
  String get hwGallery => 'Chọn ảnh có sẵn';

  @override
  String get hwTypeInstead => 'Hoặc gõ đề bài';

  @override
  String get hwPhotoLabel => 'Ảnh đề bài vừa chụp';

  @override
  String get hwReading => 'Đang đọc đề trong ảnh…';

  @override
  String get hwReadingHint =>
      'Đọc ảnh chạy trên máy chủ của lớp, không gửi ra ngoài. Lần đầu có thể mất 20–30 giây.';

  @override
  String get hwVisionUnavailable =>
      'Máy chủ chưa đọc được ảnh. Bạn gõ đề bài vào ô dưới đây để nhận gợi ý nhé.';

  @override
  String get hwProblemLabel => 'Đề bài';

  @override
  String hwProblemCheck(String seconds) {
    return 'Máy đọc trong $seconds giây. Kiểm tra lại và sửa chỗ sai trước khi xin gợi ý.';
  }

  @override
  String get hwProblemTypeHint =>
      'Gõ đề bài, công thức có thể viết thường (x^2) hoặc trong dấu \$…\$.';

  @override
  String get hwProblemPlaceholder =>
      'Ví dụ: Giải phương trình 2x^2 - 7x + 3 = 0';

  @override
  String get hwPreview => 'Xem trước công thức';

  @override
  String get hwSolve => 'Xin gợi ý từng bước';

  @override
  String get hwRetake => 'Chụp lại';

  @override
  String get hwPhotoInstead => 'Chụp ảnh đề thay vì gõ';

  @override
  String get hwSolving => 'Trợ giảng đang nghĩ các bước…';

  @override
  String get hwSolvingHint =>
      'Trợ giảng lập phương trình, máy giải và thế lại kiểm tra, rồi mới viết gợi ý.';

  @override
  String get hwSolvingHintFast => 'Chế độ nhanh (model 3B): thường 10–30 giây.';

  @override
  String get hwSolvingHintFull =>
      'Model 7B giải kỹ: thường 60–120 giây trên máy chủ của lớp.';

  @override
  String get hwSolvingSlow =>
      'Lâu hơn thường lệ — máy chủ AI có thể đang bận. Bạn cứ chờ, hoặc quay lại thử sau.';

  @override
  String get hwPhaseQueued => 'Đang chờ tới lượt máy AI…';

  @override
  String get hwPhasePlanning => 'Lập phương trình, máy giải và thế lại';

  @override
  String get hwPhaseVerifying => 'Đối chiếu với từng câu của đề';

  @override
  String get hwPhaseWriting => 'Viết các bước gợi ý';

  @override
  String get hwPhaseDone => 'đã xong';

  @override
  String get hwPhaseActive => 'đang làm';

  @override
  String get hwPhasePending => 'chưa tới';

  @override
  String hwPhaseSeconds(int seconds) {
    return '$seconds giây';
  }

  @override
  String hwSolvingElapsed(int seconds) {
    return 'Đã chờ $seconds giây';
  }

  @override
  String get hwRequirements => 'Đề yêu cầu';

  @override
  String hwLocked(int number) {
    return 'Bước $number · mở khi bạn cần';
  }

  @override
  String hwNextHint(int current, int total) {
    return 'Gợi ý tiếp ($current/$total)';
  }

  @override
  String get hwTryFirst =>
      'Bạn đã xem hết gợi ý. Thử tự làm ra kết quả rồi hãy đối chiếu nhé.';

  @override
  String get hwShowAnswer => 'Xem đáp án';

  @override
  String get hwAnswer => 'Đáp án';

  @override
  String get hwAnswerChecked =>
      'Máy đã giải lại, thế số vào từng câu của đề và kiểm tra đáp số này.';

  @override
  String get hwAnswerUnchecked =>
      'Em hãy tự kiểm tra lại: thế đáp số vào từng câu của đề xem có khớp không. Máy chưa chắc cách lập này đúng đề.';

  @override
  String hwTook(String seconds) {
    return 'Trợ giảng soạn trong $seconds giây · chạy trên máy';
  }

  @override
  String get hwEdit => 'Sửa đề';

  @override
  String get hwAnother => 'Bài khác';

  @override
  String get aiEntryVoice => 'Hỏi bằng giọng nói';

  @override
  String get aiEntryVoiceHint =>
      'Giữ nút, nói câu hỏi; trợ giảng trả lời và đọc to';

  @override
  String get voiceTitle => 'Hỏi bằng giọng nói';

  @override
  String get voiceHeadline => 'Cứ nói, trợ giảng nghe';

  @override
  String get voiceIntro =>
      'Giữ nút micro và nói câu hỏi bằng tiếng Việt, thả tay để gửi. Trợ giảng trả lời bằng chữ và đọc to từng câu. Lời nói được chép trên máy chủ của lớp, không gửi ra ngoài.';

  @override
  String get voiceModeLabel => 'Cách trả lời';

  @override
  String get voiceModeExplain => 'Giải thích';

  @override
  String get voiceModeHint => 'Chỉ gợi ý';

  @override
  String get voiceTryLabel => 'Thử hỏi';

  @override
  String get voiceExample1 =>
      'Đạo hàm của x bình phương là gì, giải thích giúp em';

  @override
  String get voiceExample2 => 'Khi nào dùng thì hiện tại hoàn thành';

  @override
  String get voiceMissing =>
      'Máy chưa có giọng đọc tiếng Việt nên chỉ hiện chữ. Cài thêm trong Cài đặt › Chuyển văn bản thành giọng nói.';

  @override
  String get voiceMute => 'Tắt đọc to';

  @override
  String get voiceUnmute => 'Bật đọc to';

  @override
  String get voiceYouAsked => 'Bạn hỏi';

  @override
  String get voiceThinking => 'Trợ giảng đang nghĩ…';

  @override
  String get voiceAnswering => 'Đang trả lời · giữ nút để hỏi chen';

  @override
  String get voiceTranscribing => 'Đang chép lời bạn nói…';

  @override
  String voiceListening(String time) {
    return 'Đang nghe $time · thả tay để gửi';
  }

  @override
  String get voiceReleaseToCancel => 'Thả tay để huỷ';

  @override
  String get voiceHold => 'Giữ nút để nói';

  @override
  String get voiceHoldButton => 'Giữ để nói câu hỏi';

  @override
  String get voiceTooShort =>
      'Giữ nút trong lúc nói nhé, thả tay khi nói xong.';

  @override
  String get voiceNotHeard =>
      'Chưa nghe rõ. Bạn nói gần micro hơn rồi thử lại nhé.';

  @override
  String get voiceStop => 'Dừng';

  @override
  String get voiceStopped => 'Đã dừng.';

  @override
  String get voiceStopReading => 'Dừng đọc';

  @override
  String get voiceReadAgain => 'Đọc lại';

  @override
  String voiceHeard(String seconds) {
    return 'Nói $seconds giây';
  }

  @override
  String voiceTranscribed(String seconds) {
    return 'chép $seconds giây';
  }

  @override
  String voiceFirstWord(String seconds) {
    return 'chữ đầu sau $seconds giây';
  }

  @override
  String get voiceMicWhy =>
      'Trợ giảng cần micro để nghe câu hỏi. Lời nói chỉ được chép thành chữ trên máy chủ của lớp và không lưu lại.';

  @override
  String get voiceMicBlocked =>
      'Micro đang bị chặn. Bật lại trong cài đặt của ứng dụng để hỏi bằng giọng nói.';

  @override
  String get voiceAllowMic => 'Cho phép micro';

  @override
  String get voiceOpenSettings => 'Mở cài đặt';

  @override
  String get voiceLater => 'Để sau';

  @override
  String get voiceConversationTitle => 'Hỏi bằng giọng nói';

  @override
  String get speechLexicon =>
      'Delta=đen ta;delta=đen ta;alpha=an pha;beta=bê ta;gamma=gam ma;lambda=lam đa;theta=tê ta;pi=pi;pm=cộng trừ;mp=trừ cộng;cdot=nhân;times=nhân;mul=nhân;div=chia;leq=nhỏ hơn hoặc bằng;le=nhỏ hơn hoặc bằng;geq=lớn hơn hoặc bằng;ge=lớn hơn hoặc bằng;neq=khác;ne=khác;approx=xấp xỉ;infty=vô cùng;Rightarrow=suy ra;rightarrow=tiến tới;to=tiến tới;Leftrightarrow=tương đương;in=thuộc;sin=sin;cos=cos;tan=tang;cot=cotang;log=lốc;ln=lốc nê pe;lim=giới hạn;int=tích phân;sum=tổng;circ=độ;angle=góc;perp=vuông góc;parallel=song song;eq=bằng;plus=cộng;minus=trừ;lt=nhỏ hơn;gt=lớn hơn;frac=%a phần %b;sqrt=căn của %a;root=căn bậc %n của %a;pow=mũ %e;pow2=bình phương;pow3=lập phương';

  @override
  String get aiEntryFocus => 'Học tập trung';

  @override
  String get aiEntryFocusHint => 'Học là cây lớn dần — rời ứng dụng là cây héo';

  @override
  String get gamificationKindFocusCompleted => 'Hoàn thành phiên tập trung';

  @override
  String get focusTitle => 'Học tập trung';

  @override
  String focusHeadline(int minutes) {
    return 'Trồng một cây trong $minutes phút';
  }

  @override
  String get focusIntro =>
      'Bấm bắt đầu rồi học. Cây lớn dần theo thời gian. Rời ứng dụng quá 10 giây thì cây sẽ héo; màn hình được giữ sáng suốt phiên.';

  @override
  String get focusStatToday => 'phiên hôm nay';

  @override
  String get focusStatMinutes => 'phút tập trung';

  @override
  String get focusStatXp => 'XP từ tập trung';

  @override
  String get focusStatXpToday => 'XP hôm nay';

  @override
  String get focusStatStreak => 'ngày liên tiếp';

  @override
  String focusTotals(int minutes, int xp) {
    return 'Tổng cộng $minutes phút · $xp XP';
  }

  @override
  String focusGardenCount(int count) {
    return '$count cây đã trồng';
  }

  @override
  String get focusStageSprout => 'Mầm vừa nhú…';

  @override
  String get focusStageYoung => 'Cây non đang lớn!';

  @override
  String get focusStageAlmost => 'Sắp thành cây rồi!';

  @override
  String focusTodayLine(int xp, int days) {
    return '$xp XP hôm nay · chuỗi $days ngày';
  }

  @override
  String focusXpLeft(int count) {
    return 'Hôm nay còn $count phiên được cộng XP.';
  }

  @override
  String get focusXpNone =>
      'Hôm nay đã đủ phiên tính XP; bạn vẫn trồng cây được.';

  @override
  String focusStart(int minutes) {
    return 'Bắt đầu $minutes phút';
  }

  @override
  String get focusGarden => 'Khu vườn của bạn';

  @override
  String get focusGardenEmpty => 'Chưa có cây nào. Phiên đầu tiên sẽ ở đây.';

  @override
  String focusTreeCompleted(String time) {
    return 'Cây đã lớn, $time';
  }

  @override
  String focusTreeWilted(String time) {
    return 'Cây héo, $time';
  }

  @override
  String focusTimeLeft(String time) {
    return 'Còn $time';
  }

  @override
  String get focusGrowing => 'Cây đang lớn · đừng rời ứng dụng nhé';

  @override
  String get focusSaving => 'Đang ghi nhận…';

  @override
  String get focusGiveUp => 'Bỏ cuộc';

  @override
  String get focusGiveUpTitle => 'Bỏ cuộc?';

  @override
  String get focusGiveUpBody => 'Cây đang trồng sẽ héo và không được cộng XP.';

  @override
  String get focusGiveUpConfirm => 'Bỏ cuộc';

  @override
  String get focusKeepGoing => 'Học tiếp';

  @override
  String get focusWiltedTitle => 'Cây đã héo';

  @override
  String focusWiltedLeft(int seconds) {
    return 'Bạn rời ứng dụng $seconds giây nên cây không chịu nổi.';
  }

  @override
  String get focusWiltedGaveUp =>
      'Bạn đã dừng giữa chừng. Lần sau cố thêm chút nữa nhé.';

  @override
  String get focusWiltedInterrupted =>
      'Phiên bị gián đoạn nên cây không lớn tiếp được.';

  @override
  String get focusDoneTitle => 'Một cây mới trong vườn';

  @override
  String focusDoneXp(int xp) {
    return '+$xp XP';
  }

  @override
  String get focusDoneCapped =>
      'Hôm nay đã đủ 4 phiên tính XP, nhưng cây vẫn được trồng.';

  @override
  String focusDoneToday(int count) {
    return 'Phiên thứ $count hôm nay. Nghỉ 5 phút rồi học tiếp nhé.';
  }

  @override
  String get focusAgain => 'Trồng cây mới';

  @override
  String get focusLoadFailed => 'Không tải được khu vườn.';

  @override
  String get focusRetry => 'Thử lại';

  @override
  String get aiCardSwipeHint => 'Vuốt phải: nhớ · trái: chưa';

  @override
  String get aiCardStampKnown => 'Nhớ rồi';

  @override
  String get aiCardStampAgain => 'Ôn lại';

  @override
  String aiCardLevel(int level, int max) {
    return 'Mức nhớ $level/$max';
  }

  @override
  String get aiCardLevelNew => 'Thẻ mới';

  @override
  String get aiCardNothingDue => 'Bộ thẻ này chưa đến hạn ôn';

  @override
  String get aiCardNextToday => 'Các thẻ chưa nhớ sẽ chờ bạn ở lần mở sau.';

  @override
  String get aiCardNextTomorrow => 'Lần ôn tới: ngày mai.';

  @override
  String aiCardNextIn(int days, String date) {
    return 'Lần ôn tới: sau $days ngày ($date).';
  }

  @override
  String aiCardReviewAll(int count) {
    return 'Ôn tất cả $count thẻ';
  }

  @override
  String aiCardRetryMissed(int count) {
    return 'Ôn lại $count thẻ chưa nhớ';
  }

  @override
  String get widgetHeading => 'Buổi học tới';

  @override
  String widgetTitle(String subject, String counterpart) {
    return '$subject · $counterpart';
  }

  @override
  String widgetLiveUntil(String time) {
    return 'Đang diễn ra · đến $time';
  }

  @override
  String widgetToday(String time) {
    return 'Hôm nay · $time';
  }

  @override
  String widgetTomorrow(String time) {
    return 'Ngày mai · $time';
  }

  @override
  String widgetOnDay(String day, String time) {
    return '$day · $time';
  }

  @override
  String get widgetNoneTitle => 'Chưa có buổi nào sắp tới';

  @override
  String get widgetNoneDetail => 'Chạm để xem lịch học';

  @override
  String get widgetSignedOutTitle => 'Đăng nhập để xem lịch học';

  @override
  String get widgetSignedOutDetail => 'Gia Sư Việt';

  @override
  String get lessonReviewTitle => 'Ôn lại buổi học';

  @override
  String get lessonReviewHeadline => 'Ôn lại buổi học này';

  @override
  String get lessonReviewIntro =>
      'Trợ giảng đọc lời giảng đã ghi trong buổi (chép bằng Whisper) và bản tóm tắt, rồi soạn thẻ ghi nhớ và vài câu trắc nghiệm để bạn ôn trong năm phút.';

  @override
  String get lessonReviewGetCards => '5–10 thẻ ghi nhớ';

  @override
  String get lessonReviewGetQuiz => '3–5 câu trắc nghiệm';

  @override
  String get lessonReviewPrivacy =>
      'Chỉ dùng nội dung của buổi học này, chạy trên máy chủ của lớp, không gửi ra ngoài.';

  @override
  String get lessonReviewCreate => 'Tạo bài ôn từ buổi này';

  @override
  String get lessonReviewGenerating => 'Trợ giảng đang soạn bài ôn…';

  @override
  String get lessonReviewGeneratingHint =>
      'Thường mất 1–3 phút. Bạn có thể rời màn này — trợ giảng vẫn soạn và sẽ báo khi xong.';

  @override
  String get lessonReviewGeneratingHintFast =>
      'Chế độ nhanh (model 3B): thường 10–40 giây. Bạn có thể rời màn này — trợ giảng vẫn soạn và sẽ báo khi xong.';

  @override
  String lessonReviewQueued(int count) {
    return 'Đang chờ lượt: còn $count bài ôn trước bạn';
  }

  @override
  String get lessonReviewStepRead => 'Đọc lời giảng và tóm tắt buổi học';

  @override
  String get lessonReviewStepCards => 'Soạn thẻ ghi nhớ';

  @override
  String get lessonReviewStepQuiz => 'Soạn câu hỏi trắc nghiệm';

  @override
  String get lessonReviewReady => 'Bài ôn đã sẵn sàng';

  @override
  String lessonReviewReadyBody(int seconds) {
    return 'Soạn trong $seconds giây từ chính buổi học của bạn.';
  }

  @override
  String lessonReviewCards(int count) {
    return '$count thẻ ghi nhớ';
  }

  @override
  String get lessonReviewCardsAction => 'Lật thẻ ôn ngay';

  @override
  String lessonReviewQuiz(int count) {
    return '$count câu trắc nghiệm';
  }

  @override
  String get lessonReviewQuizAction => 'Làm bài';

  @override
  String get lessonReviewQuizMissing =>
      'Lần này trợ giảng chưa soạn được câu hỏi đạt yêu cầu. Bạn vẫn ôn được bằng thẻ ghi nhớ.';

  @override
  String get lessonReviewSaved => 'Cả hai đã lưu trong Nội dung ôn tập.';

  @override
  String get lessonReviewOpenStudy => 'Xem nội dung ôn tập';

  @override
  String get lessonReviewEntry => 'Tạo bài ôn từ buổi này';

  @override
  String get errorWidgetFallback =>
      'Phần này tạm không hiển thị được. Hãy quay lại rồi mở lại màn hình.';

  @override
  String get breakScreenHandNote => 'Nghỉ một chút rồi học tiếp nhé!';

  @override
  String get liveQuizStampWin => 'Giỏi lắm!';

  @override
  String get liveQuizStampTop3 => 'Top 3!';

  @override
  String liveQuizTop3You(String name) {
    return 'Bạn vào top 3! $name đứng đầu.';
  }

  @override
  String gamificationLevelUp(String level) {
    return 'Lên cấp $level! Giỏi lắm.';
  }

  @override
  String get guestInviteMenu => 'Mời khách (mã QR)';

  @override
  String get guestInviteTitle => 'Mời khách xem lớp';

  @override
  String get guestInviteLead =>
      'Khách quét mã bằng điện thoại, ghi tên là vào xem lớp, thả cảm xúc và trả lời kiểm tra nhanh. Không cần tài khoản, không có camera hay micro.';

  @override
  String get guestInviteCodeLabel => 'Mã vào lớp';

  @override
  String guestInviteQrLabel(String code) {
    return 'Mã QR vào lớp học thử, mã $code';
  }

  @override
  String guestInviteExpires(String time) {
    return 'Hết hạn lúc $time';
  }

  @override
  String guestInviteCount(int count, int max) {
    return '$count/$max khách đã vào';
  }

  @override
  String get guestInviteNone => 'Chưa có khách nào. Danh sách tự cập nhật.';

  @override
  String get guestInviteRenew => 'Đổi mã';

  @override
  String get guestInviteRevoke => 'Kết thúc mời';

  @override
  String get guestInviteRevoked => 'Đã kết thúc mời khách.';

  @override
  String get guestInviteHandNote => 'quét là vào!';

  @override
  String guestReactionUnderstood(String name) {
    return '$name (khách): Đã hiểu';
  }

  @override
  String guestReactionSlowDown(String name) {
    return '$name (khách): Chậm lại';
  }

  @override
  String get onboardingSkip => 'Bỏ qua';

  @override
  String get onboardingNext => 'Tiếp';

  @override
  String get onboardingDone => 'Bắt đầu học';

  @override
  String onboardingStep(int current, int total) {
    return 'Bước $current/$total';
  }

  @override
  String get onboarding1Title => 'Tìm gia sư hợp với em';

  @override
  String get onboarding1Note => 'Kể nhu cầu, AI gợi ý!';

  @override
  String get onboarding1Body =>
      'Lọc theo môn, cấp học, học phí và lịch rảnh — hoặc kể bằng lời, trợ giảng AI gợi ý gia sư phù hợp.';

  @override
  String get onboarding2Title => 'Học trực tuyến như ngồi cạnh nhau';

  @override
  String get onboarding2Note => 'Có bảng trắng, có kiểm tra nhanh';

  @override
  String get onboarding2Body =>
      'Phòng học video 1-1 hoặc nhóm tới 4 bạn, bảng trắng chung, lời giảng tự chép thành chữ, bấm \"Em chưa hiểu\" là được giải thích lại.';

  @override
  String get onboarding3Title => 'Trợ giảng AI ngay trên máy của lớp';

  @override
  String get onboarding3Note => 'Không gửi dữ liệu ra ngoài';

  @override
  String get onboarding3Body =>
      'Hỏi bài theo từng bước, chụp bài tập để nhận gợi ý, ôn bằng thẻ ghi nhớ — AI chạy cục bộ, bài làm của em ở lại trong lớp.';

  @override
  String get qnaOpen => 'Hỏi đáp';

  @override
  String get qnaTitle => 'Hỏi đáp ẩn danh';

  @override
  String get qnaLead =>
      'Không ai thấy tên em, kể cả gia sư. Thả tim câu em cũng muốn hỏi để đẩy lên đầu.';

  @override
  String get qnaLeadTutor =>
      'Câu hỏi ẩn danh của học viên và khách. Nhiều tim nằm trên; trả lời xong thì đánh dấu để câu xuống cuối.';

  @override
  String get qnaLabel => 'Câu hỏi của em';

  @override
  String get qnaHint => 'VD: Vì sao Δ < 0 thì vô nghiệm?';

  @override
  String get qnaSend => 'Gửi câu hỏi';

  @override
  String get qnaSent => 'Đã gửi câu hỏi ẩn danh';

  @override
  String get qnaInvalid => 'Câu hỏi cần từ 3 đến 200 ký tự.';

  @override
  String get qnaEmpty => 'Chưa có câu nào. Em hỏi trước nhé!';

  @override
  String get qnaEmptyTutor => 'Câu hỏi của lớp sẽ hiện ở đây';

  @override
  String get qnaAnswered => 'Đã trả lời';

  @override
  String get qnaFromGuest => 'khách';

  @override
  String qnaCount(int count) {
    return '$count câu';
  }

  @override
  String qnaLike(int count) {
    return 'Thả tim, đang có $count tim';
  }

  @override
  String qnaUnlike(int count) {
    return 'Bỏ tim, đang có $count tim';
  }

  @override
  String qnaLikes(int count) {
    return '$count tim';
  }

  @override
  String get qnaMarkAnswered => 'Đánh dấu đã trả lời';

  @override
  String get qnaMarkOpen => 'Bỏ đánh dấu đã trả lời';

  @override
  String get qnaHide => 'Ẩn câu hỏi';

  @override
  String qnaBadge(int count) {
    return 'Hỏi đáp, $count câu chưa trả lời';
  }

  @override
  String get pollOpen => 'Bình chọn';

  @override
  String get pollTitle => 'Bình chọn nhanh';

  @override
  String get pollBadge => 'Bình chọn, có câu chờ em chọn';

  @override
  String get pollLeadStudent =>
      'Chọn một đáp án. Em đổi được tới khi gia sư đóng bình chọn. Không ai biết em chọn gì.';

  @override
  String get pollLeadTutor =>
      'Hỏi nhanh cả lớp và khách (trang web). Kết quả hiện ngay trên máy chiếu.';

  @override
  String get pollQuestion => 'Câu hỏi';

  @override
  String get pollQuestionHint => 'VD: Phương trình x² + 1 = 0 có mấy nghiệm?';

  @override
  String pollOption(int n) {
    return 'Lựa chọn $n';
  }

  @override
  String get pollAddOption => 'Thêm lựa chọn';

  @override
  String pollRemoveOption(int n) {
    return 'Bỏ lựa chọn $n';
  }

  @override
  String get pollStart => 'Mở bình chọn';

  @override
  String get pollStartNew => 'Bình chọn mới';

  @override
  String get pollClose => 'Đóng bình chọn';

  @override
  String get pollClosed => 'Đã đóng';

  @override
  String get pollInvalid =>
      'Cần câu hỏi 3–120 ký tự và 2–4 lựa chọn khác nhau.';

  @override
  String pollVotes(int count) {
    return '$count lượt chọn';
  }

  @override
  String pollChoose(String text) {
    return 'Chọn $text';
  }

  @override
  String pollResult(String text, int percent, int votes) {
    return '$text: $percent%, $votes lượt chọn';
  }

  @override
  String get pollMine => 'Em chọn';

  @override
  String get pollEmpty => 'Gia sư chưa mở bình chọn nào';

  @override
  String get attendanceTitle => 'Nhắc treo máy';

  @override
  String get attendanceLead =>
      'App báo cho bạn khi học viên vắng mặt quá lâu. Học viên được nhắc trước và biết bạn đang bật.';

  @override
  String get attendanceCameraItem => 'Không có mặt trước camera';

  @override
  String get attendanceIdleItem => 'Không chạm vào màn hình';

  @override
  String get attendanceCameraHint => 'Tính cả khi học viên tắt camera';

  @override
  String get attendanceIdleHint =>
      'Học viên chỉ ngồi nghe giảng cũng có thể bị nhắc';

  @override
  String get attendanceExitItem => 'Rời khỏi app';

  @override
  String get attendanceExitHint => 'Mở app khác hoặc tắt màn hình quá 10 giây';

  @override
  String attendanceMinutes(int minutes) {
    return '$minutes phút';
  }

  @override
  String attendanceDecrease(String item) {
    return 'Giảm số phút: $item';
  }

  @override
  String attendanceIncrease(String item) {
    return 'Tăng số phút: $item';
  }

  @override
  String get attendanceStart => 'Bật nhắc';

  @override
  String get attendanceUpdate => 'Lưu thay đổi';

  @override
  String get attendanceStop => 'Tắt nhắc';

  @override
  String get attendanceStudents => 'Học viên lúc này';

  @override
  String get attendanceStatusOk => 'Đang học';

  @override
  String attendanceStatusAway(int minutes) {
    return 'Không thấy trước camera $minutes phút';
  }

  @override
  String attendanceStatusCamOff(int minutes) {
    return 'Đang tắt camera, không thấy $minutes phút';
  }

  @override
  String attendanceStatusIdle(int minutes) {
    return 'Không chạm màn hình $minutes phút';
  }

  @override
  String get attendanceStatusLeftNow => 'Vừa rời khỏi app';

  @override
  String attendanceStatusLeft(int minutes) {
    return 'Rời khỏi app $minutes phút';
  }

  @override
  String get attendanceStatusUnavailable =>
      'Máy học viên không nhận diện được khuôn mặt';

  @override
  String get attendanceStatusWaiting => 'Chưa nhận được tín hiệu';

  @override
  String get attendanceStatusStale => 'Mất tín hiệu từ máy học viên';

  @override
  String get attendanceStatusAbsent => 'Không có trong lớp';

  @override
  String get attendanceWebNote =>
      'Học viên học trên trang web chưa gửi được tín hiệu này.';

  @override
  String attendanceAlertOne(String name) {
    return '$name có thể đang treo máy';
  }

  @override
  String attendanceAlertMany(int count) {
    return '$count học viên có thể đang treo máy';
  }

  @override
  String get attendanceAlertView => 'Xem';

  @override
  String get attendanceAlertHide => 'Ẩn cảnh báo treo máy';

  @override
  String get attendanceNoticeTitle => 'Gia sư đã bật nhắc treo máy';

  @override
  String attendanceNoticeBoth(int camera, int idle) {
    return 'Vắng mặt trước camera $camera phút hoặc không chạm màn hình $idle phút thì gia sư được báo.';
  }

  @override
  String attendanceNoticeCamera(int camera) {
    return 'Vắng mặt trước camera $camera phút thì gia sư được báo.';
  }

  @override
  String attendanceNoticeIdle(int idle) {
    return 'Không chạm màn hình $idle phút thì gia sư được báo.';
  }

  @override
  String get attendanceNoticeExit =>
      'Rời khỏi app quá 10 giây thì gia sư cũng được báo.';

  @override
  String get attendanceNoticePrivacy =>
      'App nhận diện khuôn mặt ngay trên máy em, không gửi hay lưu ảnh.';

  @override
  String get attendanceNoticeOk => 'Em biết rồi';

  @override
  String get attendancePromptIdleTitle => 'Em còn ở đó không?';

  @override
  String get attendancePromptIdleBody =>
      'Chạm vào màn hình để gia sư biết em vẫn đang học.';

  @override
  String get attendancePromptIdleAction => 'Em vẫn đang học';

  @override
  String get attendancePromptAwayTitle => 'Không thấy em trong khung hình';

  @override
  String get attendancePromptAwayBody =>
      'Ngồi lại trước camera nhé, lời nhắc sẽ tự tắt.';

  @override
  String get attendancePromptCamOffTitle => 'Camera của em đang tắt';

  @override
  String get attendancePromptCamOffBody =>
      'Bật camera để gia sư biết em vẫn đang học.';

  @override
  String get attendancePromptCamOffAction => 'Bật camera';

  @override
  String get guestInvitePresent =>
      'Màn trình chiếu (mở trên máy tính nối máy chiếu):';

  @override
  String get badgeUnlockTitle => 'Mở khoá huy hiệu mới!';

  @override
  String badgeUnlockMore(int count) {
    return 'và $count huy hiệu khác — xem trong lưới bên dưới.';
  }

  @override
  String get badgeUnlockOk => 'Tuyệt!';

  @override
  String badgeUnlockSemantics(String name) {
    return 'Mở khoá huy hiệu $name';
  }

  @override
  String focusStreakUp(int days) {
    return 'Chuỗi $days ngày học!';
  }

  @override
  String get focusStreakMilestone => 'Mốc mới!';

  @override
  String get focusStreakStart => 'Ngày đầu của chuỗi mới';

  @override
  String get focusStreakNext => 'Mai học tiếp để giữ lửa nhé.';

  @override
  String get classroomMathSymbols => 'Ký hiệu toán';

  @override
  String classroomMathInsert(String symbol) {
    return 'Chèn $symbol';
  }

  @override
  String get classroomMathHint => 'Gõ x^2 thành x², x1 thành x₁';

  @override
  String classroomMathPreview(String text) {
    return 'Lên bảng: $text';
  }
}
