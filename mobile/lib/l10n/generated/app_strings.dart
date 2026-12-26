import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:intl/intl.dart' as intl;

import 'app_strings_vi.dart';

// ignore_for_file: type=lint

/// Callers can lookup localized strings with an instance of AppStrings
/// returned by `AppStrings.of(context)`.
///
/// Applications need to include `AppStrings.delegate()` in their app's
/// `localizationDelegates` list, and the locales they support in the app's
/// `supportedLocales` list. For example:
///
/// ```dart
/// import 'generated/app_strings.dart';
///
/// return MaterialApp(
///   localizationsDelegates: AppStrings.localizationsDelegates,
///   supportedLocales: AppStrings.supportedLocales,
///   home: MyApplicationHome(),
/// );
/// ```
///
/// ## Update pubspec.yaml
///
/// Please make sure to update your pubspec.yaml to include the following
/// packages:
///
/// ```yaml
/// dependencies:
///   # Internationalization support.
///   flutter_localizations:
///     sdk: flutter
///   intl: any # Use the pinned version from flutter_localizations
///
///   # Rest of dependencies
/// ```
///
/// ## iOS Applications
///
/// iOS applications define key application metadata, including supported
/// locales, in an Info.plist file that is built into the application bundle.
/// To configure the locales supported by your app, you’ll need to edit this
/// file.
///
/// First, open your project’s ios/Runner.xcworkspace Xcode workspace file.
/// Then, in the Project Navigator, open the Info.plist file under the Runner
/// project’s Runner folder.
///
/// Next, select the Information Property List item, select Add Item from the
/// Editor menu, then select Localizations from the pop-up menu.
///
/// Select and expand the newly-created Localizations item then, for each
/// locale your application supports, add a new item and select the locale
/// you wish to add from the pop-up menu in the Value field. This list should
/// be consistent with the languages listed in the AppStrings.supportedLocales
/// property.
abstract class AppStrings {
  AppStrings(String locale)
    : localeName = intl.Intl.canonicalizedLocale(locale.toString());

  final String localeName;

  static AppStrings of(BuildContext context) {
    return Localizations.of<AppStrings>(context, AppStrings)!;
  }

  static const LocalizationsDelegate<AppStrings> delegate =
      _AppStringsDelegate();

  /// A list of this localizations delegate along with the default localizations
  /// delegates.
  ///
  /// Returns a list of localizations delegates containing this delegate along with
  /// GlobalMaterialLocalizations.delegate, GlobalCupertinoLocalizations.delegate,
  /// and GlobalWidgetsLocalizations.delegate.
  ///
  /// Additional delegates can be added by appending to this list in
  /// MaterialApp. This list does not have to be used at all if a custom list
  /// of delegates is preferred or required.
  static const List<LocalizationsDelegate<dynamic>> localizationsDelegates =
      <LocalizationsDelegate<dynamic>>[
        delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
      ];

  /// A list of this localizations delegate's supported locales.
  static const List<Locale> supportedLocales = <Locale>[Locale('vi')];

  /// No description provided for @appName.
  ///
  /// In vi, this message translates to:
  /// **'Gia Sư Việt'**
  String get appName;

  /// No description provided for @brandSlogan.
  ///
  /// In vi, this message translates to:
  /// **'Học đâu, hiểu đó!'**
  String get brandSlogan;

  /// No description provided for @authNoteLogin.
  ///
  /// In vi, this message translates to:
  /// **'Vào học thôi!'**
  String get authNoteLogin;

  /// No description provided for @authNoteRegister.
  ///
  /// In vi, this message translates to:
  /// **'Chào bạn mới!'**
  String get authNoteRegister;

  /// No description provided for @splashNote.
  ///
  /// In vi, this message translates to:
  /// **'Mở vở ra nào…'**
  String get splashNote;

  /// No description provided for @homeTagline.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư phù hợp, đặt lịch và học cùng trợ giảng AI mọi lúc.'**
  String get homeTagline;

  /// No description provided for @homeFindTutor.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư'**
  String get homeFindTutor;

  /// No description provided for @homeLogin.
  ///
  /// In vi, this message translates to:
  /// **'Đăng nhập'**
  String get homeLogin;

  /// No description provided for @homeRegister.
  ///
  /// In vi, this message translates to:
  /// **'Tạo tài khoản'**
  String get homeRegister;

  /// No description provided for @commonRetry.
  ///
  /// In vi, this message translates to:
  /// **'Thử lại'**
  String get commonRetry;

  /// No description provided for @commonCancel.
  ///
  /// In vi, this message translates to:
  /// **'Huỷ'**
  String get commonCancel;

  /// No description provided for @commonClose.
  ///
  /// In vi, this message translates to:
  /// **'Đóng'**
  String get commonClose;

  /// No description provided for @commonLoading.
  ///
  /// In vi, this message translates to:
  /// **'Đang tải…'**
  String get commonLoading;

  /// No description provided for @commonEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có gì ở đây'**
  String get commonEmptyTitle;

  /// No description provided for @commonErrorTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không tải được dữ liệu'**
  String get commonErrorTitle;

  /// No description provided for @commonBack.
  ///
  /// In vi, this message translates to:
  /// **'Quay lại'**
  String get commonBack;

  /// No description provided for @commonComingSoon.
  ///
  /// In vi, this message translates to:
  /// **'Sắp có'**
  String get commonComingSoon;

  /// No description provided for @navExplore.
  ///
  /// In vi, this message translates to:
  /// **'Khám phá'**
  String get navExplore;

  /// No description provided for @navSchedule.
  ///
  /// In vi, this message translates to:
  /// **'Lịch học'**
  String get navSchedule;

  /// No description provided for @navMessages.
  ///
  /// In vi, this message translates to:
  /// **'Tin nhắn'**
  String get navMessages;

  /// No description provided for @navWallet.
  ///
  /// In vi, this message translates to:
  /// **'Ví'**
  String get navWallet;

  /// No description provided for @navAccount.
  ///
  /// In vi, this message translates to:
  /// **'Tài khoản'**
  String get navAccount;

  /// No description provided for @navTutorOverview.
  ///
  /// In vi, this message translates to:
  /// **'Tổng quan'**
  String get navTutorOverview;

  /// No description provided for @navTutorSchedule.
  ///
  /// In vi, this message translates to:
  /// **'Lịch dạy'**
  String get navTutorSchedule;

  /// No description provided for @placeholderBody.
  ///
  /// In vi, this message translates to:
  /// **'Màn hình này sẽ có trong các bước tiếp theo của giai đoạn 6.'**
  String get placeholderBody;

  /// No description provided for @sessionChecking.
  ///
  /// In vi, this message translates to:
  /// **'Đang kiểm tra phiên đăng nhập…'**
  String get sessionChecking;

  /// No description provided for @splashTagline.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư, học trực tuyến và hỏi trợ giảng AI chạy cục bộ — không gửi dữ liệu ra ngoài.'**
  String get splashTagline;

  /// No description provided for @sessionOfflineTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa kết nối được máy chủ'**
  String get sessionOfflineTitle;

  /// No description provided for @sessionOfflineBody.
  ///
  /// In vi, this message translates to:
  /// **'Phiên đăng nhập của bạn vẫn được giữ. Kiểm tra mạng rồi thử lại.'**
  String get sessionOfflineBody;

  /// No description provided for @sessionExpired.
  ///
  /// In vi, this message translates to:
  /// **'Phiên đăng nhập đã hết hạn. Bạn đăng nhập lại nhé.'**
  String get sessionExpired;

  /// No description provided for @forbiddenTitle.
  ///
  /// In vi, this message translates to:
  /// **'Bạn không có quyền xem trang này'**
  String get forbiddenTitle;

  /// No description provided for @forbiddenBody.
  ///
  /// In vi, this message translates to:
  /// **'Trang này dành cho vai trò khác. Quay về trang chủ của bạn.'**
  String get forbiddenBody;

  /// No description provided for @forbiddenHome.
  ///
  /// In vi, this message translates to:
  /// **'Về trang chủ'**
  String get forbiddenHome;

  /// No description provided for @adminTitle.
  ///
  /// In vi, this message translates to:
  /// **'Quản trị dùng trên web'**
  String get adminTitle;

  /// No description provided for @adminBody.
  ///
  /// In vi, this message translates to:
  /// **'Các thao tác quản trị chưa có trên ứng dụng di động. Hãy mở trang web Gia Sư Việt trên máy tính.'**
  String get adminBody;

  /// No description provided for @fieldEmail.
  ///
  /// In vi, this message translates to:
  /// **'Email'**
  String get fieldEmail;

  /// No description provided for @fieldEmailHint.
  ///
  /// In vi, this message translates to:
  /// **'ban@vidu.vn'**
  String get fieldEmailHint;

  /// No description provided for @fieldPassword.
  ///
  /// In vi, this message translates to:
  /// **'Mật khẩu'**
  String get fieldPassword;

  /// No description provided for @fieldFullName.
  ///
  /// In vi, this message translates to:
  /// **'Họ và tên'**
  String get fieldFullName;

  /// No description provided for @fieldFullNameHint.
  ///
  /// In vi, this message translates to:
  /// **'Nguyễn Minh Anh'**
  String get fieldFullNameHint;

  /// No description provided for @fieldPasswordHint.
  ///
  /// In vi, this message translates to:
  /// **'Ít nhất 8 ký tự, có ít nhất một chữ số.'**
  String get fieldPasswordHint;

  /// No description provided for @showPassword.
  ///
  /// In vi, this message translates to:
  /// **'Hiện mật khẩu'**
  String get showPassword;

  /// No description provided for @hidePassword.
  ///
  /// In vi, this message translates to:
  /// **'Ẩn mật khẩu'**
  String get hidePassword;

  /// No description provided for @validationEmailRequired.
  ///
  /// In vi, this message translates to:
  /// **'Vui lòng nhập email.'**
  String get validationEmailRequired;

  /// No description provided for @validationEmailInvalid.
  ///
  /// In vi, this message translates to:
  /// **'Email chưa đúng định dạng.'**
  String get validationEmailInvalid;

  /// No description provided for @validationPasswordRequired.
  ///
  /// In vi, this message translates to:
  /// **'Vui lòng nhập mật khẩu.'**
  String get validationPasswordRequired;

  /// No description provided for @validationPasswordMin.
  ///
  /// In vi, this message translates to:
  /// **'Mật khẩu cần ít nhất 8 ký tự.'**
  String get validationPasswordMin;

  /// No description provided for @validationPasswordMax.
  ///
  /// In vi, this message translates to:
  /// **'Mật khẩu tối đa 128 ký tự.'**
  String get validationPasswordMax;

  /// No description provided for @validationPasswordDigit.
  ///
  /// In vi, this message translates to:
  /// **'Mật khẩu cần có ít nhất một chữ số.'**
  String get validationPasswordDigit;

  /// No description provided for @validationFullNameLength.
  ///
  /// In vi, this message translates to:
  /// **'Họ và tên cần từ 2 đến 100 ký tự.'**
  String get validationFullNameLength;

  /// No description provided for @googleDivider.
  ///
  /// In vi, this message translates to:
  /// **'hoặc'**
  String get googleDivider;

  /// No description provided for @googleContinue.
  ///
  /// In vi, this message translates to:
  /// **'Tiếp tục với Google'**
  String get googleContinue;

  /// No description provided for @loginTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đăng nhập'**
  String get loginTitle;

  /// No description provided for @loginDescription.
  ///
  /// In vi, this message translates to:
  /// **'Chào mừng bạn quay lại. Đăng nhập để xem lịch học và tin nhắn.'**
  String get loginDescription;

  /// No description provided for @loginForgot.
  ///
  /// In vi, this message translates to:
  /// **'Quên mật khẩu?'**
  String get loginForgot;

  /// No description provided for @loginSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Đăng nhập'**
  String get loginSubmit;

  /// No description provided for @loginNoAccount.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có tài khoản?'**
  String get loginNoAccount;

  /// No description provided for @loginRegister.
  ///
  /// In vi, this message translates to:
  /// **'Đăng ký'**
  String get loginRegister;

  /// No description provided for @loginResendConfirmation.
  ///
  /// In vi, this message translates to:
  /// **'Gửi lại email xác nhận'**
  String get loginResendConfirmation;

  /// No description provided for @loginResendSent.
  ///
  /// In vi, this message translates to:
  /// **'Đã gửi lại email xác nhận. Kiểm tra hộp thư (cả mục thư rác) nhé.'**
  String get loginResendSent;

  /// No description provided for @registerTitle.
  ///
  /// In vi, this message translates to:
  /// **'Tạo tài khoản'**
  String get registerTitle;

  /// No description provided for @registerDescription.
  ///
  /// In vi, this message translates to:
  /// **'Miễn phí, chỉ mất chưa đầy một phút.'**
  String get registerDescription;

  /// No description provided for @accountReadyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Tài khoản đã sẵn sàng'**
  String get accountReadyTitle;

  /// No description provided for @accountReadyBody.
  ///
  /// In vi, this message translates to:
  /// **'Tài khoản {email} đã được tạo. Đăng nhập để bắt đầu.'**
  String accountReadyBody(String email);

  /// No description provided for @registerRoleLegend.
  ///
  /// In vi, this message translates to:
  /// **'Bạn muốn'**
  String get registerRoleLegend;

  /// No description provided for @registerRoleStudent.
  ///
  /// In vi, this message translates to:
  /// **'Tôi muốn học'**
  String get registerRoleStudent;

  /// No description provided for @registerRoleStudentBody.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư, đặt lịch, ôn bài cùng AI.'**
  String get registerRoleStudentBody;

  /// No description provided for @registerRoleTutor.
  ///
  /// In vi, this message translates to:
  /// **'Tôi muốn dạy'**
  String get registerRoleTutor;

  /// No description provided for @registerRoleTutorBody.
  ///
  /// In vi, this message translates to:
  /// **'Lập hồ sơ, mở lịch rảnh, nhận học viên.'**
  String get registerRoleTutorBody;

  /// No description provided for @registerSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Tạo tài khoản'**
  String get registerSubmit;

  /// No description provided for @registerHasAccount.
  ///
  /// In vi, this message translates to:
  /// **'Đã có tài khoản?'**
  String get registerHasAccount;

  /// No description provided for @registerLogin.
  ///
  /// In vi, this message translates to:
  /// **'Đăng nhập'**
  String get registerLogin;

  /// No description provided for @checkEmailTitle.
  ///
  /// In vi, this message translates to:
  /// **'Kiểm tra email của bạn'**
  String get checkEmailTitle;

  /// No description provided for @checkEmailBody.
  ///
  /// In vi, this message translates to:
  /// **'Chúng tôi đã gửi liên kết xác nhận tới {email}. Mở liên kết đó trên điện thoại này, nhập lại mật khẩu để kích hoạt tài khoản rồi quay lại ứng dụng đăng nhập.'**
  String checkEmailBody(String email);

  /// No description provided for @checkEmailNote.
  ///
  /// In vi, this message translates to:
  /// **'Không thấy thư? Xem mục thư rác hoặc gửi lại sau ít phút.'**
  String get checkEmailNote;

  /// No description provided for @checkEmailResend.
  ///
  /// In vi, this message translates to:
  /// **'Gửi lại email'**
  String get checkEmailResend;

  /// No description provided for @checkEmailResent.
  ///
  /// In vi, this message translates to:
  /// **'Đã gửi lại email xác nhận.'**
  String get checkEmailResent;

  /// No description provided for @checkEmailBackToLogin.
  ///
  /// In vi, this message translates to:
  /// **'Về trang đăng nhập'**
  String get checkEmailBackToLogin;

  /// No description provided for @forgotTitle.
  ///
  /// In vi, this message translates to:
  /// **'Quên mật khẩu'**
  String get forgotTitle;

  /// No description provided for @forgotDescription.
  ///
  /// In vi, this message translates to:
  /// **'Nhập email đã đăng ký, chúng tôi sẽ gửi liên kết đặt lại mật khẩu. Liên kết mở trên trang web.'**
  String get forgotDescription;

  /// No description provided for @forgotSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Gửi liên kết'**
  String get forgotSubmit;

  /// No description provided for @forgotSentTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đã gửi hướng dẫn'**
  String get forgotSentTitle;

  /// No description provided for @forgotSentBody.
  ///
  /// In vi, this message translates to:
  /// **'Nếu {email} đã đăng ký, bạn sẽ nhận được thư có liên kết đặt lại mật khẩu trong vài phút.'**
  String forgotSentBody(String email);

  /// No description provided for @forgotBackToLogin.
  ///
  /// In vi, this message translates to:
  /// **'Về trang đăng nhập'**
  String get forgotBackToLogin;

  /// No description provided for @accountTitle.
  ///
  /// In vi, this message translates to:
  /// **'Tài khoản'**
  String get accountTitle;

  /// No description provided for @accountEmail.
  ///
  /// In vi, this message translates to:
  /// **'Email'**
  String get accountEmail;

  /// No description provided for @accountRoles.
  ///
  /// In vi, this message translates to:
  /// **'Vai trò'**
  String get accountRoles;

  /// No description provided for @accountSwitchRole.
  ///
  /// In vi, this message translates to:
  /// **'Đổi vai trò'**
  String get accountSwitchRole;

  /// No description provided for @accountCurrentRole.
  ///
  /// In vi, this message translates to:
  /// **'Đang dùng vai trò {role}'**
  String accountCurrentRole(String role);

  /// No description provided for @accountAvatarChange.
  ///
  /// In vi, this message translates to:
  /// **'Đổi ảnh'**
  String get accountAvatarChange;

  /// No description provided for @accountAvatarAdd.
  ///
  /// In vi, this message translates to:
  /// **'Thêm ảnh'**
  String get accountAvatarAdd;

  /// No description provided for @accountAvatarRemove.
  ///
  /// In vi, this message translates to:
  /// **'Xoá ảnh'**
  String get accountAvatarRemove;

  /// No description provided for @accountAvatarBusy.
  ///
  /// In vi, this message translates to:
  /// **'Đang xử lý…'**
  String get accountAvatarBusy;

  /// No description provided for @accountAvatarUpdated.
  ///
  /// In vi, this message translates to:
  /// **'Đã cập nhật ảnh đại diện.'**
  String get accountAvatarUpdated;

  /// No description provided for @accountAvatarRemoved.
  ///
  /// In vi, this message translates to:
  /// **'Đã xoá ảnh đại diện.'**
  String get accountAvatarRemoved;

  /// No description provided for @accountAvatarBadType.
  ///
  /// In vi, this message translates to:
  /// **'Chỉ nhận ảnh PNG, JPEG hoặc WebP.'**
  String get accountAvatarBadType;

  /// No description provided for @accountAvatarTooLarge.
  ///
  /// In vi, this message translates to:
  /// **'Ảnh vượt quá 2 MB. Hãy chọn ảnh nhỏ hơn.'**
  String get accountAvatarTooLarge;

  /// No description provided for @accountAvatarEmpty.
  ///
  /// In vi, this message translates to:
  /// **'Tệp ảnh trống.'**
  String get accountAvatarEmpty;

  /// No description provided for @tutorAvailableToday.
  ///
  /// In vi, this message translates to:
  /// **'Trống hôm nay {time}'**
  String tutorAvailableToday(String time);

  /// No description provided for @tutorAvailableTomorrow.
  ///
  /// In vi, this message translates to:
  /// **'Trống ngày mai {time}'**
  String tutorAvailableTomorrow(String time);

  /// No description provided for @tutorAvailableOn.
  ///
  /// In vi, this message translates to:
  /// **'Trống {date} {time}'**
  String tutorAvailableOn(String date, String time);

  /// No description provided for @accountLogout.
  ///
  /// In vi, this message translates to:
  /// **'Đăng xuất'**
  String get accountLogout;

  /// No description provided for @accountLoggingOut.
  ///
  /// In vi, this message translates to:
  /// **'Đang đăng xuất…'**
  String get accountLoggingOut;

  /// No description provided for @roleStudent.
  ///
  /// In vi, this message translates to:
  /// **'Học viên'**
  String get roleStudent;

  /// No description provided for @roleTutor.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư'**
  String get roleTutor;

  /// No description provided for @roleAdmin.
  ///
  /// In vi, this message translates to:
  /// **'Quản trị'**
  String get roleAdmin;

  /// No description provided for @accountMemberSince.
  ///
  /// In vi, this message translates to:
  /// **'Tham gia từ {date}'**
  String accountMemberSince(String date);

  /// No description provided for @discoverGreeting.
  ///
  /// In vi, this message translates to:
  /// **'Hôm nay học gì?'**
  String get discoverGreeting;

  /// No description provided for @homeHello.
  ///
  /// In vi, this message translates to:
  /// **'Chào {name},'**
  String homeHello(String name);

  /// No description provided for @homeHelloGuest.
  ///
  /// In vi, this message translates to:
  /// **'Chào bạn,'**
  String get homeHelloGuest;

  /// No description provided for @homeQuickTitle.
  ///
  /// In vi, this message translates to:
  /// **'Học cùng trợ giảng'**
  String get homeQuickTitle;

  /// No description provided for @homeQuickHomework.
  ///
  /// In vi, this message translates to:
  /// **'Chụp bài'**
  String get homeQuickHomework;

  /// No description provided for @homeQuickHomeworkHint.
  ///
  /// In vi, this message translates to:
  /// **'Gợi ý từng bước'**
  String get homeQuickHomeworkHint;

  /// No description provided for @homeQuickVoice.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi bằng giọng'**
  String get homeQuickVoice;

  /// No description provided for @homeQuickVoiceHint.
  ///
  /// In vi, this message translates to:
  /// **'Nói là hiểu'**
  String get homeQuickVoiceHint;

  /// No description provided for @homeQuickStudy.
  ///
  /// In vi, this message translates to:
  /// **'Thẻ ôn'**
  String get homeQuickStudy;

  /// No description provided for @homeQuickStudyHint.
  ///
  /// In vi, this message translates to:
  /// **'Quiz, flashcard'**
  String get homeQuickStudyHint;

  /// No description provided for @homeQuickFocus.
  ///
  /// In vi, this message translates to:
  /// **'Tập trung'**
  String get homeQuickFocus;

  /// No description provided for @homeQuickFocusHint.
  ///
  /// In vi, this message translates to:
  /// **'25 phút trồng cây'**
  String get homeQuickFocusHint;

  /// No description provided for @aiCardBadge.
  ///
  /// In vi, this message translates to:
  /// **'Chạy ngay trên máy, không cần mạng'**
  String get aiCardBadge;

  /// No description provided for @discoverSearchHint.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư, môn học…'**
  String get discoverSearchHint;

  /// No description provided for @searchHintShort.
  ///
  /// In vi, this message translates to:
  /// **'Tên hoặc môn học'**
  String get searchHintShort;

  /// No description provided for @discoverSubjects.
  ///
  /// In vi, this message translates to:
  /// **'Môn học'**
  String get discoverSubjects;

  /// No description provided for @discoverFeatured.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư nổi bật'**
  String get discoverFeatured;

  /// No description provided for @discoverSeeAll.
  ///
  /// In vi, this message translates to:
  /// **'Xem tất cả'**
  String get discoverSeeAll;

  /// No description provided for @discoverLoginPrompt.
  ///
  /// In vi, this message translates to:
  /// **'Đăng nhập để đặt lịch và nhắn tin với gia sư.'**
  String get discoverLoginPrompt;

  /// No description provided for @discoverNoSubjects.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có môn học nào.'**
  String get discoverNoSubjects;

  /// No description provided for @discoverNoTutors.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có gia sư nào được duyệt.'**
  String get discoverNoTutors;

  /// No description provided for @searchTitle.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư'**
  String get searchTitle;

  /// No description provided for @searchFilters.
  ///
  /// In vi, this message translates to:
  /// **'Bộ lọc'**
  String get searchFilters;

  /// No description provided for @searchFiltersCount.
  ///
  /// In vi, this message translates to:
  /// **'Bộ lọc · {count}'**
  String searchFiltersCount(String count);

  /// No description provided for @searchResultCount.
  ///
  /// In vi, this message translates to:
  /// **'{count} gia sư'**
  String searchResultCount(String count);

  /// No description provided for @searchEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không có gia sư khớp'**
  String get searchEmptyTitle;

  /// No description provided for @searchEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Thử bỏ bớt bộ lọc hoặc đổi từ khoá.'**
  String get searchEmptyBody;

  /// No description provided for @searchClearFilters.
  ///
  /// In vi, this message translates to:
  /// **'Xoá bộ lọc'**
  String get searchClearFilters;

  /// No description provided for @searchLoadMoreError.
  ///
  /// In vi, this message translates to:
  /// **'Không tải thêm được. Chạm để thử lại.'**
  String get searchLoadMoreError;

  /// No description provided for @filterTitle.
  ///
  /// In vi, this message translates to:
  /// **'Bộ lọc'**
  String get filterTitle;

  /// No description provided for @filterSubject.
  ///
  /// In vi, this message translates to:
  /// **'Môn học'**
  String get filterSubject;

  /// No description provided for @filterGrade.
  ///
  /// In vi, this message translates to:
  /// **'Cấp học'**
  String get filterGrade;

  /// No description provided for @filterAll.
  ///
  /// In vi, this message translates to:
  /// **'Tất cả'**
  String get filterAll;

  /// No description provided for @filterPrice.
  ///
  /// In vi, this message translates to:
  /// **'Học phí mỗi giờ'**
  String get filterPrice;

  /// No description provided for @filterPriceAny.
  ///
  /// In vi, this message translates to:
  /// **'Không giới hạn'**
  String get filterPriceAny;

  /// No description provided for @filterPriceRange.
  ///
  /// In vi, this message translates to:
  /// **'{min} – {max}'**
  String filterPriceRange(String min, String max);

  /// No description provided for @filterPriceFrom.
  ///
  /// In vi, this message translates to:
  /// **'Từ {min}'**
  String filterPriceFrom(String min);

  /// No description provided for @filterPriceUpTo.
  ///
  /// In vi, this message translates to:
  /// **'Tới {max}'**
  String filterPriceUpTo(String max);

  /// No description provided for @filterRating.
  ///
  /// In vi, this message translates to:
  /// **'Đánh giá'**
  String get filterRating;

  /// No description provided for @filterRatingAtLeast.
  ///
  /// In vi, this message translates to:
  /// **'Từ {value} sao'**
  String filterRatingAtLeast(String value);

  /// No description provided for @filterMode.
  ///
  /// In vi, this message translates to:
  /// **'Hình thức'**
  String get filterMode;

  /// No description provided for @filterArea.
  ///
  /// In vi, this message translates to:
  /// **'Khu vực'**
  String get filterArea;

  /// No description provided for @filterAreaHint.
  ///
  /// In vi, this message translates to:
  /// **'Quận, thành phố…'**
  String get filterAreaHint;

  /// No description provided for @filterSort.
  ///
  /// In vi, this message translates to:
  /// **'Sắp xếp'**
  String get filterSort;

  /// No description provided for @filterApply.
  ///
  /// In vi, this message translates to:
  /// **'Áp dụng'**
  String get filterApply;

  /// No description provided for @sortRating.
  ///
  /// In vi, this message translates to:
  /// **'Đánh giá cao nhất'**
  String get sortRating;

  /// No description provided for @sortPriceAsc.
  ///
  /// In vi, this message translates to:
  /// **'Giá thấp đến cao'**
  String get sortPriceAsc;

  /// No description provided for @sortPriceDesc.
  ///
  /// In vi, this message translates to:
  /// **'Giá cao đến thấp'**
  String get sortPriceDesc;

  /// No description provided for @sortExperience.
  ///
  /// In vi, this message translates to:
  /// **'Nhiều kinh nghiệm nhất'**
  String get sortExperience;

  /// No description provided for @sortNewest.
  ///
  /// In vi, this message translates to:
  /// **'Mới tham gia'**
  String get sortNewest;

  /// No description provided for @modeOnline.
  ///
  /// In vi, this message translates to:
  /// **'Online'**
  String get modeOnline;

  /// No description provided for @modeOffline.
  ///
  /// In vi, this message translates to:
  /// **'Tại nhà'**
  String get modeOffline;

  /// No description provided for @modeBoth.
  ///
  /// In vi, this message translates to:
  /// **'Online và tại nhà'**
  String get modeBoth;

  /// No description provided for @tutorPerHour.
  ///
  /// In vi, this message translates to:
  /// **'{price}/giờ'**
  String tutorPerHour(String price);

  /// No description provided for @tutorYears.
  ///
  /// In vi, this message translates to:
  /// **'{years} năm kinh nghiệm'**
  String tutorYears(String years);

  /// No description provided for @tutorNoReviews.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có đánh giá'**
  String get tutorNoReviews;

  /// No description provided for @tutorRatingLabel.
  ///
  /// In vi, this message translates to:
  /// **'Đánh giá {rating} trên 5, {count} lượt'**
  String tutorRatingLabel(String rating, String count);

  /// No description provided for @profileTagline.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư {subject}'**
  String profileTagline(String subject);

  /// No description provided for @profileAbout.
  ///
  /// In vi, this message translates to:
  /// **'Giới thiệu'**
  String get profileAbout;

  /// No description provided for @profileNoBio.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư chưa viết phần giới thiệu.'**
  String get profileNoBio;

  /// No description provided for @profileSubjects.
  ///
  /// In vi, this message translates to:
  /// **'Môn dạy'**
  String get profileSubjects;

  /// No description provided for @profileAvailability.
  ///
  /// In vi, this message translates to:
  /// **'Lịch rảnh hằng tuần'**
  String get profileAvailability;

  /// No description provided for @profileAvailabilityNote.
  ///
  /// In vi, this message translates to:
  /// **'Theo giờ Việt Nam'**
  String get profileAvailabilityNote;

  /// No description provided for @profileNoAvailability.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư chưa mở lịch rảnh.'**
  String get profileNoAvailability;

  /// No description provided for @profileReviews.
  ///
  /// In vi, this message translates to:
  /// **'Đánh giá'**
  String get profileReviews;

  /// No description provided for @profileNoReviews.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có đánh giá nào.'**
  String get profileNoReviews;

  /// No description provided for @profileMoreReviews.
  ///
  /// In vi, this message translates to:
  /// **'Xem thêm đánh giá'**
  String get profileMoreReviews;

  /// No description provided for @profileVideo.
  ///
  /// In vi, this message translates to:
  /// **'Video giới thiệu'**
  String get profileVideo;

  /// No description provided for @profileOpenVideo.
  ///
  /// In vi, this message translates to:
  /// **'Xem video'**
  String get profileOpenVideo;

  /// No description provided for @profileVideoFailed.
  ///
  /// In vi, this message translates to:
  /// **'Không mở được video.'**
  String get profileVideoFailed;

  /// No description provided for @profileBook.
  ///
  /// In vi, this message translates to:
  /// **'Đặt lịch'**
  String get profileBook;

  /// No description provided for @profileNotFoundTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không tìm thấy gia sư'**
  String get profileNotFoundTitle;

  /// No description provided for @profileNotFoundBody.
  ///
  /// In vi, this message translates to:
  /// **'Hồ sơ này không tồn tại hoặc chưa được duyệt.'**
  String get profileNotFoundBody;

  /// No description provided for @profileBackToSearch.
  ///
  /// In vi, this message translates to:
  /// **'Về trang tìm gia sư'**
  String get profileBackToSearch;

  /// No description provided for @dayLong0.
  ///
  /// In vi, this message translates to:
  /// **'Chủ nhật'**
  String get dayLong0;

  /// No description provided for @dayLong1.
  ///
  /// In vi, this message translates to:
  /// **'Thứ hai'**
  String get dayLong1;

  /// No description provided for @dayLong2.
  ///
  /// In vi, this message translates to:
  /// **'Thứ ba'**
  String get dayLong2;

  /// No description provided for @dayLong3.
  ///
  /// In vi, this message translates to:
  /// **'Thứ tư'**
  String get dayLong3;

  /// No description provided for @dayLong4.
  ///
  /// In vi, this message translates to:
  /// **'Thứ năm'**
  String get dayLong4;

  /// No description provided for @dayLong5.
  ///
  /// In vi, this message translates to:
  /// **'Thứ sáu'**
  String get dayLong5;

  /// No description provided for @dayLong6.
  ///
  /// In vi, this message translates to:
  /// **'Thứ bảy'**
  String get dayLong6;

  /// No description provided for @dayShort0.
  ///
  /// In vi, this message translates to:
  /// **'CN'**
  String get dayShort0;

  /// No description provided for @dayShort1.
  ///
  /// In vi, this message translates to:
  /// **'T2'**
  String get dayShort1;

  /// No description provided for @dayShort2.
  ///
  /// In vi, this message translates to:
  /// **'T3'**
  String get dayShort2;

  /// No description provided for @dayShort3.
  ///
  /// In vi, this message translates to:
  /// **'T4'**
  String get dayShort3;

  /// No description provided for @dayShort4.
  ///
  /// In vi, this message translates to:
  /// **'T5'**
  String get dayShort4;

  /// No description provided for @dayShort5.
  ///
  /// In vi, this message translates to:
  /// **'T6'**
  String get dayShort5;

  /// No description provided for @dayShort6.
  ///
  /// In vi, this message translates to:
  /// **'T7'**
  String get dayShort6;

  /// No description provided for @bookTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đặt lịch với {name}'**
  String bookTitle(String name);

  /// No description provided for @bookStepLabel.
  ///
  /// In vi, this message translates to:
  /// **'Bước {step}/3'**
  String bookStepLabel(String step);

  /// No description provided for @bookStepSubject.
  ///
  /// In vi, this message translates to:
  /// **'Môn học'**
  String get bookStepSubject;

  /// No description provided for @bookStepTime.
  ///
  /// In vi, this message translates to:
  /// **'Thời gian'**
  String get bookStepTime;

  /// No description provided for @bookStepReview.
  ///
  /// In vi, this message translates to:
  /// **'Xem lại'**
  String get bookStepReview;

  /// No description provided for @bookSubjectLegend.
  ///
  /// In vi, this message translates to:
  /// **'Chọn môn và cấp học'**
  String get bookSubjectLegend;

  /// No description provided for @bookModeLegend.
  ///
  /// In vi, this message translates to:
  /// **'Hình thức học'**
  String get bookModeLegend;

  /// No description provided for @bookModeOnlineTitle.
  ///
  /// In vi, this message translates to:
  /// **'Học online'**
  String get bookModeOnlineTitle;

  /// No description provided for @bookModeOnlineHint.
  ///
  /// In vi, this message translates to:
  /// **'Vào phòng học trực tuyến ngay trong ứng dụng.'**
  String get bookModeOnlineHint;

  /// No description provided for @bookModeOfflineTitle.
  ///
  /// In vi, this message translates to:
  /// **'Học tại nhà'**
  String get bookModeOfflineTitle;

  /// No description provided for @bookModeOfflineHint.
  ///
  /// In vi, this message translates to:
  /// **'Học trực tiếp, khu vực {area}.'**
  String bookModeOfflineHint(String area);

  /// No description provided for @bookModeOfflineHintNoArea.
  ///
  /// In vi, this message translates to:
  /// **'Học trực tiếp, gia sư sẽ trao đổi địa điểm.'**
  String get bookModeOfflineHintNoArea;

  /// No description provided for @bookDuration.
  ///
  /// In vi, this message translates to:
  /// **'Thời lượng mỗi buổi'**
  String get bookDuration;

  /// No description provided for @bookDurationOption.
  ///
  /// In vi, this message translates to:
  /// **'{hours} giờ'**
  String bookDurationOption(String hours);

  /// No description provided for @bookRepeat.
  ///
  /// In vi, this message translates to:
  /// **'Lặp lại hằng tuần'**
  String get bookRepeat;

  /// No description provided for @bookRepeatWeeks.
  ///
  /// In vi, this message translates to:
  /// **'Số tuần'**
  String get bookRepeatWeeks;

  /// No description provided for @bookWeeksOption.
  ///
  /// In vi, this message translates to:
  /// **'{weeks} tuần'**
  String bookWeeksOption(String weeks);

  /// No description provided for @bookPickSlot.
  ///
  /// In vi, this message translates to:
  /// **'Chọn giờ bắt đầu'**
  String get bookPickSlot;

  /// No description provided for @bookTimezone.
  ///
  /// In vi, this message translates to:
  /// **'Giờ Việt Nam (UTC+7)'**
  String get bookTimezone;

  /// No description provided for @bookPrevWeek.
  ///
  /// In vi, this message translates to:
  /// **'Tuần trước'**
  String get bookPrevWeek;

  /// No description provided for @bookNextWeek.
  ///
  /// In vi, this message translates to:
  /// **'Tuần sau'**
  String get bookNextWeek;

  /// No description provided for @bookWeekRange.
  ///
  /// In vi, this message translates to:
  /// **'{from} – {to}'**
  String bookWeekRange(String from, String to);

  /// No description provided for @bookNoSlotsDay.
  ///
  /// In vi, this message translates to:
  /// **'Không còn giờ trống'**
  String get bookNoSlotsDay;

  /// No description provided for @bookNoSlotsWeek.
  ///
  /// In vi, this message translates to:
  /// **'Tuần này không còn giờ trống. Thử tuần sau.'**
  String get bookNoSlotsWeek;

  /// No description provided for @bookSlotRequired.
  ///
  /// In vi, this message translates to:
  /// **'Hãy chọn một khung giờ.'**
  String get bookSlotRequired;

  /// No description provided for @bookSlotsErrorTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không tải được lịch bận của gia sư'**
  String get bookSlotsErrorTitle;

  /// No description provided for @bookReviewTitle.
  ///
  /// In vi, this message translates to:
  /// **'Xem lại lịch của bạn'**
  String get bookReviewTitle;

  /// No description provided for @bookReviewNote.
  ///
  /// In vi, this message translates to:
  /// **'Bạn chưa bị trừ tiền. Sau khi tạo lịch, bạn có {minutes} phút để thanh toán và giữ chỗ.'**
  String bookReviewNote(String minutes);

  /// No description provided for @bookDiscount.
  ///
  /// In vi, this message translates to:
  /// **'Giảm giá'**
  String get bookDiscount;

  /// No description provided for @bookSessions.
  ///
  /// In vi, this message translates to:
  /// **'Các buổi học'**
  String get bookSessions;

  /// No description provided for @bookEdit.
  ///
  /// In vi, this message translates to:
  /// **'Sửa'**
  String get bookEdit;

  /// No description provided for @bookContinue.
  ///
  /// In vi, this message translates to:
  /// **'Tiếp tục'**
  String get bookContinue;

  /// No description provided for @bookBack.
  ///
  /// In vi, this message translates to:
  /// **'Quay lại'**
  String get bookBack;

  /// No description provided for @bookSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Đặt lịch'**
  String get bookSubmit;

  /// No description provided for @bookSubmitting.
  ///
  /// In vi, this message translates to:
  /// **'Đang đặt…'**
  String get bookSubmitting;

  /// No description provided for @bookTotal.
  ///
  /// In vi, this message translates to:
  /// **'Tổng cộng'**
  String get bookTotal;

  /// No description provided for @bookTuition.
  ///
  /// In vi, this message translates to:
  /// **'Học phí'**
  String get bookTuition;

  /// No description provided for @bookDiscountLine.
  ///
  /// In vi, this message translates to:
  /// **'Giảm giá ({code})'**
  String bookDiscountLine(String code);

  /// No description provided for @bookPayable.
  ///
  /// In vi, this message translates to:
  /// **'Phải trả'**
  String get bookPayable;

  /// No description provided for @bookCouponLabel.
  ///
  /// In vi, this message translates to:
  /// **'Mã giảm giá'**
  String get bookCouponLabel;

  /// No description provided for @bookCouponHint.
  ///
  /// In vi, this message translates to:
  /// **'Nhập mã nếu bạn có'**
  String get bookCouponHint;

  /// No description provided for @bookCouponApply.
  ///
  /// In vi, this message translates to:
  /// **'Áp dụng'**
  String get bookCouponApply;

  /// No description provided for @bookCouponChecking.
  ///
  /// In vi, this message translates to:
  /// **'Đang kiểm tra…'**
  String get bookCouponChecking;

  /// No description provided for @bookCouponRemove.
  ///
  /// In vi, this message translates to:
  /// **'Gỡ mã'**
  String get bookCouponRemove;

  /// No description provided for @bookCouponApplied.
  ///
  /// In vi, this message translates to:
  /// **'Đã áp mã {code}: giảm {amount}'**
  String bookCouponApplied(String code, String amount);

  /// No description provided for @bookCouponTooMany.
  ///
  /// In vi, this message translates to:
  /// **'Bạn thử mã hơi nhiều lần. Chờ một phút rồi thử lại nhé.'**
  String get bookCouponTooMany;

  /// No description provided for @bookCouponFloorNote.
  ///
  /// In vi, this message translates to:
  /// **'Bạn luôn trả tối thiểu 10.000đ cho mỗi lịch.'**
  String get bookCouponFloorNote;

  /// No description provided for @resultCouponNote.
  ///
  /// In vi, this message translates to:
  /// **'Đã áp mã {code}, giảm {amount}.'**
  String resultCouponNote(String code, String amount);

  /// No description provided for @bookSessionCount.
  ///
  /// In vi, this message translates to:
  /// **'{count} buổi'**
  String bookSessionCount(String count);

  /// No description provided for @bookNotBookable.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư này chưa có môn dạy hoặc chưa mở lịch rảnh nên chưa đặt được.'**
  String get bookNotBookable;

  /// No description provided for @bookSlotRefreshed.
  ///
  /// In vi, this message translates to:
  /// **'Mình đã tải lại các giờ trống, bạn chọn lại giờ nhé.'**
  String get bookSlotRefreshed;

  /// No description provided for @bookNotChosen.
  ///
  /// In vi, this message translates to:
  /// **'Chưa chọn giờ'**
  String get bookNotChosen;

  /// No description provided for @bookHourlyRate.
  ///
  /// In vi, this message translates to:
  /// **'Học phí {rate}/giờ'**
  String bookHourlyRate(String rate);

  /// No description provided for @bookSlotSelected.
  ///
  /// In vi, this message translates to:
  /// **'Đã chọn: {slot}'**
  String bookSlotSelected(String slot);

  /// No description provided for @checkoutTitle.
  ///
  /// In vi, this message translates to:
  /// **'Thanh toán'**
  String get checkoutTitle;

  /// No description provided for @checkoutMethod.
  ///
  /// In vi, this message translates to:
  /// **'Chọn cách thanh toán'**
  String get checkoutMethod;

  /// No description provided for @checkoutVnpay.
  ///
  /// In vi, this message translates to:
  /// **'VNPay'**
  String get checkoutVnpay;

  /// No description provided for @checkoutVnpayHint.
  ///
  /// In vi, this message translates to:
  /// **'Thẻ ATM, QR hoặc thẻ quốc tế qua cổng VNPay.'**
  String get checkoutVnpayHint;

  /// No description provided for @checkoutWallet.
  ///
  /// In vi, this message translates to:
  /// **'Ví Gia Sư Việt · {balance}'**
  String checkoutWallet(String balance);

  /// No description provided for @checkoutWalletPlain.
  ///
  /// In vi, this message translates to:
  /// **'Ví Gia Sư Việt'**
  String get checkoutWalletPlain;

  /// No description provided for @checkoutWalletHint.
  ///
  /// In vi, this message translates to:
  /// **'Trừ trực tiếp từ số dư, không cần chuyển khoản.'**
  String get checkoutWalletHint;

  /// No description provided for @checkoutWalletInsufficient.
  ///
  /// In vi, this message translates to:
  /// **'Thiếu {missing}. Chọn VNPay để thanh toán.'**
  String checkoutWalletInsufficient(String missing);

  /// No description provided for @checkoutWalletUnavailable.
  ///
  /// In vi, this message translates to:
  /// **'Không đọc được số dư ví.'**
  String get checkoutWalletUnavailable;

  /// No description provided for @checkoutPolicy.
  ///
  /// In vi, this message translates to:
  /// **'Tiền được giữ an toàn trong ví escrow và chỉ chuyển cho gia sư sau khi buổi học hoàn thành. Huỷ sớm hơn {hours} giờ được hoàn đủ.'**
  String checkoutPolicy(String hours);

  /// No description provided for @checkoutPay.
  ///
  /// In vi, this message translates to:
  /// **'Thanh toán {amount}'**
  String checkoutPay(String amount);

  /// No description provided for @checkoutPaying.
  ///
  /// In vi, this message translates to:
  /// **'Đang xử lý…'**
  String get checkoutPaying;

  /// No description provided for @checkoutHold.
  ///
  /// In vi, this message translates to:
  /// **'Giữ chỗ còn {time}'**
  String checkoutHold(String time);

  /// No description provided for @checkoutExpiredTitle.
  ///
  /// In vi, this message translates to:
  /// **'Hết thời gian giữ chỗ'**
  String get checkoutExpiredTitle;

  /// No description provided for @checkoutExpiredBody.
  ///
  /// In vi, this message translates to:
  /// **'Lịch này đã quá hạn thanh toán và được nhả lại cho người khác. Bạn đặt lại giờ khác nhé.'**
  String get checkoutExpiredBody;

  /// No description provided for @checkoutRebook.
  ///
  /// In vi, this message translates to:
  /// **'Đặt lại'**
  String get checkoutRebook;

  /// No description provided for @checkoutAlreadyPaidTitle.
  ///
  /// In vi, this message translates to:
  /// **'Lịch này đã được thanh toán'**
  String get checkoutAlreadyPaidTitle;

  /// No description provided for @checkoutAlreadyPaidBody.
  ///
  /// In vi, this message translates to:
  /// **'Bạn có thể xem chi tiết trong Lịch học.'**
  String get checkoutAlreadyPaidBody;

  /// No description provided for @checkoutNotPayableTitle.
  ///
  /// In vi, this message translates to:
  /// **'Lịch này không thể thanh toán'**
  String get checkoutNotPayableTitle;

  /// No description provided for @checkoutNotPayableBody.
  ///
  /// In vi, this message translates to:
  /// **'Lịch đã bị huỷ, bị từ chối hoặc hết hạn.'**
  String get checkoutNotPayableBody;

  /// No description provided for @checkoutUnsafeUrl.
  ///
  /// In vi, this message translates to:
  /// **'Đường dẫn thanh toán không an toàn nên mình không mở.'**
  String get checkoutUnsafeUrl;

  /// No description provided for @payWebTitle.
  ///
  /// In vi, this message translates to:
  /// **'Cổng thanh toán'**
  String get payWebTitle;

  /// No description provided for @payWebClose.
  ///
  /// In vi, this message translates to:
  /// **'Đóng cổng thanh toán'**
  String get payWebClose;

  /// No description provided for @payWebLeaveTitle.
  ///
  /// In vi, this message translates to:
  /// **'Bạn chưa thanh toán xong?'**
  String get payWebLeaveTitle;

  /// No description provided for @payWebLeaveBody.
  ///
  /// In vi, this message translates to:
  /// **'Nếu đã thanh toán, mình sẽ kiểm tra lại kết quả. Nếu chưa, bạn vẫn thanh toán lại được trong thời gian giữ chỗ.'**
  String get payWebLeaveBody;

  /// No description provided for @payWebStay.
  ///
  /// In vi, this message translates to:
  /// **'Tiếp tục thanh toán'**
  String get payWebStay;

  /// No description provided for @payWebLeave.
  ///
  /// In vi, this message translates to:
  /// **'Thoát và kiểm tra'**
  String get payWebLeave;

  /// No description provided for @payWebLoadFailed.
  ///
  /// In vi, this message translates to:
  /// **'Không tải được trang thanh toán.'**
  String get payWebLoadFailed;

  /// No description provided for @payWebBlocked.
  ///
  /// In vi, this message translates to:
  /// **'Mình đã chặn một liên kết không thuộc cổng thanh toán.'**
  String get payWebBlocked;

  /// No description provided for @resultPendingTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đang xác nhận thanh toán…'**
  String get resultPendingTitle;

  /// No description provided for @resultPendingBody.
  ///
  /// In vi, this message translates to:
  /// **'Cổng thanh toán đang báo kết quả về hệ thống, thường mất vài giây.'**
  String get resultPendingBody;

  /// No description provided for @resultSuccessTitle.
  ///
  /// In vi, this message translates to:
  /// **'Thanh toán thành công'**
  String get resultSuccessTitle;

  /// No description provided for @resultSuccessBody.
  ///
  /// In vi, this message translates to:
  /// **'Đã nhận {amount}. Lịch học của bạn đang chờ gia sư xác nhận.'**
  String resultSuccessBody(String amount);

  /// No description provided for @resultCreditedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đã nạp vào ví'**
  String get resultCreditedTitle;

  /// No description provided for @resultCreditedBody.
  ///
  /// In vi, this message translates to:
  /// **'{amount} đã được nạp vào ví của bạn vì lịch này không còn nhận thanh toán (hết thời gian giữ chỗ hoặc đã huỷ). Bạn có thể dùng số dư ví để đặt lịch mới.'**
  String resultCreditedBody(String amount);

  /// No description provided for @resultRebook.
  ///
  /// In vi, this message translates to:
  /// **'Đặt lịch lại'**
  String get resultRebook;

  /// No description provided for @resultViewWallet.
  ///
  /// In vi, this message translates to:
  /// **'Xem ví'**
  String get resultViewWallet;

  /// No description provided for @resultFailedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Thanh toán chưa thành công'**
  String get resultFailedTitle;

  /// No description provided for @resultFailedBody.
  ///
  /// In vi, this message translates to:
  /// **'Bạn chưa bị trừ tiền. Thử lại hoặc chọn cách thanh toán khác.'**
  String get resultFailedBody;

  /// No description provided for @resultExpiredTitle.
  ///
  /// In vi, this message translates to:
  /// **'Giao dịch đã hết hạn'**
  String get resultExpiredTitle;

  /// No description provided for @resultExpiredBody.
  ///
  /// In vi, this message translates to:
  /// **'Giao dịch này quá hạn nên không còn hiệu lực. Bạn có thể thanh toán lại nếu lịch còn giữ chỗ.'**
  String get resultExpiredBody;

  /// No description provided for @resultTimeoutTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa nhận được kết quả'**
  String get resultTimeoutTitle;

  /// No description provided for @resultTimeoutBody.
  ///
  /// In vi, this message translates to:
  /// **'Chưa nhận được kết quả thanh toán. Xem lại trong Lịch học sau ít phút; nếu đã bị trừ tiền, hệ thống sẽ tự cập nhật.'**
  String get resultTimeoutBody;

  /// No description provided for @resultInvalidTitle.
  ///
  /// In vi, this message translates to:
  /// **'Thiếu mã giao dịch'**
  String get resultInvalidTitle;

  /// No description provided for @resultInvalidBody.
  ///
  /// In vi, this message translates to:
  /// **'Đường dẫn này không có mã giao dịch để kiểm tra.'**
  String get resultInvalidBody;

  /// No description provided for @resultViewBookings.
  ///
  /// In vi, this message translates to:
  /// **'Xem lịch học'**
  String get resultViewBookings;

  /// No description provided for @resultViewBooking.
  ///
  /// In vi, this message translates to:
  /// **'Xem chi tiết lịch'**
  String get resultViewBooking;

  /// No description provided for @resultRetry.
  ///
  /// In vi, this message translates to:
  /// **'Thanh toán lại'**
  String get resultRetry;

  /// No description provided for @outcomeReference.
  ///
  /// In vi, this message translates to:
  /// **'Mã giao dịch: {reference}'**
  String outcomeReference(String reference);

  /// No description provided for @paymentResponse24.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã huỷ giao dịch trên cổng thanh toán.'**
  String get paymentResponse24;

  /// No description provided for @paymentResponse11.
  ///
  /// In vi, this message translates to:
  /// **'Hết thời gian chờ thanh toán.'**
  String get paymentResponse11;

  /// No description provided for @paymentResponse51.
  ///
  /// In vi, this message translates to:
  /// **'Tài khoản không đủ số dư.'**
  String get paymentResponse51;

  /// No description provided for @paymentResponse65.
  ///
  /// In vi, this message translates to:
  /// **'Tài khoản vượt hạn mức giao dịch trong ngày.'**
  String get paymentResponse65;

  /// No description provided for @paymentResponse75.
  ///
  /// In vi, this message translates to:
  /// **'Ngân hàng đang bảo trì.'**
  String get paymentResponse75;

  /// No description provided for @paymentResponse79.
  ///
  /// In vi, this message translates to:
  /// **'Nhập sai mật khẩu thanh toán quá số lần cho phép.'**
  String get paymentResponse79;

  /// No description provided for @bookingDetailTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chi tiết lịch học'**
  String get bookingDetailTitle;

  /// No description provided for @tutorPerHourSuffix.
  ///
  /// In vi, this message translates to:
  /// **'/giờ'**
  String get tutorPerHourSuffix;

  /// No description provided for @bookSlotFree.
  ///
  /// In vi, this message translates to:
  /// **'{time}, còn trống'**
  String bookSlotFree(String time);

  /// No description provided for @bookSlotUnavailable.
  ///
  /// In vi, this message translates to:
  /// **'{time}, không chọn được'**
  String bookSlotUnavailable(String time);

  /// No description provided for @bookWeeksDecrease.
  ///
  /// In vi, this message translates to:
  /// **'Giảm số tuần'**
  String get bookWeeksDecrease;

  /// No description provided for @bookWeeksIncrease.
  ///
  /// In vi, this message translates to:
  /// **'Tăng số tuần'**
  String get bookWeeksIncrease;

  /// No description provided for @bookDayFull.
  ///
  /// In vi, this message translates to:
  /// **'Hết giờ trống'**
  String get bookDayFull;

  /// No description provided for @bookRepeatHint.
  ///
  /// In vi, this message translates to:
  /// **'Cùng giờ mỗi tuần, tiền thanh toán một lần cho cả các buổi.'**
  String get bookRepeatHint;

  /// No description provided for @bookLoadingTutor.
  ///
  /// In vi, this message translates to:
  /// **'Đang tải thông tin gia sư…'**
  String get bookLoadingTutor;

  /// No description provided for @checkoutLeaveTitle.
  ///
  /// In vi, this message translates to:
  /// **'Rời trang thanh toán?'**
  String get checkoutLeaveTitle;

  /// No description provided for @checkoutPaidWithWalletTitle.
  ///
  /// In vi, this message translates to:
  /// **'Thanh toán thành công'**
  String get checkoutPaidWithWalletTitle;

  /// No description provided for @checkoutPaidWithWalletBody.
  ///
  /// In vi, this message translates to:
  /// **'Đã trừ {amount} từ ví. Lịch học của bạn đang chờ gia sư xác nhận.'**
  String checkoutPaidWithWalletBody(String amount);

  /// No description provided for @checkoutRedirecting.
  ///
  /// In vi, this message translates to:
  /// **'Đang mở cổng thanh toán…'**
  String get checkoutRedirecting;

  /// No description provided for @bookingsTitle.
  ///
  /// In vi, this message translates to:
  /// **'Lịch học'**
  String get bookingsTitle;

  /// No description provided for @bookingsTabUpcoming.
  ///
  /// In vi, this message translates to:
  /// **'Sắp tới'**
  String get bookingsTabUpcoming;

  /// No description provided for @bookingsTabPending.
  ///
  /// In vi, this message translates to:
  /// **'Chờ xác nhận'**
  String get bookingsTabPending;

  /// No description provided for @bookingsTabCompleted.
  ///
  /// In vi, this message translates to:
  /// **'Đã xong'**
  String get bookingsTabCompleted;

  /// No description provided for @bookingsTabCancelled.
  ///
  /// In vi, this message translates to:
  /// **'Đã huỷ'**
  String get bookingsTabCancelled;

  /// No description provided for @bookingsEndedFilterLabel.
  ///
  /// In vi, this message translates to:
  /// **'Loại lịch đã kết thúc'**
  String get bookingsEndedFilterLabel;

  /// No description provided for @bookingsEndedCancelled.
  ///
  /// In vi, this message translates to:
  /// **'Đã huỷ'**
  String get bookingsEndedCancelled;

  /// No description provided for @bookingsEndedRejected.
  ///
  /// In vi, this message translates to:
  /// **'Bị từ chối'**
  String get bookingsEndedRejected;

  /// No description provided for @bookingsEndedExpired.
  ///
  /// In vi, this message translates to:
  /// **'Hết hạn'**
  String get bookingsEndedExpired;

  /// No description provided for @bookingsAwaitingTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đang giữ chỗ, chờ thanh toán'**
  String get bookingsAwaitingTitle;

  /// No description provided for @bookingsPay.
  ///
  /// In vi, this message translates to:
  /// **'Thanh toán'**
  String get bookingsPay;

  /// No description provided for @bookingsFindTutor.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư'**
  String get bookingsFindTutor;

  /// No description provided for @bookingsSubjectGrade.
  ///
  /// In vi, this message translates to:
  /// **'{subject} · {grade}'**
  String bookingsSubjectGrade(String subject, String grade);

  /// No description provided for @bookingsWithTutor.
  ///
  /// In vi, this message translates to:
  /// **'với {name}'**
  String bookingsWithTutor(String name);

  /// No description provided for @bookingsWithStudent.
  ///
  /// In vi, this message translates to:
  /// **'Học viên {name}'**
  String bookingsWithStudent(String name);

  /// No description provided for @bookingsSessionCount.
  ///
  /// In vi, this message translates to:
  /// **'{count} buổi'**
  String bookingsSessionCount(int count);

  /// No description provided for @bookingsRecurringCount.
  ///
  /// In vi, this message translates to:
  /// **'Định kỳ · {count} buổi'**
  String bookingsRecurringCount(int count);

  /// No description provided for @bookingsNoNextSession.
  ///
  /// In vi, this message translates to:
  /// **'Không còn buổi sắp tới'**
  String get bookingsNoNextSession;

  /// No description provided for @bookingsMonthShort.
  ///
  /// In vi, this message translates to:
  /// **'Th{month}'**
  String bookingsMonthShort(int month);

  /// No description provided for @bookingsJoin.
  ///
  /// In vi, this message translates to:
  /// **'Vào lớp'**
  String get bookingsJoin;

  /// No description provided for @bookingsJoinOpensAt.
  ///
  /// In vi, this message translates to:
  /// **'Mở lúc {time}'**
  String bookingsJoinOpensAt(String time);

  /// No description provided for @bookingsReviewed.
  ///
  /// In vi, this message translates to:
  /// **'Đã đánh giá'**
  String get bookingsReviewed;

  /// No description provided for @bookingsReview.
  ///
  /// In vi, this message translates to:
  /// **'Viết đánh giá'**
  String get bookingsReview;

  /// No description provided for @bookingsEmptyUpcomingTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có buổi học sắp tới'**
  String get bookingsEmptyUpcomingTitle;

  /// No description provided for @bookingsEmptyUpcomingBody.
  ///
  /// In vi, this message translates to:
  /// **'Tìm một gia sư phù hợp và đặt buổi đầu tiên.'**
  String get bookingsEmptyUpcomingBody;

  /// No description provided for @bookingsEmptyPendingTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không có lịch chờ xác nhận'**
  String get bookingsEmptyPendingTitle;

  /// No description provided for @bookingsEmptyPendingBody.
  ///
  /// In vi, this message translates to:
  /// **'Lịch mới đặt sẽ nằm ở đây tới khi gia sư xác nhận.'**
  String get bookingsEmptyPendingBody;

  /// No description provided for @bookingsEmptyCompletedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có buổi học nào hoàn thành'**
  String get bookingsEmptyCompletedTitle;

  /// No description provided for @bookingsEmptyCompletedBody.
  ///
  /// In vi, this message translates to:
  /// **'Sau mỗi buổi học, bạn có thể đánh giá gia sư tại đây.'**
  String get bookingsEmptyCompletedBody;

  /// No description provided for @bookingsEmptyCancelledTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không có lịch nào ở mục này'**
  String get bookingsEmptyCancelledTitle;

  /// No description provided for @bookingsEmptyCancelledBody.
  ///
  /// In vi, this message translates to:
  /// **'Lịch bị huỷ, bị từ chối hoặc hết hạn giữ chỗ sẽ hiện ở đây.'**
  String get bookingsEmptyCancelledBody;

  /// No description provided for @bookingStatusAwaitingPayment.
  ///
  /// In vi, this message translates to:
  /// **'Chờ thanh toán'**
  String get bookingStatusAwaitingPayment;

  /// No description provided for @bookingStatusPending.
  ///
  /// In vi, this message translates to:
  /// **'Chờ xác nhận'**
  String get bookingStatusPending;

  /// No description provided for @bookingStatusConfirmed.
  ///
  /// In vi, this message translates to:
  /// **'Đã xác nhận'**
  String get bookingStatusConfirmed;

  /// No description provided for @bookingStatusCompleted.
  ///
  /// In vi, this message translates to:
  /// **'Hoàn thành'**
  String get bookingStatusCompleted;

  /// No description provided for @bookingStatusCancelled.
  ///
  /// In vi, this message translates to:
  /// **'Đã huỷ'**
  String get bookingStatusCancelled;

  /// No description provided for @bookingStatusRejected.
  ///
  /// In vi, this message translates to:
  /// **'Bị từ chối'**
  String get bookingStatusRejected;

  /// No description provided for @bookingStatusExpired.
  ///
  /// In vi, this message translates to:
  /// **'Hết hạn'**
  String get bookingStatusExpired;

  /// No description provided for @bookingStatusUnknown.
  ///
  /// In vi, this message translates to:
  /// **'Không rõ'**
  String get bookingStatusUnknown;

  /// No description provided for @sessionStatusUpcoming.
  ///
  /// In vi, this message translates to:
  /// **'Sắp tới'**
  String get sessionStatusUpcoming;

  /// No description provided for @sessionStatusLive.
  ///
  /// In vi, this message translates to:
  /// **'Đang diễn ra'**
  String get sessionStatusLive;

  /// No description provided for @sessionStatusScheduled.
  ///
  /// In vi, this message translates to:
  /// **'Đã lên lịch'**
  String get sessionStatusScheduled;

  /// No description provided for @sessionStatusAwaitingClose.
  ///
  /// In vi, this message translates to:
  /// **'Chờ gia sư chốt buổi'**
  String get sessionStatusAwaitingClose;

  /// No description provided for @sessionStatusCompleted.
  ///
  /// In vi, this message translates to:
  /// **'Hoàn thành'**
  String get sessionStatusCompleted;

  /// No description provided for @sessionStatusCancelled.
  ///
  /// In vi, this message translates to:
  /// **'Đã huỷ'**
  String get sessionStatusCancelled;

  /// No description provided for @sessionStatusNoShow.
  ///
  /// In vi, this message translates to:
  /// **'Vắng mặt'**
  String get sessionStatusNoShow;

  /// No description provided for @payoutUnpaid.
  ///
  /// In vi, this message translates to:
  /// **'Chưa thanh toán'**
  String get payoutUnpaid;

  /// No description provided for @payoutHeld.
  ///
  /// In vi, this message translates to:
  /// **'Đang giữ'**
  String get payoutHeld;

  /// No description provided for @payoutReleasePending.
  ///
  /// In vi, this message translates to:
  /// **'Chờ giải ngân'**
  String get payoutReleasePending;

  /// No description provided for @payoutReleased.
  ///
  /// In vi, this message translates to:
  /// **'Đã giải ngân'**
  String get payoutReleased;

  /// No description provided for @payoutRefunded.
  ///
  /// In vi, this message translates to:
  /// **'Đã hoàn tiền'**
  String get payoutRefunded;

  /// No description provided for @payoutDisputed.
  ///
  /// In vi, this message translates to:
  /// **'Đang khiếu nại'**
  String get payoutDisputed;

  /// No description provided for @detailBack.
  ///
  /// In vi, this message translates to:
  /// **'Lịch học'**
  String get detailBack;

  /// No description provided for @detailSessionsTitle.
  ///
  /// In vi, this message translates to:
  /// **'Các buổi học'**
  String get detailSessionsTitle;

  /// No description provided for @detailPaymentTitle.
  ///
  /// In vi, this message translates to:
  /// **'Thanh toán'**
  String get detailPaymentTitle;

  /// No description provided for @detailTotal.
  ///
  /// In vi, this message translates to:
  /// **'Tổng'**
  String get detailTotal;

  /// No description provided for @detailHeld.
  ///
  /// In vi, this message translates to:
  /// **'Đang giữ'**
  String get detailHeld;

  /// No description provided for @detailReleased.
  ///
  /// In vi, this message translates to:
  /// **'Đã giải ngân'**
  String get detailReleased;

  /// No description provided for @detailRefunded.
  ///
  /// In vi, this message translates to:
  /// **'Đã hoàn'**
  String get detailRefunded;

  /// No description provided for @detailHourlyRate.
  ///
  /// In vi, this message translates to:
  /// **'Học phí'**
  String get detailHourlyRate;

  /// No description provided for @detailPerHour.
  ///
  /// In vi, this message translates to:
  /// **'{rate}/giờ'**
  String detailPerHour(String rate);

  /// No description provided for @detailMode.
  ///
  /// In vi, this message translates to:
  /// **'Hình thức'**
  String get detailMode;

  /// No description provided for @detailModeOnline.
  ///
  /// In vi, this message translates to:
  /// **'Online'**
  String get detailModeOnline;

  /// No description provided for @detailModeOffline.
  ///
  /// In vi, this message translates to:
  /// **'Tại nhà'**
  String get detailModeOffline;

  /// No description provided for @detailTypeSingle.
  ///
  /// In vi, this message translates to:
  /// **'Một buổi'**
  String get detailTypeSingle;

  /// No description provided for @detailTypeRecurring.
  ///
  /// In vi, this message translates to:
  /// **'Định kỳ hằng tuần'**
  String get detailTypeRecurring;

  /// No description provided for @detailCreatedAt.
  ///
  /// In vi, this message translates to:
  /// **'Đặt lúc'**
  String get detailCreatedAt;

  /// No description provided for @detailPay.
  ///
  /// In vi, this message translates to:
  /// **'Thanh toán ngay'**
  String get detailPay;

  /// No description provided for @detailCancel.
  ///
  /// In vi, this message translates to:
  /// **'Huỷ lịch'**
  String get detailCancel;

  /// No description provided for @detailCancelledAt.
  ///
  /// In vi, this message translates to:
  /// **'Huỷ lúc {time}.'**
  String detailCancelledAt(String time);

  /// No description provided for @detailCancelledByStudent.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã huỷ lịch này.'**
  String get detailCancelledByStudent;

  /// No description provided for @detailCancelledByTutor.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư đã huỷ lịch này.'**
  String get detailCancelledByTutor;

  /// No description provided for @detailReason.
  ///
  /// In vi, this message translates to:
  /// **'Lý do: {reason}'**
  String detailReason(String reason);

  /// No description provided for @detailRejectedInfo.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư đã từ chối lịch này. Học phí đã hoàn về ví của bạn.'**
  String get detailRejectedInfo;

  /// No description provided for @detailRejectedInfoTutor.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã từ chối lịch này. Học phí đã hoàn về ví học viên.'**
  String get detailRejectedInfoTutor;

  /// No description provided for @detailAwaitingPaymentInfo.
  ///
  /// In vi, this message translates to:
  /// **'Khung giờ đang được giữ cho bạn. Thanh toán để gửi yêu cầu tới gia sư.'**
  String get detailAwaitingPaymentInfo;

  /// No description provided for @detailAwaitingPaymentInfoTutor.
  ///
  /// In vi, this message translates to:
  /// **'Học viên đang giữ chỗ và chưa thanh toán. Yêu cầu chỉ tới bạn sau khi thanh toán xong.'**
  String get detailAwaitingPaymentInfoTutor;

  /// No description provided for @detailPendingInfo.
  ///
  /// In vi, this message translates to:
  /// **'Đã thanh toán. Gia sư sẽ xác nhận trong 48 giờ, quá hạn tự hoàn tiền.'**
  String get detailPendingInfo;

  /// No description provided for @detailPendingInfoTutor.
  ///
  /// In vi, this message translates to:
  /// **'Yêu cầu đang chờ bạn xác nhận hoặc từ chối.'**
  String get detailPendingInfoTutor;

  /// No description provided for @detailExpiredInfo.
  ///
  /// In vi, this message translates to:
  /// **'Lịch hết hạn: chưa thanh toán kịp hoặc gia sư chưa xác nhận trong 48 giờ.'**
  String get detailExpiredInfo;

  /// No description provided for @detailReviewTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đánh giá'**
  String get detailReviewTitle;

  /// No description provided for @detailReviewDone.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã đánh giá lịch học này. Cảm ơn bạn!'**
  String get detailReviewDone;

  /// No description provided for @detailReviewHint.
  ///
  /// In vi, this message translates to:
  /// **'Chia sẻ cảm nhận sau buổi học để giúp học viên khác chọn gia sư.'**
  String get detailReviewHint;

  /// No description provided for @detailReviewLocked.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đánh giá được sau khi có ít nhất một buổi hoàn thành.'**
  String get detailReviewLocked;

  /// No description provided for @detailReportIssue.
  ///
  /// In vi, this message translates to:
  /// **'Báo vấn đề'**
  String get detailReportIssue;

  /// No description provided for @detailDisputeOpen.
  ///
  /// In vi, this message translates to:
  /// **'Đã gửi khiếu nại, đang chờ quản trị xử lý.'**
  String get detailDisputeOpen;

  /// No description provided for @detailDisputeUntil.
  ///
  /// In vi, this message translates to:
  /// **'Khiếu nại được tới {time}'**
  String detailDisputeUntil(String time);

  /// No description provided for @detailNotFound.
  ///
  /// In vi, this message translates to:
  /// **'Không tìm thấy lịch học này.'**
  String get detailNotFound;

  /// No description provided for @detailBackToList.
  ///
  /// In vi, this message translates to:
  /// **'Về Lịch học'**
  String get detailBackToList;

  /// No description provided for @cancelTitle.
  ///
  /// In vi, this message translates to:
  /// **'Huỷ lịch học này?'**
  String get cancelTitle;

  /// No description provided for @cancelPolicy.
  ///
  /// In vi, this message translates to:
  /// **'Lịch chờ xác nhận: huỷ lúc nào cũng được hoàn 100%. Lịch đã xác nhận: huỷ trước giờ học ít nhất {hours} giờ được hoàn 100% các buổi chưa học.'**
  String cancelPolicy(String hours);

  /// No description provided for @cancelRefund.
  ///
  /// In vi, this message translates to:
  /// **'Số tiền hoàn về ví'**
  String get cancelRefund;

  /// No description provided for @cancelRefundNone.
  ///
  /// In vi, this message translates to:
  /// **'Lịch chưa thanh toán, không có khoản hoàn.'**
  String get cancelRefundNone;

  /// No description provided for @cancelSessionsCount.
  ///
  /// In vi, this message translates to:
  /// **'{count} buổi sẽ bị huỷ'**
  String cancelSessionsCount(int count);

  /// No description provided for @cancelReasonLabel.
  ///
  /// In vi, this message translates to:
  /// **'Lý do (không bắt buộc)'**
  String get cancelReasonLabel;

  /// No description provided for @cancelReasonHint.
  ///
  /// In vi, this message translates to:
  /// **'Ví dụ: trùng lịch thi ở trường'**
  String get cancelReasonHint;

  /// No description provided for @cancelReasonTooLong.
  ///
  /// In vi, this message translates to:
  /// **'Lý do tối đa 1000 ký tự.'**
  String get cancelReasonTooLong;

  /// No description provided for @cancelWindowPassed.
  ///
  /// In vi, this message translates to:
  /// **'Buổi gần nhất bắt đầu trong vòng {hours} giờ nên không còn huỷ được.'**
  String cancelWindowPassed(String hours);

  /// No description provided for @cancelKeep.
  ///
  /// In vi, this message translates to:
  /// **'Giữ lịch'**
  String get cancelKeep;

  /// No description provided for @cancelConfirm.
  ///
  /// In vi, this message translates to:
  /// **'Huỷ lịch'**
  String get cancelConfirm;

  /// No description provided for @cancelSubmitting.
  ///
  /// In vi, this message translates to:
  /// **'Đang huỷ…'**
  String get cancelSubmitting;

  /// No description provided for @cancelSuccess.
  ///
  /// In vi, this message translates to:
  /// **'Đã huỷ lịch học.'**
  String get cancelSuccess;

  /// No description provided for @cancelSuccessRefund.
  ///
  /// In vi, this message translates to:
  /// **'Đã huỷ lịch. {amount} đã hoàn về ví của bạn.'**
  String cancelSuccessRefund(String amount);

  /// No description provided for @reviewTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đánh giá gia sư'**
  String get reviewTitle;

  /// No description provided for @reviewDescription.
  ///
  /// In vi, this message translates to:
  /// **'Đánh giá của bạn hiển thị công khai trên hồ sơ của {name}.'**
  String reviewDescription(String name);

  /// No description provided for @reviewRatingLabel.
  ///
  /// In vi, this message translates to:
  /// **'Chấm điểm'**
  String get reviewRatingLabel;

  /// No description provided for @reviewStars.
  ///
  /// In vi, this message translates to:
  /// **'{count} sao'**
  String reviewStars(int count);

  /// No description provided for @reviewRatingRequired.
  ///
  /// In vi, this message translates to:
  /// **'Chọn số sao từ 1 đến 5.'**
  String get reviewRatingRequired;

  /// No description provided for @reviewCommentLabel.
  ///
  /// In vi, this message translates to:
  /// **'Nhận xét (không bắt buộc)'**
  String get reviewCommentLabel;

  /// No description provided for @reviewCommentHint.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư giảng dễ hiểu, đúng giờ…'**
  String get reviewCommentHint;

  /// No description provided for @reviewCommentTooLong.
  ///
  /// In vi, this message translates to:
  /// **'Nhận xét tối đa 2000 ký tự.'**
  String get reviewCommentTooLong;

  /// No description provided for @reviewSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Gửi đánh giá'**
  String get reviewSubmit;

  /// No description provided for @reviewSubmitting.
  ///
  /// In vi, this message translates to:
  /// **'Đang gửi…'**
  String get reviewSubmitting;

  /// No description provided for @reviewSuccess.
  ///
  /// In vi, this message translates to:
  /// **'Đã gửi đánh giá. Cảm ơn bạn!'**
  String get reviewSuccess;

  /// No description provided for @disputeTitle.
  ///
  /// In vi, this message translates to:
  /// **'Báo vấn đề về buổi học'**
  String get disputeTitle;

  /// No description provided for @disputeDescription.
  ///
  /// In vi, this message translates to:
  /// **'Khiếu nại dừng việc chuyển tiền buổi {when} cho gia sư tới khi quản trị xem xét. Bạn khiếu nại được trong {hours} giờ sau buổi học.'**
  String disputeDescription(String hours, String when);

  /// No description provided for @disputeReasonLabel.
  ///
  /// In vi, this message translates to:
  /// **'Chuyện gì đã xảy ra?'**
  String get disputeReasonLabel;

  /// No description provided for @disputeReasonHint.
  ///
  /// In vi, this message translates to:
  /// **'Ví dụ: gia sư không vào lớp, buổi học kết thúc sớm 30 phút…'**
  String get disputeReasonHint;

  /// No description provided for @disputeReasonRequired.
  ///
  /// In vi, this message translates to:
  /// **'Vui lòng mô tả vấn đề.'**
  String get disputeReasonRequired;

  /// No description provided for @disputeReasonTooLong.
  ///
  /// In vi, this message translates to:
  /// **'Mô tả tối đa 2000 ký tự.'**
  String get disputeReasonTooLong;

  /// No description provided for @disputeSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Gửi khiếu nại'**
  String get disputeSubmit;

  /// No description provided for @disputeSubmitting.
  ///
  /// In vi, this message translates to:
  /// **'Đang gửi…'**
  String get disputeSubmitting;

  /// No description provided for @disputeSuccess.
  ///
  /// In vi, this message translates to:
  /// **'Đã gửi khiếu nại. Quản trị sẽ phản hồi qua thông báo.'**
  String get disputeSuccess;

  /// No description provided for @classroomPlaceholderTitle.
  ///
  /// In vi, this message translates to:
  /// **'Phòng học'**
  String get classroomPlaceholderTitle;

  /// No description provided for @walletTitle.
  ///
  /// In vi, this message translates to:
  /// **'Ví'**
  String get walletTitle;

  /// No description provided for @walletAvailable.
  ///
  /// In vi, this message translates to:
  /// **'Dùng được'**
  String get walletAvailable;

  /// No description provided for @walletEscrow.
  ///
  /// In vi, this message translates to:
  /// **'Đang giữ'**
  String get walletEscrow;

  /// No description provided for @walletWithdrawalHold.
  ///
  /// In vi, this message translates to:
  /// **'Chờ rút'**
  String get walletWithdrawalHold;

  /// No description provided for @walletBalanceLabel.
  ///
  /// In vi, this message translates to:
  /// **'Số dư ví'**
  String get walletBalanceLabel;

  /// No description provided for @walletTransactionsTitle.
  ///
  /// In vi, this message translates to:
  /// **'Lịch sử giao dịch'**
  String get walletTransactionsTitle;

  /// No description provided for @walletEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có giao dịch nào'**
  String get walletEmptyTitle;

  /// No description provided for @walletEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Thanh toán, hoàn tiền và giải ngân sẽ hiện ở đây.'**
  String get walletEmptyBody;

  /// No description provided for @walletViewBooking.
  ///
  /// In vi, this message translates to:
  /// **'Xem lịch học'**
  String get walletViewBooking;

  /// No description provided for @walletBalanceAfter.
  ///
  /// In vi, this message translates to:
  /// **'Số dư sau: {amount}'**
  String walletBalanceAfter(String amount);

  /// No description provided for @walletLoadMoreFailed.
  ///
  /// In vi, this message translates to:
  /// **'Không tải thêm được giao dịch.'**
  String get walletLoadMoreFailed;

  /// No description provided for @walletJournalDeposit.
  ///
  /// In vi, this message translates to:
  /// **'Đang giữ'**
  String get walletJournalDeposit;

  /// No description provided for @walletJournalWalletPayment.
  ///
  /// In vi, this message translates to:
  /// **'Đang giữ'**
  String get walletJournalWalletPayment;

  /// No description provided for @walletJournalDepositToWallet.
  ///
  /// In vi, this message translates to:
  /// **'Nạp ví'**
  String get walletJournalDepositToWallet;

  /// No description provided for @walletJournalRelease.
  ///
  /// In vi, this message translates to:
  /// **'Đã giải ngân'**
  String get walletJournalRelease;

  /// No description provided for @walletJournalRefund.
  ///
  /// In vi, this message translates to:
  /// **'Hoàn tiền'**
  String get walletJournalRefund;

  /// No description provided for @walletJournalWithdrawalRequest.
  ///
  /// In vi, this message translates to:
  /// **'Chờ rút'**
  String get walletJournalWithdrawalRequest;

  /// No description provided for @walletJournalWithdrawalPaid.
  ///
  /// In vi, this message translates to:
  /// **'Đã rút'**
  String get walletJournalWithdrawalPaid;

  /// No description provided for @walletJournalWithdrawalReturned.
  ///
  /// In vi, this message translates to:
  /// **'Trả lại'**
  String get walletJournalWithdrawalReturned;

  /// No description provided for @walletJournalUnknown.
  ///
  /// In vi, this message translates to:
  /// **'Khác'**
  String get walletJournalUnknown;

  /// No description provided for @walletAccountAvailable.
  ///
  /// In vi, this message translates to:
  /// **'Dùng được'**
  String get walletAccountAvailable;

  /// No description provided for @walletAccountEscrow.
  ///
  /// In vi, this message translates to:
  /// **'Đang giữ'**
  String get walletAccountEscrow;

  /// No description provided for @walletAccountWithdrawalHold.
  ///
  /// In vi, this message translates to:
  /// **'Chờ rút'**
  String get walletAccountWithdrawalHold;

  /// No description provided for @walletAccountPlatformRevenue.
  ///
  /// In vi, this message translates to:
  /// **'Doanh thu'**
  String get walletAccountPlatformRevenue;

  /// No description provided for @walletAccountGatewayClearing.
  ///
  /// In vi, this message translates to:
  /// **'Cổng thanh toán'**
  String get walletAccountGatewayClearing;

  /// No description provided for @walletAccountPayoutClearing.
  ///
  /// In vi, this message translates to:
  /// **'Chi trả'**
  String get walletAccountPayoutClearing;

  /// No description provided for @walletAccountUnknown.
  ///
  /// In vi, this message translates to:
  /// **'Khác'**
  String get walletAccountUnknown;

  /// No description provided for @walletLoginPrompt.
  ///
  /// In vi, this message translates to:
  /// **'Đăng nhập để xem ví của bạn.'**
  String get walletLoginPrompt;

  /// No description provided for @notificationsTitle.
  ///
  /// In vi, this message translates to:
  /// **'Thông báo'**
  String get notificationsTitle;

  /// No description provided for @notificationsMarkAll.
  ///
  /// In vi, this message translates to:
  /// **'Đánh dấu đã đọc hết'**
  String get notificationsMarkAll;

  /// No description provided for @notificationsView.
  ///
  /// In vi, this message translates to:
  /// **'Xem'**
  String get notificationsView;

  /// No description provided for @notificationsMore.
  ///
  /// In vi, this message translates to:
  /// **'Xem thêm'**
  String get notificationsMore;

  /// No description provided for @notificationsEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có thông báo'**
  String get notificationsEmptyTitle;

  /// No description provided for @notificationsEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Thông báo về lịch học, thanh toán và tin nhắn sẽ hiện ở đây.'**
  String get notificationsEmptyBody;

  /// No description provided for @notificationsBell.
  ///
  /// In vi, this message translates to:
  /// **'Thông báo'**
  String get notificationsBell;

  /// No description provided for @notificationsBellUnread.
  ///
  /// In vi, this message translates to:
  /// **'Thông báo, {count} chưa đọc'**
  String notificationsBellUnread(int count);

  /// No description provided for @notificationsUnreadMark.
  ///
  /// In vi, this message translates to:
  /// **'Chưa đọc'**
  String get notificationsUnreadMark;

  /// No description provided for @chatEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có tin nhắn nào'**
  String get chatEmptyTitle;

  /// No description provided for @chatEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Hãy hỏi gia sư về lịch và cách học trước khi đặt.'**
  String get chatEmptyBody;

  /// No description provided for @aiMatchExamplesTitle.
  ///
  /// In vi, this message translates to:
  /// **'Thử kể như thế này:'**
  String get aiMatchExamplesTitle;

  /// No description provided for @aiMatchExample1.
  ///
  /// In vi, this message translates to:
  /// **'Em lớp 9 yếu phương trình, muốn học buổi tối, dưới 300 nghìn'**
  String get aiMatchExample1;

  /// No description provided for @aiMatchExample2.
  ///
  /// In vi, this message translates to:
  /// **'Con lớp 3 cần gia sư Toán dạy tại nhà ở Hà Nội'**
  String get aiMatchExample2;

  /// No description provided for @aiMatchExample3.
  ///
  /// In vi, this message translates to:
  /// **'Luyện IELTS Speaking online cho người đi làm'**
  String get aiMatchExample3;

  /// No description provided for @chatEmptyBodyTutor.
  ///
  /// In vi, this message translates to:
  /// **'Học viên nhắn hỏi lịch hoặc bài học sẽ hiện ở đây. Bạn cũng có thể nhắn từ chi tiết một buổi dạy.'**
  String get chatEmptyBodyTutor;

  /// No description provided for @chatFindTutor.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư'**
  String get chatFindTutor;

  /// No description provided for @chatLoginPrompt.
  ///
  /// In vi, this message translates to:
  /// **'Đăng nhập để nhắn tin với gia sư.'**
  String get chatLoginPrompt;

  /// No description provided for @chatYouPrefix.
  ///
  /// In vi, this message translates to:
  /// **'Bạn: '**
  String get chatYouPrefix;

  /// No description provided for @chatPreviewImage.
  ///
  /// In vi, this message translates to:
  /// **'[Ảnh]'**
  String get chatPreviewImage;

  /// No description provided for @chatPreviewFile.
  ///
  /// In vi, this message translates to:
  /// **'[Tệp]'**
  String get chatPreviewFile;

  /// No description provided for @chatNoMessagesYet.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có tin nhắn'**
  String get chatNoMessagesYet;

  /// No description provided for @chatNotFoundTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không tìm thấy cuộc trò chuyện'**
  String get chatNotFoundTitle;

  /// No description provided for @chatNotFoundBody.
  ///
  /// In vi, this message translates to:
  /// **'Cuộc trò chuyện không tồn tại hoặc bạn không thuộc cuộc trò chuyện này.'**
  String get chatNotFoundBody;

  /// No description provided for @chatBackToList.
  ///
  /// In vi, this message translates to:
  /// **'Về tin nhắn'**
  String get chatBackToList;

  /// No description provided for @chatThreadEmpty.
  ///
  /// In vi, this message translates to:
  /// **'Hãy gửi lời chào đầu tiên.'**
  String get chatThreadEmpty;

  /// No description provided for @chatComposerHint.
  ///
  /// In vi, this message translates to:
  /// **'Nhập tin nhắn…'**
  String get chatComposerHint;

  /// No description provided for @chatComposerLabel.
  ///
  /// In vi, this message translates to:
  /// **'Tin nhắn cho {name}'**
  String chatComposerLabel(String name);

  /// No description provided for @chatSend.
  ///
  /// In vi, this message translates to:
  /// **'Gửi'**
  String get chatSend;

  /// No description provided for @chatAttach.
  ///
  /// In vi, this message translates to:
  /// **'Đính kèm'**
  String get chatAttach;

  /// No description provided for @chatAttachImage.
  ///
  /// In vi, this message translates to:
  /// **'Ảnh'**
  String get chatAttachImage;

  /// No description provided for @chatAttachFile.
  ///
  /// In vi, this message translates to:
  /// **'Tệp'**
  String get chatAttachFile;

  /// No description provided for @chatRemoveAttachment.
  ///
  /// In vi, this message translates to:
  /// **'Bỏ tệp đính kèm'**
  String get chatRemoveAttachment;

  /// No description provided for @chatTyping.
  ///
  /// In vi, this message translates to:
  /// **'{name} đang nhập…'**
  String chatTyping(String name);

  /// No description provided for @chatSending.
  ///
  /// In vi, this message translates to:
  /// **'Đang gửi…'**
  String get chatSending;

  /// No description provided for @chatUploading.
  ///
  /// In vi, this message translates to:
  /// **'Đang tải tệp lên…'**
  String get chatUploading;

  /// No description provided for @chatFailed.
  ///
  /// In vi, this message translates to:
  /// **'Chưa gửi được'**
  String get chatFailed;

  /// No description provided for @chatRetry.
  ///
  /// In vi, this message translates to:
  /// **'Gửi lại'**
  String get chatRetry;

  /// No description provided for @chatDiscard.
  ///
  /// In vi, this message translates to:
  /// **'Bỏ'**
  String get chatDiscard;

  /// No description provided for @chatSeen.
  ///
  /// In vi, this message translates to:
  /// **'Đã xem'**
  String get chatSeen;

  /// No description provided for @chatReconnecting.
  ///
  /// In vi, this message translates to:
  /// **'Đang kết nối lại…'**
  String get chatReconnecting;

  /// No description provided for @chatLoadMoreError.
  ///
  /// In vi, this message translates to:
  /// **'Không tải thêm được tin nhắn.'**
  String get chatLoadMoreError;

  /// No description provided for @chatFileType.
  ///
  /// In vi, this message translates to:
  /// **'Chỉ gửi được ảnh (JPG, PNG, WebP, GIF), PDF, DOCX, XLSX, PPTX hoặc TXT.'**
  String get chatFileType;

  /// No description provided for @chatFileTooLarge.
  ///
  /// In vi, this message translates to:
  /// **'Tệp vượt quá 10 MB.'**
  String get chatFileTooLarge;

  /// No description provided for @chatFileEmpty.
  ///
  /// In vi, this message translates to:
  /// **'Tệp rỗng.'**
  String get chatFileEmpty;

  /// No description provided for @chatTooLong.
  ///
  /// In vi, this message translates to:
  /// **'Tin nhắn tối đa 4000 ký tự.'**
  String get chatTooLong;

  /// No description provided for @chatPickFailed.
  ///
  /// In vi, this message translates to:
  /// **'Không đọc được tệp đã chọn.'**
  String get chatPickFailed;

  /// No description provided for @chatDownload.
  ///
  /// In vi, this message translates to:
  /// **'Tải về'**
  String get chatDownload;

  /// No description provided for @chatDownloadFailed.
  ///
  /// In vi, this message translates to:
  /// **'Không tải được tệp đính kèm.'**
  String get chatDownloadFailed;

  /// No description provided for @chatSaved.
  ///
  /// In vi, this message translates to:
  /// **'Đã lưu tệp.'**
  String get chatSaved;

  /// No description provided for @chatImageFailed.
  ///
  /// In vi, this message translates to:
  /// **'Không hiển thị được ảnh'**
  String get chatImageFailed;

  /// No description provided for @chatMessageTutor.
  ///
  /// In vi, this message translates to:
  /// **'Nhắn tin'**
  String get chatMessageTutor;

  /// No description provided for @chatMessageStudent.
  ///
  /// In vi, this message translates to:
  /// **'Nhắn tin cho học viên'**
  String get chatMessageStudent;

  /// No description provided for @chatViewProfile.
  ///
  /// In vi, this message translates to:
  /// **'Xem hồ sơ'**
  String get chatViewProfile;

  /// No description provided for @chatRoleTutor.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư'**
  String get chatRoleTutor;

  /// No description provided for @chatRoleStudent.
  ///
  /// In vi, this message translates to:
  /// **'Học viên'**
  String get chatRoleStudent;

  /// No description provided for @chatToday.
  ///
  /// In vi, this message translates to:
  /// **'Hôm nay'**
  String get chatToday;

  /// No description provided for @chatYesterday.
  ///
  /// In vi, this message translates to:
  /// **'Hôm qua'**
  String get chatYesterday;

  /// No description provided for @chatLinkFailed.
  ///
  /// In vi, this message translates to:
  /// **'Không mở được đường dẫn.'**
  String get chatLinkFailed;

  /// No description provided for @chatLinkConfirmTitle.
  ///
  /// In vi, this message translates to:
  /// **'Mở liên kết tới {host}?'**
  String chatLinkConfirmTitle(String host);

  /// No description provided for @chatLinkConfirmBody.
  ///
  /// In vi, this message translates to:
  /// **'Liên kết do người khác gửi. Chỉ mở nếu bạn tin tưởng.'**
  String get chatLinkConfirmBody;

  /// No description provided for @chatLinkInsecure.
  ///
  /// In vi, this message translates to:
  /// **'Liên kết này dùng http, không được mã hoá. Đừng nhập mật khẩu hay thông tin nhạy cảm.'**
  String get chatLinkInsecure;

  /// No description provided for @chatLinkOpen.
  ///
  /// In vi, this message translates to:
  /// **'Mở'**
  String get chatLinkOpen;

  /// No description provided for @chatTitleFallback.
  ///
  /// In vi, this message translates to:
  /// **'Cuộc trò chuyện'**
  String get chatTitleFallback;

  /// No description provided for @classroomLobbyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Sảnh phòng học'**
  String get classroomLobbyTitle;

  /// No description provided for @classroomTitleLine.
  ///
  /// In vi, this message translates to:
  /// **'{subject} · {name}'**
  String classroomTitleLine(String subject, String name);

  /// No description provided for @classroomLobbyWaitingTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa tới giờ vào lớp'**
  String get classroomLobbyWaitingTitle;

  /// No description provided for @classroomLobbyOpenTitle.
  ///
  /// In vi, this message translates to:
  /// **'Phòng học đã mở'**
  String get classroomLobbyOpenTitle;

  /// No description provided for @classroomLobbyOpenBody.
  ///
  /// In vi, this message translates to:
  /// **'Đã đến giờ học. Bấm Vào lớp khi bạn sẵn sàng.'**
  String get classroomLobbyOpenBody;

  /// No description provided for @classroomOpensAt.
  ///
  /// In vi, this message translates to:
  /// **'Mở lúc {time}'**
  String classroomOpensAt(String time);

  /// No description provided for @classroomCountdownLabel.
  ///
  /// In vi, this message translates to:
  /// **'Còn'**
  String get classroomCountdownLabel;

  /// No description provided for @classroomJoin.
  ///
  /// In vi, this message translates to:
  /// **'Vào lớp'**
  String get classroomJoin;

  /// No description provided for @classroomJoinNoMediaHint.
  ///
  /// In vi, this message translates to:
  /// **'Bạn vẫn có thể vào lớp chỉ với bảng trắng và nghe giọng đối phương.'**
  String get classroomJoinNoMediaHint;

  /// No description provided for @classroomChecking.
  ///
  /// In vi, this message translates to:
  /// **'Đang kiểm tra thiết bị…'**
  String get classroomChecking;

  /// No description provided for @classroomPreviewNoCamera.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có hình từ camera'**
  String get classroomPreviewNoCamera;

  /// No description provided for @classroomPreviewCameraOff.
  ///
  /// In vi, this message translates to:
  /// **'Camera đang tắt'**
  String get classroomPreviewCameraOff;

  /// No description provided for @classroomMicMute.
  ///
  /// In vi, this message translates to:
  /// **'Tắt micro'**
  String get classroomMicMute;

  /// No description provided for @classroomMicUnmute.
  ///
  /// In vi, this message translates to:
  /// **'Bật micro'**
  String get classroomMicUnmute;

  /// No description provided for @classroomCamOff.
  ///
  /// In vi, this message translates to:
  /// **'Tắt camera'**
  String get classroomCamOff;

  /// No description provided for @classroomCamOn.
  ///
  /// In vi, this message translates to:
  /// **'Bật camera'**
  String get classroomCamOn;

  /// No description provided for @classroomSwitchCamera.
  ///
  /// In vi, this message translates to:
  /// **'Đổi camera trước/sau'**
  String get classroomSwitchCamera;

  /// No description provided for @classroomSpeakerOn.
  ///
  /// In vi, this message translates to:
  /// **'Dùng loa ngoài'**
  String get classroomSpeakerOn;

  /// No description provided for @classroomSpeakerOff.
  ///
  /// In vi, this message translates to:
  /// **'Dùng loa trong'**
  String get classroomSpeakerOff;

  /// No description provided for @classroomPermTitle.
  ///
  /// In vi, this message translates to:
  /// **'Cho phép camera và micro'**
  String get classroomPermTitle;

  /// No description provided for @classroomPermBody.
  ///
  /// In vi, this message translates to:
  /// **'Để thầy cô và học viên thấy và nghe nhau, ứng dụng cần dùng camera và micro. Chỉ khi bạn đồng ý, hệ thống mới hỏi quyền.'**
  String get classroomPermBody;

  /// No description provided for @classroomPermAllow.
  ///
  /// In vi, this message translates to:
  /// **'Cho phép'**
  String get classroomPermAllow;

  /// No description provided for @classroomRationaleTitle.
  ///
  /// In vi, this message translates to:
  /// **'Vì sao cần quyền này?'**
  String get classroomRationaleTitle;

  /// No description provided for @classroomRationaleCamera.
  ///
  /// In vi, this message translates to:
  /// **'Camera: để đối phương nhìn thấy bạn trong buổi học.'**
  String get classroomRationaleCamera;

  /// No description provided for @classroomRationaleMic.
  ///
  /// In vi, this message translates to:
  /// **'Micro: để hai bên trò chuyện với nhau.'**
  String get classroomRationaleMic;

  /// No description provided for @classroomRationaleNote.
  ///
  /// In vi, this message translates to:
  /// **'Hình và tiếng chỉ truyền trực tiếp giữa hai người trong buổi học, không được ghi lại.'**
  String get classroomRationaleNote;

  /// No description provided for @classroomRationaleContinue.
  ///
  /// In vi, this message translates to:
  /// **'Tiếp tục'**
  String get classroomRationaleContinue;

  /// No description provided for @classroomRationaleLater.
  ///
  /// In vi, this message translates to:
  /// **'Để sau'**
  String get classroomRationaleLater;

  /// No description provided for @classroomPermDeniedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có quyền camera hoặc micro'**
  String get classroomPermDeniedTitle;

  /// No description provided for @classroomPermDeniedBody.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã từ chối quyền. Mở cài đặt để cấp lại, hoặc vào lớp mà không bật camera và micro.'**
  String get classroomPermDeniedBody;

  /// No description provided for @classroomOpenSettings.
  ///
  /// In vi, this message translates to:
  /// **'Mở cài đặt'**
  String get classroomOpenSettings;

  /// No description provided for @classroomPermPartialBody.
  ///
  /// In vi, this message translates to:
  /// **'Còn thiếu quyền camera hoặc micro. Bạn vẫn có thể vào lớp.'**
  String get classroomPermPartialBody;

  /// No description provided for @classroomMediaMissing.
  ///
  /// In vi, this message translates to:
  /// **'Không mở được camera hoặc micro (đang bận hoặc không có). Bạn vẫn vào lớp được.'**
  String get classroomMediaMissing;

  /// No description provided for @classroomMediaPending.
  ///
  /// In vi, this message translates to:
  /// **'Chưa nhận được hình từ camera. Hãy trả lời hộp xin quyền của hệ thống.'**
  String get classroomMediaPending;

  /// No description provided for @classroomFallbackLink.
  ///
  /// In vi, this message translates to:
  /// **'Mở phòng học dự phòng'**
  String get classroomFallbackLink;

  /// No description provided for @classroomTabVideo.
  ///
  /// In vi, this message translates to:
  /// **'Video'**
  String get classroomTabVideo;

  /// No description provided for @classroomTabBoard.
  ///
  /// In vi, this message translates to:
  /// **'Bảng trắng'**
  String get classroomTabBoard;

  /// No description provided for @classroomLeave.
  ///
  /// In vi, this message translates to:
  /// **'Rời lớp'**
  String get classroomLeave;

  /// No description provided for @classroomLeaveTitle.
  ///
  /// In vi, this message translates to:
  /// **'Rời lớp học?'**
  String get classroomLeaveTitle;

  /// No description provided for @classroomLeaveBody.
  ///
  /// In vi, this message translates to:
  /// **'Bạn có thể vào lại trong thời gian cho phép.'**
  String get classroomLeaveBody;

  /// No description provided for @classroomLeaveStay.
  ///
  /// In vi, this message translates to:
  /// **'Ở lại'**
  String get classroomLeaveStay;

  /// No description provided for @classroomRemaining.
  ///
  /// In vi, this message translates to:
  /// **'Còn {minutes} phút'**
  String classroomRemaining(int minutes);

  /// No description provided for @classroomOvertime.
  ///
  /// In vi, this message translates to:
  /// **'Quá giờ {minutes} phút'**
  String classroomOvertime(int minutes);

  /// No description provided for @classroomStatusConnected.
  ///
  /// In vi, this message translates to:
  /// **'Đã kết nối'**
  String get classroomStatusConnected;

  /// No description provided for @classroomStatusConnecting.
  ///
  /// In vi, this message translates to:
  /// **'Đang kết nối…'**
  String get classroomStatusConnecting;

  /// No description provided for @classroomStatusReconnecting.
  ///
  /// In vi, this message translates to:
  /// **'Đang kết nối lại…'**
  String get classroomStatusReconnecting;

  /// No description provided for @classroomStatusDisconnected.
  ///
  /// In vi, this message translates to:
  /// **'Mất kết nối'**
  String get classroomStatusDisconnected;

  /// No description provided for @classroomStatusLimited.
  ///
  /// In vi, this message translates to:
  /// **'Quá nhiều kết nối đang mở. Đóng bớt thiết bị khác rồi thử lại.'**
  String get classroomStatusLimited;

  /// No description provided for @classroomPeerWaiting.
  ///
  /// In vi, this message translates to:
  /// **'Đang chờ {name} vào lớp…'**
  String classroomPeerWaiting(String name);

  /// No description provided for @classroomVideoConnecting.
  ///
  /// In vi, this message translates to:
  /// **'Đang kết nối video…'**
  String get classroomVideoConnecting;

  /// No description provided for @classroomReconnectingBanner.
  ///
  /// In vi, this message translates to:
  /// **'Mạng chập chờn — đang tự kết nối lại. Bảng trắng, lời giảng và kiểm tra nhanh sẽ tự đồng bộ khi có mạng.'**
  String get classroomReconnectingBanner;

  /// No description provided for @classroomDisconnectedBanner.
  ///
  /// In vi, this message translates to:
  /// **'Mất kết nối tới máy chủ. App vẫn đang thử lại — kiểm tra Wi-Fi hoặc bấm Thử lại.'**
  String get classroomDisconnectedBanner;

  /// No description provided for @classroomVideoReconnecting.
  ///
  /// In vi, this message translates to:
  /// **'Hình và tiếng đang gián đoạn — đang nối lại video…'**
  String get classroomVideoReconnecting;

  /// No description provided for @classroomReconnected.
  ///
  /// In vi, this message translates to:
  /// **'Đã kết nối lại lớp học.'**
  String get classroomReconnected;

  /// No description provided for @classroomVideoLost.
  ///
  /// In vi, this message translates to:
  /// **'Mất hình khá lâu. Bạn có thể thử phòng học dự phòng.'**
  String get classroomVideoLost;

  /// No description provided for @classroomCallEnded.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã dừng cuộc gọi video.'**
  String get classroomCallEnded;

  /// No description provided for @classroomCallAgain.
  ///
  /// In vi, this message translates to:
  /// **'Gọi lại'**
  String get classroomCallAgain;

  /// No description provided for @classroomHangup.
  ///
  /// In vi, this message translates to:
  /// **'Dừng video'**
  String get classroomHangup;

  /// No description provided for @classroomVideoUnsupported.
  ///
  /// In vi, this message translates to:
  /// **'Thiết bị không hỗ trợ video. Bạn vẫn dùng được bảng trắng.'**
  String get classroomVideoUnsupported;

  /// No description provided for @classroomVideoElsewhere.
  ///
  /// In vi, this message translates to:
  /// **'Video đang mở ở thiết bị khác. Máy này vẫn dùng được bảng trắng.'**
  String get classroomVideoElsewhere;

  /// No description provided for @classroomYou.
  ///
  /// In vi, this message translates to:
  /// **'Bạn'**
  String get classroomYou;

  /// No description provided for @classroomNoVideoFromPeer.
  ///
  /// In vi, this message translates to:
  /// **'{name} chưa bật camera'**
  String classroomNoVideoFromPeer(String name);

  /// No description provided for @classroomPeerJoined.
  ///
  /// In vi, this message translates to:
  /// **'{name} đã vào lớp'**
  String classroomPeerJoined(String name);

  /// No description provided for @classroomPeerLeft.
  ///
  /// In vi, this message translates to:
  /// **'{name} đã rời lớp'**
  String classroomPeerLeft(String name);

  /// No description provided for @classroomBoardCleared.
  ///
  /// In vi, this message translates to:
  /// **'Bảng đã được xoá'**
  String get classroomBoardCleared;

  /// No description provided for @classroomSaved.
  ///
  /// In vi, this message translates to:
  /// **'Đã lưu ảnh bảng ({count} nét)'**
  String classroomSaved(int count);

  /// No description provided for @classroomEndedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Buổi học đã kết thúc'**
  String get classroomEndedTitle;

  /// No description provided for @classroomEndedBody.
  ///
  /// In vi, this message translates to:
  /// **'Đã quá thời gian vào lớp của buổi này.'**
  String get classroomEndedBody;

  /// No description provided for @classroomEndedUnavailable.
  ///
  /// In vi, this message translates to:
  /// **'Buổi học không còn mở (đã huỷ hoặc hoàn tiền).'**
  String get classroomEndedUnavailable;

  /// No description provided for @classroomBackToSchedule.
  ///
  /// In vi, this message translates to:
  /// **'Về lịch học'**
  String get classroomBackToSchedule;

  /// No description provided for @classroomErrorTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không tải được phòng học'**
  String get classroomErrorTitle;

  /// No description provided for @classroomNotFound.
  ///
  /// In vi, this message translates to:
  /// **'Không tìm thấy buổi học này.'**
  String get classroomNotFound;

  /// No description provided for @classroomBoardLabel.
  ///
  /// In vi, this message translates to:
  /// **'Bảng trắng cộng tác'**
  String get classroomBoardLabel;

  /// No description provided for @classroomToolbarLabel.
  ///
  /// In vi, this message translates to:
  /// **'Công cụ bảng trắng'**
  String get classroomToolbarLabel;

  /// No description provided for @classroomToolPen.
  ///
  /// In vi, this message translates to:
  /// **'Bút'**
  String get classroomToolPen;

  /// No description provided for @classroomToolHighlighter.
  ///
  /// In vi, this message translates to:
  /// **'Bút nhấn'**
  String get classroomToolHighlighter;

  /// No description provided for @classroomToolEraser.
  ///
  /// In vi, this message translates to:
  /// **'Tẩy'**
  String get classroomToolEraser;

  /// No description provided for @classroomToolLine.
  ///
  /// In vi, this message translates to:
  /// **'Đường thẳng'**
  String get classroomToolLine;

  /// No description provided for @classroomToolRect.
  ///
  /// In vi, this message translates to:
  /// **'Hình chữ nhật'**
  String get classroomToolRect;

  /// No description provided for @classroomToolEllipse.
  ///
  /// In vi, this message translates to:
  /// **'Hình elip'**
  String get classroomToolEllipse;

  /// No description provided for @classroomToolText.
  ///
  /// In vi, this message translates to:
  /// **'Chữ'**
  String get classroomToolText;

  /// No description provided for @classroomColorInk.
  ///
  /// In vi, this message translates to:
  /// **'Đen'**
  String get classroomColorInk;

  /// No description provided for @classroomColorMoss.
  ///
  /// In vi, this message translates to:
  /// **'Xanh rêu'**
  String get classroomColorMoss;

  /// No description provided for @classroomColorClay.
  ///
  /// In vi, this message translates to:
  /// **'Cam đất'**
  String get classroomColorClay;

  /// No description provided for @classroomColorRed.
  ///
  /// In vi, this message translates to:
  /// **'Đỏ'**
  String get classroomColorRed;

  /// No description provided for @classroomColorBlue.
  ///
  /// In vi, this message translates to:
  /// **'Xanh dương'**
  String get classroomColorBlue;

  /// No description provided for @classroomColorYellow.
  ///
  /// In vi, this message translates to:
  /// **'Vàng'**
  String get classroomColorYellow;

  /// No description provided for @classroomUndo.
  ///
  /// In vi, this message translates to:
  /// **'Hoàn tác'**
  String get classroomUndo;

  /// No description provided for @classroomClear.
  ///
  /// In vi, this message translates to:
  /// **'Xoá bảng'**
  String get classroomClear;

  /// No description provided for @classroomSave.
  ///
  /// In vi, this message translates to:
  /// **'Lưu ảnh bảng'**
  String get classroomSave;

  /// No description provided for @classroomClearConfirmTitle.
  ///
  /// In vi, this message translates to:
  /// **'Xoá toàn bộ bảng?'**
  String get classroomClearConfirmTitle;

  /// No description provided for @classroomClearConfirmBody.
  ///
  /// In vi, this message translates to:
  /// **'Cả hai bên sẽ không còn thấy nét vẽ. Ảnh bảng được lưu lại trước khi xoá.'**
  String get classroomClearConfirmBody;

  /// No description provided for @classroomTextPrompt.
  ///
  /// In vi, this message translates to:
  /// **'Nhập chữ'**
  String get classroomTextPrompt;

  /// No description provided for @classroomTextAdd.
  ///
  /// In vi, this message translates to:
  /// **'Thêm'**
  String get classroomTextAdd;

  /// No description provided for @classroomRotateHint.
  ///
  /// In vi, this message translates to:
  /// **'Xoay ngang điện thoại để có bảng rộng hơn.'**
  String get classroomRotateHint;

  /// No description provided for @classroomBoardJoining.
  ///
  /// In vi, this message translates to:
  /// **'Đang vào phòng…'**
  String get classroomBoardJoining;

  /// No description provided for @tutorHomeGreeting.
  ///
  /// In vi, this message translates to:
  /// **'Chào {name},'**
  String tutorHomeGreeting(String name);

  /// No description provided for @tutorHomeGreetingNoName.
  ///
  /// In vi, this message translates to:
  /// **'Chào thầy cô,'**
  String get tutorHomeGreetingNoName;

  /// No description provided for @tutorHomeNote.
  ///
  /// In vi, this message translates to:
  /// **'Hôm nay dạy gì nào?'**
  String get tutorHomeNote;

  /// No description provided for @tutorHomeProfileApproved.
  ///
  /// In vi, this message translates to:
  /// **'Hồ sơ đã được duyệt'**
  String get tutorHomeProfileApproved;

  /// No description provided for @tutorHomeProfilePending.
  ///
  /// In vi, this message translates to:
  /// **'Hồ sơ đang chờ duyệt'**
  String get tutorHomeProfilePending;

  /// No description provided for @tutorHomeProfileRejected.
  ///
  /// In vi, this message translates to:
  /// **'Hồ sơ bị từ chối'**
  String get tutorHomeProfileRejected;

  /// No description provided for @tutorHomeProfileNone.
  ///
  /// In vi, this message translates to:
  /// **'Bạn chưa tạo hồ sơ gia sư'**
  String get tutorHomeProfileNone;

  /// No description provided for @tutorHomeProfileWebNote.
  ///
  /// In vi, this message translates to:
  /// **'Hồ sơ, bằng cấp và lịch rảnh được quản lý trên web.'**
  String get tutorHomeProfileWebNote;

  /// No description provided for @tutorHomeProfileReason.
  ///
  /// In vi, this message translates to:
  /// **'Lý do: {reason}'**
  String tutorHomeProfileReason(String reason);

  /// No description provided for @tutorHomeBalanceTitle.
  ///
  /// In vi, this message translates to:
  /// **'Số dư dùng được'**
  String get tutorHomeBalanceTitle;

  /// No description provided for @tutorHomeWithdraw.
  ///
  /// In vi, this message translates to:
  /// **'Rút tiền'**
  String get tutorHomeWithdraw;

  /// No description provided for @tutorHomePendingTitle.
  ///
  /// In vi, this message translates to:
  /// **'Yêu cầu chờ xác nhận'**
  String get tutorHomePendingTitle;

  /// No description provided for @tutorHomePendingEmpty.
  ///
  /// In vi, this message translates to:
  /// **'Không có yêu cầu nào đang chờ.'**
  String get tutorHomePendingEmpty;

  /// No description provided for @tutorHomeToCloseTitle.
  ///
  /// In vi, this message translates to:
  /// **'Cần chốt buổi'**
  String get tutorHomeToCloseTitle;

  /// No description provided for @tutorHomeUpcomingTitle.
  ///
  /// In vi, this message translates to:
  /// **'Buổi sắp tới'**
  String get tutorHomeUpcomingTitle;

  /// No description provided for @tutorHomeUpcomingEmpty.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có buổi dạy sắp tới.'**
  String get tutorHomeUpcomingEmpty;

  /// No description provided for @tutorHomeSeeAll.
  ///
  /// In vi, this message translates to:
  /// **'Xem tất cả'**
  String get tutorHomeSeeAll;

  /// No description provided for @teachingTabPending.
  ///
  /// In vi, this message translates to:
  /// **'Chờ xác nhận'**
  String get teachingTabPending;

  /// No description provided for @teachingTabUpcoming.
  ///
  /// In vi, this message translates to:
  /// **'Sắp tới'**
  String get teachingTabUpcoming;

  /// No description provided for @teachingTabCompleted.
  ///
  /// In vi, this message translates to:
  /// **'Đã xong'**
  String get teachingTabCompleted;

  /// No description provided for @teachingTabCancelled.
  ///
  /// In vi, this message translates to:
  /// **'Đã huỷ'**
  String get teachingTabCancelled;

  /// No description provided for @teachingEmptyPendingTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không có yêu cầu chờ xác nhận'**
  String get teachingEmptyPendingTitle;

  /// No description provided for @teachingEmptyPendingBody.
  ///
  /// In vi, this message translates to:
  /// **'Khi học viên đặt và thanh toán, yêu cầu sẽ hiện ở đây.'**
  String get teachingEmptyPendingBody;

  /// No description provided for @teachingEmptyUpcomingTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có buổi dạy sắp tới'**
  String get teachingEmptyUpcomingTitle;

  /// No description provided for @teachingEmptyUpcomingBody.
  ///
  /// In vi, this message translates to:
  /// **'Các lịch bạn đã xác nhận sẽ nằm ở đây.'**
  String get teachingEmptyUpcomingBody;

  /// No description provided for @teachingEmptyCompletedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có lịch đã xong'**
  String get teachingEmptyCompletedTitle;

  /// No description provided for @teachingEmptyCompletedBody.
  ///
  /// In vi, this message translates to:
  /// **'Lịch hoàn tất sẽ được lưu ở đây.'**
  String get teachingEmptyCompletedBody;

  /// No description provided for @teachingEmptyCancelledTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không có lịch đã huỷ'**
  String get teachingEmptyCancelledTitle;

  /// No description provided for @teachingEmptyCancelledBody.
  ///
  /// In vi, this message translates to:
  /// **'Lịch bị huỷ, từ chối hoặc hết hạn sẽ hiện ở đây.'**
  String get teachingEmptyCancelledBody;

  /// No description provided for @tutorPaidBar.
  ///
  /// In vi, this message translates to:
  /// **'Học viên đã thanh toán. Xác nhận để giữ lịch, hoặc từ chối để hoàn tiền cho học viên.'**
  String get tutorPaidBar;

  /// No description provided for @tutorConfirm.
  ///
  /// In vi, this message translates to:
  /// **'Xác nhận'**
  String get tutorConfirm;

  /// No description provided for @tutorConfirming.
  ///
  /// In vi, this message translates to:
  /// **'Đang xác nhận…'**
  String get tutorConfirming;

  /// No description provided for @tutorReject.
  ///
  /// In vi, this message translates to:
  /// **'Từ chối'**
  String get tutorReject;

  /// No description provided for @tutorConfirmed.
  ///
  /// In vi, this message translates to:
  /// **'Đã xác nhận lịch. Học viên sẽ nhận được thông báo.'**
  String get tutorConfirmed;

  /// No description provided for @rejectTitle.
  ///
  /// In vi, this message translates to:
  /// **'Từ chối lịch học này?'**
  String get rejectTitle;

  /// No description provided for @rejectBody.
  ///
  /// In vi, this message translates to:
  /// **'Học phí {amount} sẽ hoàn về ví của {name}. Lý do được gửi kèm thông báo cho học viên.'**
  String rejectBody(String amount, String name);

  /// No description provided for @rejectReasonLabel.
  ///
  /// In vi, this message translates to:
  /// **'Lý do từ chối'**
  String get rejectReasonLabel;

  /// No description provided for @rejectReasonHint.
  ///
  /// In vi, this message translates to:
  /// **'Ví dụ: tuần này mình có lịch công tác, bạn đặt lại tuần sau nhé.'**
  String get rejectReasonHint;

  /// No description provided for @rejectReasonRequired.
  ///
  /// In vi, this message translates to:
  /// **'Nhập lý do để học viên hiểu vì sao lịch bị từ chối.'**
  String get rejectReasonRequired;

  /// No description provided for @rejectReasonTooLong.
  ///
  /// In vi, this message translates to:
  /// **'Lý do tối đa 1000 ký tự.'**
  String get rejectReasonTooLong;

  /// No description provided for @rejectKeep.
  ///
  /// In vi, this message translates to:
  /// **'Quay lại'**
  String get rejectKeep;

  /// No description provided for @rejectSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Từ chối lịch'**
  String get rejectSubmit;

  /// No description provided for @rejectSubmitting.
  ///
  /// In vi, this message translates to:
  /// **'Đang từ chối…'**
  String get rejectSubmitting;

  /// No description provided for @rejectDone.
  ///
  /// In vi, this message translates to:
  /// **'Đã từ chối lịch. Học phí đã hoàn về ví học viên.'**
  String get rejectDone;

  /// No description provided for @closeCompleted.
  ///
  /// In vi, this message translates to:
  /// **'Hoàn thành'**
  String get closeCompleted;

  /// No description provided for @closeNoShow.
  ///
  /// In vi, this message translates to:
  /// **'Học viên vắng'**
  String get closeNoShow;

  /// No description provided for @closeNotEnded.
  ///
  /// In vi, this message translates to:
  /// **'Chốt được sau khi buổi kết thúc ({time}).'**
  String closeNotEnded(String time);

  /// No description provided for @closeConfirmCompletedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chốt buổi đã hoàn thành?'**
  String get closeConfirmCompletedTitle;

  /// No description provided for @closeConfirmNoShowTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chốt học viên vắng mặt?'**
  String get closeConfirmNoShowTitle;

  /// No description provided for @closeConfirmBody.
  ///
  /// In vi, this message translates to:
  /// **'Buổi {when}. Học viên có {hours} giờ để khiếu nại; sau đó {amount} (trừ phí nền tảng) được giải ngân vào ví của bạn.'**
  String closeConfirmBody(String hours, String when, String amount);

  /// No description provided for @closeConfirmNoShowBody.
  ///
  /// In vi, this message translates to:
  /// **'Chỉ chọn khi học viên không vào lớp. Buổi {when} vẫn được tính phí; học viên có {hours} giờ để khiếu nại.'**
  String closeConfirmNoShowBody(String hours, String when);

  /// No description provided for @closeKeep.
  ///
  /// In vi, this message translates to:
  /// **'Quay lại'**
  String get closeKeep;

  /// No description provided for @closeSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Chốt buổi'**
  String get closeSubmit;

  /// No description provided for @closeSubmitting.
  ///
  /// In vi, this message translates to:
  /// **'Đang chốt…'**
  String get closeSubmitting;

  /// No description provided for @closeDoneCompleted.
  ///
  /// In vi, this message translates to:
  /// **'Đã chốt buổi hoàn thành.'**
  String get closeDoneCompleted;

  /// No description provided for @closeDoneNoShow.
  ///
  /// In vi, this message translates to:
  /// **'Đã chốt học viên vắng mặt.'**
  String get closeDoneNoShow;

  /// No description provided for @walletWithdraw.
  ///
  /// In vi, this message translates to:
  /// **'Rút tiền'**
  String get walletWithdraw;

  /// No description provided for @wdTitle.
  ///
  /// In vi, this message translates to:
  /// **'Rút tiền'**
  String get wdTitle;

  /// No description provided for @wdDescription.
  ///
  /// In vi, this message translates to:
  /// **'Chuyển số dư dùng được về tài khoản ngân hàng. Quản trị duyệt và chuyển khoản thủ công.'**
  String get wdDescription;

  /// No description provided for @wdBack.
  ///
  /// In vi, this message translates to:
  /// **'Ví'**
  String get wdBack;

  /// No description provided for @wdRequest.
  ///
  /// In vi, this message translates to:
  /// **'Yêu cầu rút tiền'**
  String get wdRequest;

  /// No description provided for @wdPendingNote.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đang có một yêu cầu chờ duyệt. Huỷ yêu cầu đó nếu muốn đổi số tiền hoặc tài khoản.'**
  String get wdPendingNote;

  /// No description provided for @wdNothing.
  ///
  /// In vi, this message translates to:
  /// **'Số dư dùng được dưới mức rút tối thiểu {min}.'**
  String wdNothing(String min);

  /// No description provided for @wdListTitle.
  ///
  /// In vi, this message translates to:
  /// **'Yêu cầu rút tiền'**
  String get wdListTitle;

  /// No description provided for @wdEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có yêu cầu rút tiền nào'**
  String get wdEmptyTitle;

  /// No description provided for @wdEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Khi buổi dạy được giải ngân, bạn rút số dư dùng được về ngân hàng tại đây.'**
  String get wdEmptyBody;

  /// No description provided for @wdToAccount.
  ///
  /// In vi, this message translates to:
  /// **'{bank} · {account} · {holder}'**
  String wdToAccount(String bank, String account, String holder);

  /// No description provided for @wdCreatedAt.
  ///
  /// In vi, this message translates to:
  /// **'Gửi lúc {time}'**
  String wdCreatedAt(String time);

  /// No description provided for @wdProcessedAt.
  ///
  /// In vi, this message translates to:
  /// **'xử lý lúc {time}'**
  String wdProcessedAt(String time);

  /// No description provided for @wdReference.
  ///
  /// In vi, this message translates to:
  /// **'Mã chuyển khoản: {ref}'**
  String wdReference(String ref);

  /// No description provided for @wdRejectedReason.
  ///
  /// In vi, this message translates to:
  /// **'Lý do từ chối: {reason}'**
  String wdRejectedReason(String reason);

  /// No description provided for @wdStatusRequested.
  ///
  /// In vi, this message translates to:
  /// **'Chờ duyệt'**
  String get wdStatusRequested;

  /// No description provided for @wdStatusPaid.
  ///
  /// In vi, this message translates to:
  /// **'Đã chuyển khoản'**
  String get wdStatusPaid;

  /// No description provided for @wdStatusRejected.
  ///
  /// In vi, this message translates to:
  /// **'Bị từ chối'**
  String get wdStatusRejected;

  /// No description provided for @wdStatusCancelled.
  ///
  /// In vi, this message translates to:
  /// **'Đã huỷ'**
  String get wdStatusCancelled;

  /// No description provided for @wdStatusUnknown.
  ///
  /// In vi, this message translates to:
  /// **'Không rõ'**
  String get wdStatusUnknown;

  /// No description provided for @wdCancel.
  ///
  /// In vi, this message translates to:
  /// **'Huỷ yêu cầu'**
  String get wdCancel;

  /// No description provided for @wdCancelTitle.
  ///
  /// In vi, this message translates to:
  /// **'Huỷ yêu cầu rút tiền?'**
  String get wdCancelTitle;

  /// No description provided for @wdCancelBody.
  ///
  /// In vi, this message translates to:
  /// **'{amount} sẽ trở lại số dư dùng được của bạn.'**
  String wdCancelBody(String amount);

  /// No description provided for @wdKeep.
  ///
  /// In vi, this message translates to:
  /// **'Giữ yêu cầu'**
  String get wdKeep;

  /// No description provided for @wdCancelling.
  ///
  /// In vi, this message translates to:
  /// **'Đang huỷ…'**
  String get wdCancelling;

  /// No description provided for @wdCancelled.
  ///
  /// In vi, this message translates to:
  /// **'Đã huỷ yêu cầu. Tiền đã trở lại số dư dùng được.'**
  String get wdCancelled;

  /// No description provided for @wdSheetTitle.
  ///
  /// In vi, this message translates to:
  /// **'Rút tiền về ngân hàng'**
  String get wdSheetTitle;

  /// No description provided for @wdSheetDescription.
  ///
  /// In vi, this message translates to:
  /// **'Có thể rút tối đa {available}. Tiền chuyển sang mục \"Chờ rút\" tới khi quản trị chuyển khoản.'**
  String wdSheetDescription(String available);

  /// No description provided for @wdAmount.
  ///
  /// In vi, this message translates to:
  /// **'Số tiền (VND)'**
  String get wdAmount;

  /// No description provided for @wdAmountHint.
  ///
  /// In vi, this message translates to:
  /// **'Tối thiểu {min}, số nguyên.'**
  String wdAmountHint(String min);

  /// No description provided for @wdAmountInvalid.
  ///
  /// In vi, this message translates to:
  /// **'Nhập số tiền nguyên, tối thiểu {min}.'**
  String wdAmountInvalid(String min);

  /// No description provided for @wdAmountTooHigh.
  ///
  /// In vi, this message translates to:
  /// **'Số tiền vượt số dư dùng được ({available}).'**
  String wdAmountTooHigh(String available);

  /// No description provided for @wdAll.
  ///
  /// In vi, this message translates to:
  /// **'Rút hết'**
  String get wdAll;

  /// No description provided for @wdBankName.
  ///
  /// In vi, this message translates to:
  /// **'Ngân hàng'**
  String get wdBankName;

  /// No description provided for @wdBankNameHint.
  ///
  /// In vi, this message translates to:
  /// **'Ví dụ: Vietcombank'**
  String get wdBankNameHint;

  /// No description provided for @wdBankNameInvalid.
  ///
  /// In vi, this message translates to:
  /// **'Nhập tên ngân hàng (tối đa 100 ký tự).'**
  String get wdBankNameInvalid;

  /// No description provided for @wdBankAccount.
  ///
  /// In vi, this message translates to:
  /// **'Số tài khoản'**
  String get wdBankAccount;

  /// No description provided for @wdBankAccountHint.
  ///
  /// In vi, this message translates to:
  /// **'Chỉ chữ số, 6–20 số. Sau khi gửi, số tài khoản chỉ hiện dạng đã che.'**
  String get wdBankAccountHint;

  /// No description provided for @wdBankAccountInvalid.
  ///
  /// In vi, this message translates to:
  /// **'Số tài khoản gồm 6–20 chữ số.'**
  String get wdBankAccountInvalid;

  /// No description provided for @wdHolder.
  ///
  /// In vi, this message translates to:
  /// **'Chủ tài khoản'**
  String get wdHolder;

  /// No description provided for @wdHolderHint.
  ///
  /// In vi, this message translates to:
  /// **'Ví dụ: NGUYEN THI LAN'**
  String get wdHolderHint;

  /// No description provided for @wdHolderInvalid.
  ///
  /// In vi, this message translates to:
  /// **'Nhập tên chủ tài khoản (tối đa 100 ký tự).'**
  String get wdHolderInvalid;

  /// No description provided for @wdSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Gửi yêu cầu'**
  String get wdSubmit;

  /// No description provided for @wdSubmitting.
  ///
  /// In vi, this message translates to:
  /// **'Đang gửi…'**
  String get wdSubmitting;

  /// No description provided for @wdSuccess.
  ///
  /// In vi, this message translates to:
  /// **'Đã gửi yêu cầu rút {amount}. Quản trị sẽ xử lý sớm.'**
  String wdSuccess(String amount);

  /// No description provided for @aiTitle.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng AI'**
  String get aiTitle;

  /// No description provided for @aiCardTitle.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng AI'**
  String get aiCardTitle;

  /// No description provided for @aiCardSubtitle.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi bài, ôn tập từ tài liệu buổi học, ngay trong ứng dụng.'**
  String get aiCardSubtitle;

  /// No description provided for @aiOpen.
  ///
  /// In vi, this message translates to:
  /// **'Mở trợ giảng'**
  String get aiOpen;

  /// No description provided for @aiLocalBadge.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng AI · tự động lọc nội dung không phù hợp'**
  String get aiLocalBadge;

  /// No description provided for @aiNewChat.
  ///
  /// In vi, this message translates to:
  /// **'Cuộc trò chuyện mới'**
  String get aiNewChat;

  /// No description provided for @aiUntitled.
  ///
  /// In vi, this message translates to:
  /// **'Cuộc trò chuyện mới'**
  String get aiUntitled;

  /// No description provided for @aiLoginPrompt.
  ///
  /// In vi, this message translates to:
  /// **'Đăng nhập để hỏi trợ giảng'**
  String get aiLoginPrompt;

  /// No description provided for @aiListEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có cuộc trò chuyện nào'**
  String get aiListEmptyTitle;

  /// No description provided for @aiListEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi trợ giảng một bài toán, một khái niệm hoặc nhờ ôn lại tài liệu buổi học.'**
  String get aiListEmptyBody;

  /// No description provided for @aiStartChat.
  ///
  /// In vi, this message translates to:
  /// **'Bắt đầu hỏi'**
  String get aiStartChat;

  /// No description provided for @aiToolsTitle.
  ///
  /// In vi, this message translates to:
  /// **'Công cụ học'**
  String get aiToolsTitle;

  /// No description provided for @aiChatsTitle.
  ///
  /// In vi, this message translates to:
  /// **'Cuộc trò chuyện'**
  String get aiChatsTitle;

  /// No description provided for @focusStamp.
  ///
  /// In vi, this message translates to:
  /// **'Xong!'**
  String get focusStamp;

  /// No description provided for @focusNote.
  ///
  /// In vi, this message translates to:
  /// **'Cất điện thoại, mở vở ra!'**
  String get focusNote;

  /// No description provided for @aiEntryDocuments.
  ///
  /// In vi, this message translates to:
  /// **'Tài liệu'**
  String get aiEntryDocuments;

  /// No description provided for @aiEntryDocumentsHint.
  ///
  /// In vi, this message translates to:
  /// **'Tải tài liệu lên để trợ giảng trích dẫn'**
  String get aiEntryDocumentsHint;

  /// No description provided for @aiEntryStudy.
  ///
  /// In vi, this message translates to:
  /// **'Ôn tập'**
  String get aiEntryStudy;

  /// No description provided for @aiEntryStudyHint.
  ///
  /// In vi, this message translates to:
  /// **'Câu trắc nghiệm và thẻ ghi nhớ đã tạo'**
  String get aiEntryStudyHint;

  /// No description provided for @aiEntryMatch.
  ///
  /// In vi, this message translates to:
  /// **'Gợi ý gia sư'**
  String get aiEntryMatch;

  /// No description provided for @aiEntryMatchHint.
  ///
  /// In vi, this message translates to:
  /// **'Mô tả nhu cầu, tìm gia sư phù hợp'**
  String get aiEntryMatchHint;

  /// No description provided for @aiDeleteChat.
  ///
  /// In vi, this message translates to:
  /// **'Xoá cuộc trò chuyện'**
  String get aiDeleteChat;

  /// No description provided for @aiDeleteChatConfirm.
  ///
  /// In vi, this message translates to:
  /// **'Xoá cuộc trò chuyện này cùng toàn bộ tin nhắn?'**
  String get aiDeleteChatConfirm;

  /// No description provided for @commonDelete.
  ///
  /// In vi, this message translates to:
  /// **'Xoá'**
  String get commonDelete;

  /// No description provided for @aiBannerOffTitle.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng đang tạm nghỉ'**
  String get aiBannerOffTitle;

  /// No description provided for @aiSlowFirstToken.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng đang chậm hơn thường lệ (máy chạy mô hình đang bận hoặc vừa nạp model). Bạn chờ thêm chút, hoặc bấm Dừng rồi hỏi ngắn hơn.'**
  String get aiSlowFirstToken;

  /// No description provided for @aiBannerOffBody.
  ///
  /// In vi, this message translates to:
  /// **'Máy chạy mô hình chưa bật. Bạn vẫn xem được lịch sử và tải tài liệu lên.'**
  String get aiBannerOffBody;

  /// No description provided for @aiBannerDisabled.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng đang bị tắt trên hệ thống.'**
  String get aiBannerDisabled;

  /// No description provided for @aiRecheck.
  ///
  /// In vi, this message translates to:
  /// **'Kiểm tra lại'**
  String get aiRecheck;

  /// No description provided for @aiQuotaLeft.
  ///
  /// In vi, this message translates to:
  /// **'Còn {remaining}/{limit} câu hỏi hôm nay'**
  String aiQuotaLeft(String remaining, String limit);

  /// No description provided for @aiQuotaOut.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã dùng hết lượt hôm nay, lượt mới lúc 00:00.'**
  String get aiQuotaOut;

  /// No description provided for @aiThreadFallback.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng'**
  String get aiThreadFallback;

  /// No description provided for @aiBookingChip.
  ///
  /// In vi, this message translates to:
  /// **'Gắn với buổi học'**
  String get aiBookingChip;

  /// No description provided for @aiThreadEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Hãy đặt câu hỏi đầu tiên'**
  String get aiThreadEmptyTitle;

  /// No description provided for @aiThreadEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Chọn chế độ bên dưới: gợi ý, giải thích từng bước hoặc trả lời nhanh.'**
  String get aiThreadEmptyBody;

  /// No description provided for @aiLoadOlder.
  ///
  /// In vi, this message translates to:
  /// **'Tải tin cũ hơn'**
  String get aiLoadOlder;

  /// No description provided for @aiModeHint.
  ///
  /// In vi, this message translates to:
  /// **'Gợi ý'**
  String get aiModeHint;

  /// No description provided for @aiModeExplain.
  ///
  /// In vi, this message translates to:
  /// **'Giải thích'**
  String get aiModeExplain;

  /// No description provided for @aiModeAnswer.
  ///
  /// In vi, this message translates to:
  /// **'Trả lời nhanh'**
  String get aiModeAnswer;

  /// No description provided for @aiModeHintDesc.
  ///
  /// In vi, this message translates to:
  /// **'Mình sẽ gợi ý từng bước, không đưa đáp án ngay.'**
  String get aiModeHintDesc;

  /// No description provided for @aiModeExplainDesc.
  ///
  /// In vi, this message translates to:
  /// **'Mình sẽ giải thích chi tiết từng bước.'**
  String get aiModeExplainDesc;

  /// No description provided for @aiModeAnswerDesc.
  ///
  /// In vi, this message translates to:
  /// **'Mình sẽ đưa câu trả lời gọn, kèm lý do ngắn.'**
  String get aiModeAnswerDesc;

  /// No description provided for @aiAnswerLabel.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng · {mode}'**
  String aiAnswerLabel(String mode);

  /// No description provided for @aiComposerHint.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi về bài học…'**
  String get aiComposerHint;

  /// No description provided for @aiComposerOff.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng đang tạm nghỉ'**
  String get aiComposerOff;

  /// No description provided for @aiSend.
  ///
  /// In vi, this message translates to:
  /// **'Gửi'**
  String get aiSend;

  /// No description provided for @aiStop.
  ///
  /// In vi, this message translates to:
  /// **'Dừng'**
  String get aiStop;

  /// No description provided for @aiReadingDocs.
  ///
  /// In vi, this message translates to:
  /// **'Đang đọc tài liệu…'**
  String get aiReadingDocs;

  /// No description provided for @aiWriting.
  ///
  /// In vi, this message translates to:
  /// **'Đang soạn câu trả lời…'**
  String get aiWriting;

  /// No description provided for @aiStopped.
  ///
  /// In vi, this message translates to:
  /// **'Đã dừng.'**
  String get aiStopped;

  /// No description provided for @aiContinueAsking.
  ///
  /// In vi, this message translates to:
  /// **'Tiếp tục hỏi'**
  String get aiContinueAsking;

  /// No description provided for @aiModerated.
  ///
  /// In vi, this message translates to:
  /// **'Nội dung đã được lọc'**
  String get aiModerated;

  /// No description provided for @aiNotGrounded.
  ///
  /// In vi, this message translates to:
  /// **'Không dựa trên tài liệu'**
  String get aiNotGrounded;

  /// No description provided for @aiNotGroundedPrefix.
  ///
  /// In vi, this message translates to:
  /// **'Tài liệu của bạn chưa nói về điều này.'**
  String get aiNotGroundedPrefix;

  /// No description provided for @aiSources.
  ///
  /// In vi, this message translates to:
  /// **'Nguồn'**
  String get aiSources;

  /// No description provided for @aiCitationChip.
  ///
  /// In vi, this message translates to:
  /// **'Nguồn {index}'**
  String aiCitationChip(String index);

  /// No description provided for @aiPageShort.
  ///
  /// In vi, this message translates to:
  /// **'tr. {page}'**
  String aiPageShort(String page);

  /// No description provided for @aiCitationPage.
  ///
  /// In vi, this message translates to:
  /// **'Trang {page}'**
  String aiCitationPage(String page);

  /// No description provided for @aiCitationFailed.
  ///
  /// In vi, this message translates to:
  /// **'Không mở được đoạn trích này.'**
  String get aiCitationFailed;

  /// No description provided for @aiCopy.
  ///
  /// In vi, this message translates to:
  /// **'Sao chép'**
  String get aiCopy;

  /// No description provided for @aiCopied.
  ///
  /// In vi, this message translates to:
  /// **'Đã sao chép'**
  String get aiCopied;

  /// No description provided for @aiDocsTitle.
  ///
  /// In vi, this message translates to:
  /// **'Tài liệu'**
  String get aiDocsTitle;

  /// No description provided for @aiDocsUpload.
  ///
  /// In vi, this message translates to:
  /// **'Tải tài liệu lên'**
  String get aiDocsUpload;

  /// No description provided for @aiDocsEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có tài liệu'**
  String get aiDocsEmptyTitle;

  /// No description provided for @aiDocsEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Tải PDF, DOCX, Markdown hoặc văn bản để trợ giảng trích dẫn khi trả lời.'**
  String get aiDocsEmptyBody;

  /// No description provided for @aiDocPending.
  ///
  /// In vi, this message translates to:
  /// **'Đang chờ'**
  String get aiDocPending;

  /// No description provided for @aiDocProcessing.
  ///
  /// In vi, this message translates to:
  /// **'Đang xử lý'**
  String get aiDocProcessing;

  /// No description provided for @aiDocReady.
  ///
  /// In vi, this message translates to:
  /// **'Sẵn sàng'**
  String get aiDocReady;

  /// No description provided for @aiDocFailed.
  ///
  /// In vi, this message translates to:
  /// **'Lỗi'**
  String get aiDocFailed;

  /// No description provided for @aiDocMeta.
  ///
  /// In vi, this message translates to:
  /// **'{pages} trang · {chunks} đoạn'**
  String aiDocMeta(String pages, String chunks);

  /// No description provided for @aiDocUploaded.
  ///
  /// In vi, this message translates to:
  /// **'Đã tải lên, đang xử lý.'**
  String get aiDocUploaded;

  /// No description provided for @aiDocDeleteConfirm.
  ///
  /// In vi, this message translates to:
  /// **'Xoá tài liệu này?'**
  String get aiDocDeleteConfirm;

  /// No description provided for @aiDocPickFailed.
  ///
  /// In vi, this message translates to:
  /// **'Không chọn được tệp.'**
  String get aiDocPickFailed;

  /// No description provided for @aiStudyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Ôn tập'**
  String get aiStudyTitle;

  /// No description provided for @aiStudyEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có bài ôn tập'**
  String get aiStudyEmptyTitle;

  /// No description provided for @aiStudyEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Tạo câu trắc nghiệm hoặc thẻ ghi nhớ từ tài liệu hay một chủ đề.'**
  String get aiStudyEmptyBody;

  /// No description provided for @aiStudyCreate.
  ///
  /// In vi, this message translates to:
  /// **'Tạo bài ôn tập'**
  String get aiStudyCreate;

  /// No description provided for @aiKindQuiz.
  ///
  /// In vi, this message translates to:
  /// **'Trắc nghiệm'**
  String get aiKindQuiz;

  /// No description provided for @aiKindFlashcards.
  ///
  /// In vi, this message translates to:
  /// **'Thẻ ghi nhớ'**
  String get aiKindFlashcards;

  /// No description provided for @aiKindSummary.
  ///
  /// In vi, this message translates to:
  /// **'Tóm tắt buổi học'**
  String get aiKindSummary;

  /// No description provided for @aiKindPlan.
  ///
  /// In vi, this message translates to:
  /// **'Kế hoạch học tập'**
  String get aiKindPlan;

  /// No description provided for @aiItemCount.
  ///
  /// In vi, this message translates to:
  /// **'{count} mục'**
  String aiItemCount(String count);

  /// No description provided for @aiGenTitle.
  ///
  /// In vi, this message translates to:
  /// **'Tạo bài ôn tập'**
  String get aiGenTitle;

  /// No description provided for @aiGenKind.
  ///
  /// In vi, this message translates to:
  /// **'Loại'**
  String get aiGenKind;

  /// No description provided for @aiGenTopic.
  ///
  /// In vi, this message translates to:
  /// **'Chủ đề (tuỳ chọn)'**
  String get aiGenTopic;

  /// No description provided for @aiGenTopicHint.
  ///
  /// In vi, this message translates to:
  /// **'Ví dụ: đạo hàm của hàm số hợp'**
  String get aiGenTopicHint;

  /// No description provided for @aiGenDocs.
  ///
  /// In vi, this message translates to:
  /// **'Tài liệu nguồn'**
  String get aiGenDocs;

  /// No description provided for @aiGenNoDocs.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có tài liệu sẵn sàng. Bạn có thể nhập chủ đề.'**
  String get aiGenNoDocs;

  /// No description provided for @aiGenSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Tạo'**
  String get aiGenSubmit;

  /// No description provided for @aiGenCreating.
  ///
  /// In vi, this message translates to:
  /// **'Đang tạo, có thể mất vài chục giây…'**
  String get aiGenCreating;

  /// No description provided for @aiGenNeedSource.
  ///
  /// In vi, this message translates to:
  /// **'Chọn tài liệu hoặc nhập chủ đề.'**
  String get aiGenNeedSource;

  /// No description provided for @aiQuizProgress.
  ///
  /// In vi, this message translates to:
  /// **'Câu {n}/{total}'**
  String aiQuizProgress(String n, String total);

  /// No description provided for @aiQuizNext.
  ///
  /// In vi, this message translates to:
  /// **'Câu tiếp'**
  String get aiQuizNext;

  /// No description provided for @aiQuizSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Nộp bài'**
  String get aiQuizSubmit;

  /// No description provided for @aiQuizScore.
  ///
  /// In vi, this message translates to:
  /// **'Đúng {score}/{total} câu'**
  String aiQuizScore(String score, String total);

  /// No description provided for @aiQuizCorrect.
  ///
  /// In vi, this message translates to:
  /// **'Đúng'**
  String get aiQuizCorrect;

  /// No description provided for @aiQuizWrong.
  ///
  /// In vi, this message translates to:
  /// **'Sai'**
  String get aiQuizWrong;

  /// No description provided for @aiQuizSkipped.
  ///
  /// In vi, this message translates to:
  /// **'Bỏ trống'**
  String get aiQuizSkipped;

  /// No description provided for @aiQuizCorrectAnswer.
  ///
  /// In vi, this message translates to:
  /// **'Đáp án đúng: {answer}'**
  String aiQuizCorrectAnswer(String answer);

  /// No description provided for @aiQuizRetry.
  ///
  /// In vi, this message translates to:
  /// **'Làm lại'**
  String get aiQuizRetry;

  /// No description provided for @aiQuizReview.
  ///
  /// In vi, this message translates to:
  /// **'Kết quả'**
  String get aiQuizReview;

  /// No description provided for @aiCardProgress.
  ///
  /// In vi, this message translates to:
  /// **'Thẻ {n}/{total}'**
  String aiCardProgress(String n, String total);

  /// No description provided for @aiCardFlip.
  ///
  /// In vi, this message translates to:
  /// **'Chạm để lật thẻ'**
  String get aiCardFlip;

  /// No description provided for @aiCardKnown.
  ///
  /// In vi, this message translates to:
  /// **'Đã nhớ'**
  String get aiCardKnown;

  /// No description provided for @aiCardUnknown.
  ///
  /// In vi, this message translates to:
  /// **'Chưa nhớ'**
  String get aiCardUnknown;

  /// No description provided for @aiCardDone.
  ///
  /// In vi, this message translates to:
  /// **'Đã xem hết bộ thẻ: nhớ {known}/{total}'**
  String aiCardDone(String known, String total);

  /// No description provided for @aiCardAgain.
  ///
  /// In vi, this message translates to:
  /// **'Ôn lại từ đầu'**
  String get aiCardAgain;

  /// No description provided for @aiSummaryKeyPoints.
  ///
  /// In vi, this message translates to:
  /// **'Ý chính'**
  String get aiSummaryKeyPoints;

  /// No description provided for @aiSummaryTerms.
  ///
  /// In vi, this message translates to:
  /// **'Thuật ngữ'**
  String get aiSummaryTerms;

  /// No description provided for @aiSummaryHomework.
  ///
  /// In vi, this message translates to:
  /// **'Bài tập về nhà'**
  String get aiSummaryHomework;

  /// No description provided for @aiPlanWeek.
  ///
  /// In vi, this message translates to:
  /// **'Tuần {week}'**
  String aiPlanWeek(String week);

  /// No description provided for @aiPlanMinutes.
  ///
  /// In vi, this message translates to:
  /// **'{minutes} phút'**
  String aiPlanMinutes(String minutes);

  /// No description provided for @aiPlanTips.
  ///
  /// In vi, this message translates to:
  /// **'Lời khuyên'**
  String get aiPlanTips;

  /// No description provided for @aiMatchTitle.
  ///
  /// In vi, this message translates to:
  /// **'Gợi ý gia sư'**
  String get aiMatchTitle;

  /// No description provided for @aiMatchLabel.
  ///
  /// In vi, this message translates to:
  /// **'Bạn cần học gì?'**
  String get aiMatchLabel;

  /// No description provided for @aiMatchHint.
  ///
  /// In vi, this message translates to:
  /// **'Ví dụ: Cần gia sư Toán lớp 11, học online, dưới 200k một giờ'**
  String get aiMatchHint;

  /// No description provided for @aiMatchSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư'**
  String get aiMatchSubmit;

  /// No description provided for @aiMatchSearching.
  ///
  /// In vi, this message translates to:
  /// **'Đang tìm gia sư phù hợp…'**
  String get aiMatchSearching;

  /// No description provided for @aiMatchEmpty.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có gia sư khớp mô tả. Hãy thử mô tả khác hoặc dùng bộ lọc.'**
  String get aiMatchEmpty;

  /// No description provided for @aiMatchFilters.
  ///
  /// In vi, this message translates to:
  /// **'Bộ lọc đã áp dụng'**
  String get aiMatchFilters;

  /// No description provided for @aiMatchBudget.
  ///
  /// In vi, this message translates to:
  /// **'Tối đa {amount} mỗi giờ'**
  String aiMatchBudget(String amount);

  /// No description provided for @aiMatchWhy.
  ///
  /// In vi, this message translates to:
  /// **'Phù hợp vì'**
  String get aiMatchWhy;

  /// No description provided for @aiMatchUseFilters.
  ///
  /// In vi, this message translates to:
  /// **'Dùng bộ lọc thường'**
  String get aiMatchUseFilters;

  /// No description provided for @aiVoiceTooltip.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi bằng giọng nói'**
  String get aiVoiceTooltip;

  /// No description provided for @aiVoiceUnavailable.
  ///
  /// In vi, this message translates to:
  /// **'Chuyển giọng nói thành chữ chưa sẵn sàng'**
  String get aiVoiceUnavailable;

  /// No description provided for @aiVoiceRationaleTitle.
  ///
  /// In vi, this message translates to:
  /// **'Cho phép dùng micro?'**
  String get aiVoiceRationaleTitle;

  /// No description provided for @aiVoiceRationaleBody.
  ///
  /// In vi, this message translates to:
  /// **'Micro chỉ dùng khi bạn bấm ghi một câu hỏi. Âm thanh được chuyển thành chữ trên máy chủ của nền tảng và không được lưu lại.'**
  String get aiVoiceRationaleBody;

  /// No description provided for @aiVoiceAllow.
  ///
  /// In vi, this message translates to:
  /// **'Cho phép'**
  String get aiVoiceAllow;

  /// No description provided for @aiVoiceDenied.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có quyền dùng micro. Bạn vẫn có thể gõ câu hỏi.'**
  String get aiVoiceDenied;

  /// No description provided for @aiVoiceDeniedForever.
  ///
  /// In vi, this message translates to:
  /// **'Quyền micro đã bị chặn. Mở cài đặt để bật lại.'**
  String get aiVoiceDeniedForever;

  /// No description provided for @aiVoiceOpenSettings.
  ///
  /// In vi, this message translates to:
  /// **'Mở cài đặt'**
  String get aiVoiceOpenSettings;

  /// No description provided for @aiVoiceRecording.
  ///
  /// In vi, this message translates to:
  /// **'Đang ghi âm'**
  String get aiVoiceRecording;

  /// No description provided for @aiVoiceDone.
  ///
  /// In vi, this message translates to:
  /// **'Xong'**
  String get aiVoiceDone;

  /// No description provided for @aiVoiceTranscribing.
  ///
  /// In vi, this message translates to:
  /// **'Đang chuyển thành chữ…'**
  String get aiVoiceTranscribing;

  /// No description provided for @aiVoiceFailed.
  ///
  /// In vi, this message translates to:
  /// **'Không chuyển được giọng nói. Thử lại hoặc gõ câu hỏi.'**
  String get aiVoiceFailed;

  /// No description provided for @aiVoiceEmpty.
  ///
  /// In vi, this message translates to:
  /// **'Không nghe rõ lời nói. Thử lại nhé.'**
  String get aiVoiceEmpty;

  /// No description provided for @aiVoiceTimer.
  ///
  /// In vi, this message translates to:
  /// **'{elapsed} / {max}'**
  String aiVoiceTimer(String elapsed, String max);

  /// No description provided for @aiAskAboutBooking.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi trợ giảng về buổi này'**
  String get aiAskAboutBooking;

  /// No description provided for @agoJustNow.
  ///
  /// In vi, this message translates to:
  /// **'Vừa xong'**
  String get agoJustNow;

  /// No description provided for @agoMinutes.
  ///
  /// In vi, this message translates to:
  /// **'{count} phút trước'**
  String agoMinutes(String count);

  /// No description provided for @agoHours.
  ///
  /// In vi, this message translates to:
  /// **'{count} giờ trước'**
  String agoHours(String count);

  /// No description provided for @relativeToday.
  ///
  /// In vi, this message translates to:
  /// **'Hôm nay, {time}'**
  String relativeToday(String time);

  /// No description provided for @relativeYesterday.
  ///
  /// In vi, this message translates to:
  /// **'Hôm qua, {time}'**
  String relativeYesterday(String time);

  /// No description provided for @relativeTomorrow.
  ///
  /// In vi, this message translates to:
  /// **'Ngày mai, {time}'**
  String relativeTomorrow(String time);

  /// No description provided for @gamificationTitle.
  ///
  /// In vi, this message translates to:
  /// **'Thành tích'**
  String get gamificationTitle;

  /// No description provided for @gamificationDescription.
  ///
  /// In vi, this message translates to:
  /// **'Điểm kinh nghiệm, cấp độ và huy hiệu bạn nhận được khi học và dạy.'**
  String get gamificationDescription;

  /// No description provided for @gamificationErrorTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa tải được thành tích'**
  String get gamificationErrorTitle;

  /// No description provided for @gamificationLoading.
  ///
  /// In vi, this message translates to:
  /// **'Đang tải thành tích…'**
  String get gamificationLoading;

  /// No description provided for @gamificationLevelLabel.
  ///
  /// In vi, this message translates to:
  /// **'Cấp độ hiện tại'**
  String get gamificationLevelLabel;

  /// No description provided for @gamificationLevelValue.
  ///
  /// In vi, this message translates to:
  /// **'Cấp {level}'**
  String gamificationLevelValue(String level);

  /// No description provided for @gamificationTotalXp.
  ///
  /// In vi, this message translates to:
  /// **'{xp} XP'**
  String gamificationTotalXp(String xp);

  /// No description provided for @gamificationTotalXpLabel.
  ///
  /// In vi, this message translates to:
  /// **'Tổng điểm'**
  String get gamificationTotalXpLabel;

  /// No description provided for @gamificationProgressLabel.
  ///
  /// In vi, this message translates to:
  /// **'Tiến độ lên cấp {next}'**
  String gamificationProgressLabel(String next);

  /// No description provided for @gamificationProgressValue.
  ///
  /// In vi, this message translates to:
  /// **'{into} / {width} XP'**
  String gamificationProgressValue(String into, String width);

  /// No description provided for @gamificationRemaining.
  ///
  /// In vi, this message translates to:
  /// **'Còn {remaining} XP nữa để lên cấp {next}.'**
  String gamificationRemaining(String remaining, String next);

  /// No description provided for @gamificationHowTo.
  ///
  /// In vi, this message translates to:
  /// **'Hoàn thành buổi học, viết đánh giá và nộp bài tập để nhận thêm điểm.'**
  String get gamificationHowTo;

  /// No description provided for @gamificationChipText.
  ///
  /// In vi, this message translates to:
  /// **'Cấp {level} · {xp} XP'**
  String gamificationChipText(String level, String xp);

  /// No description provided for @gamificationChipLabel.
  ///
  /// In vi, this message translates to:
  /// **'Thành tích: cấp {level}, {xp} XP'**
  String gamificationChipLabel(String level, String xp);

  /// No description provided for @gamificationBadgesTitle.
  ///
  /// In vi, this message translates to:
  /// **'Huy hiệu'**
  String get gamificationBadgesTitle;

  /// No description provided for @gamificationBadgesSummary.
  ///
  /// In vi, this message translates to:
  /// **'Đã đạt {earned}/{total}'**
  String gamificationBadgesSummary(String earned, String total);

  /// No description provided for @gamificationEarnedOn.
  ///
  /// In vi, this message translates to:
  /// **'Đạt ngày {date}'**
  String gamificationEarnedOn(String date);

  /// No description provided for @gamificationNotEarned.
  ///
  /// In vi, this message translates to:
  /// **'Chưa đạt'**
  String get gamificationNotEarned;

  /// No description provided for @gamificationBadgesEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có huy hiệu nào'**
  String get gamificationBadgesEmptyTitle;

  /// No description provided for @gamificationBadgesEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Huy hiệu dành cho vai trò của bạn sẽ hiện ở đây.'**
  String get gamificationBadgesEmptyBody;

  /// No description provided for @gamificationRecentTitle.
  ///
  /// In vi, this message translates to:
  /// **'Hoạt động gần đây'**
  String get gamificationRecentTitle;

  /// No description provided for @gamificationRecentPoints.
  ///
  /// In vi, this message translates to:
  /// **'+{points} XP'**
  String gamificationRecentPoints(String points);

  /// No description provided for @gamificationRecentEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có điểm nào'**
  String get gamificationRecentEmptyTitle;

  /// No description provided for @gamificationRecentEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Sau buổi học đầu tiên, điểm kinh nghiệm của bạn sẽ được ghi ở đây.'**
  String get gamificationRecentEmptyBody;

  /// No description provided for @gamificationKindSessionCompleted.
  ///
  /// In vi, this message translates to:
  /// **'Hoàn thành buổi học'**
  String get gamificationKindSessionCompleted;

  /// No description provided for @gamificationKindReviewGiven.
  ///
  /// In vi, this message translates to:
  /// **'Viết đánh giá'**
  String get gamificationKindReviewGiven;

  /// No description provided for @gamificationKindAssignmentSubmitted.
  ///
  /// In vi, this message translates to:
  /// **'Nộp bài tập'**
  String get gamificationKindAssignmentSubmitted;

  /// No description provided for @gamificationKindAssignmentGraded.
  ///
  /// In vi, this message translates to:
  /// **'Bài tập được chấm'**
  String get gamificationKindAssignmentGraded;

  /// No description provided for @gamificationKindFallback.
  ///
  /// In vi, this message translates to:
  /// **'Cộng điểm'**
  String get gamificationKindFallback;

  /// No description provided for @assignmentsTitleStudent.
  ///
  /// In vi, this message translates to:
  /// **'Bài tập'**
  String get assignmentsTitleStudent;

  /// No description provided for @assignmentsDescriptionStudent.
  ///
  /// In vi, this message translates to:
  /// **'Bài gia sư giao cho bạn: hạn nộp, bài làm và điểm.'**
  String get assignmentsDescriptionStudent;

  /// No description provided for @assignmentsTitleTutor.
  ///
  /// In vi, this message translates to:
  /// **'Bài tập đã giao'**
  String get assignmentsTitleTutor;

  /// No description provided for @assignmentsDescriptionTutor.
  ///
  /// In vi, this message translates to:
  /// **'Theo dõi bài nộp của học viên và chấm điểm cuối.'**
  String get assignmentsDescriptionTutor;

  /// No description provided for @assignmentsLoading.
  ///
  /// In vi, this message translates to:
  /// **'Đang tải bài tập…'**
  String get assignmentsLoading;

  /// No description provided for @assignmentsErrorTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa tải được danh sách bài tập'**
  String get assignmentsErrorTitle;

  /// No description provided for @assignmentsFilterLabel.
  ///
  /// In vi, this message translates to:
  /// **'Lọc theo trạng thái'**
  String get assignmentsFilterLabel;

  /// No description provided for @assignmentsFilterAll.
  ///
  /// In vi, this message translates to:
  /// **'Tất cả'**
  String get assignmentsFilterAll;

  /// No description provided for @assignmentsFilterOpen.
  ///
  /// In vi, this message translates to:
  /// **'Chưa nộp'**
  String get assignmentsFilterOpen;

  /// No description provided for @assignmentsFilterSubmitted.
  ///
  /// In vi, this message translates to:
  /// **'Chờ chấm'**
  String get assignmentsFilterSubmitted;

  /// No description provided for @assignmentsFilterGraded.
  ///
  /// In vi, this message translates to:
  /// **'Đã chấm'**
  String get assignmentsFilterGraded;

  /// No description provided for @assignmentsStatusOpen.
  ///
  /// In vi, this message translates to:
  /// **'Chưa nộp'**
  String get assignmentsStatusOpen;

  /// No description provided for @assignmentsStatusSubmitted.
  ///
  /// In vi, this message translates to:
  /// **'Đã nộp · chờ chấm'**
  String get assignmentsStatusSubmitted;

  /// No description provided for @assignmentsStatusGraded.
  ///
  /// In vi, this message translates to:
  /// **'Đã chấm'**
  String get assignmentsStatusGraded;

  /// No description provided for @assignmentsStatusOverdue.
  ///
  /// In vi, this message translates to:
  /// **'Quá hạn'**
  String get assignmentsStatusOverdue;

  /// No description provided for @assignmentsDue.
  ///
  /// In vi, this message translates to:
  /// **'Hạn {date}'**
  String assignmentsDue(String date);

  /// No description provided for @assignmentsSubjectWith.
  ///
  /// In vi, this message translates to:
  /// **'{subject} · {name}'**
  String assignmentsSubjectWith(String subject, String name);

  /// No description provided for @assignmentsScoreValue.
  ///
  /// In vi, this message translates to:
  /// **'{score}/{max}'**
  String assignmentsScoreValue(String score, String max);

  /// No description provided for @assignmentsScoreFinalLabel.
  ///
  /// In vi, this message translates to:
  /// **'Điểm'**
  String get assignmentsScoreFinalLabel;

  /// No description provided for @assignmentsScoreAiLabel.
  ///
  /// In vi, this message translates to:
  /// **'AI gợi ý'**
  String get assignmentsScoreAiLabel;

  /// No description provided for @assignmentsSubmittedOn.
  ///
  /// In vi, this message translates to:
  /// **'Nộp {date}'**
  String assignmentsSubmittedOn(String date);

  /// No description provided for @assignmentsEmptyStudentAllTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có bài tập nào'**
  String get assignmentsEmptyStudentAllTitle;

  /// No description provided for @assignmentsEmptyStudentAllBody.
  ///
  /// In vi, this message translates to:
  /// **'Khi gia sư giao bài sau buổi học, bài sẽ hiện ở đây kèm hạn nộp.'**
  String get assignmentsEmptyStudentAllBody;

  /// No description provided for @assignmentsEmptyStudentOpenTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không còn bài nào cần nộp'**
  String get assignmentsEmptyStudentOpenTitle;

  /// No description provided for @assignmentsEmptyStudentOpenBody.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã nộp hết các bài được giao.'**
  String get assignmentsEmptyStudentOpenBody;

  /// No description provided for @assignmentsEmptyStudentSubmittedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không có bài nào đang chờ chấm'**
  String get assignmentsEmptyStudentSubmittedTitle;

  /// No description provided for @assignmentsEmptyStudentSubmittedBody.
  ///
  /// In vi, this message translates to:
  /// **'Bài bạn nộp sẽ nằm ở đây tới khi gia sư chấm xong.'**
  String get assignmentsEmptyStudentSubmittedBody;

  /// No description provided for @assignmentsEmptyStudentGradedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có bài nào được chấm'**
  String get assignmentsEmptyStudentGradedTitle;

  /// No description provided for @assignmentsEmptyStudentGradedBody.
  ///
  /// In vi, this message translates to:
  /// **'Điểm và nhận xét sẽ hiện ở đây.'**
  String get assignmentsEmptyStudentGradedBody;

  /// No description provided for @assignmentsEmptyTutorAllTitle.
  ///
  /// In vi, this message translates to:
  /// **'Bạn chưa giao bài tập nào'**
  String get assignmentsEmptyTutorAllTitle;

  /// No description provided for @assignmentsEmptyTutorAllBody.
  ///
  /// In vi, this message translates to:
  /// **'Mở một lịch dạy rồi bấm \"Giao bài tập\" để gửi đề cho học viên.'**
  String get assignmentsEmptyTutorAllBody;

  /// No description provided for @assignmentsEmptyTutorOpenTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không có bài nào đang chờ nộp'**
  String get assignmentsEmptyTutorOpenTitle;

  /// No description provided for @assignmentsEmptyTutorOpenBody.
  ///
  /// In vi, this message translates to:
  /// **'Học viên đã nộp hết các bài.'**
  String get assignmentsEmptyTutorOpenBody;

  /// No description provided for @assignmentsEmptyTutorSubmittedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không có bài nào cần chấm'**
  String get assignmentsEmptyTutorSubmittedTitle;

  /// No description provided for @assignmentsEmptyTutorSubmittedBody.
  ///
  /// In vi, this message translates to:
  /// **'Khi học viên nộp bài, bài sẽ hiện ở đây.'**
  String get assignmentsEmptyTutorSubmittedBody;

  /// No description provided for @assignmentsEmptyTutorGradedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa chấm bài nào'**
  String get assignmentsEmptyTutorGradedTitle;

  /// No description provided for @assignmentsEmptyTutorGradedBody.
  ///
  /// In vi, this message translates to:
  /// **'Bài đã chốt điểm cuối sẽ nằm ở đây.'**
  String get assignmentsEmptyTutorGradedBody;

  /// No description provided for @assignmentsToTeaching.
  ///
  /// In vi, this message translates to:
  /// **'Mở lịch dạy'**
  String get assignmentsToTeaching;

  /// No description provided for @assignmentsDetailTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chi tiết bài tập'**
  String get assignmentsDetailTitle;

  /// No description provided for @assignmentsDetailLoading.
  ///
  /// In vi, this message translates to:
  /// **'Đang tải bài tập…'**
  String get assignmentsDetailLoading;

  /// No description provided for @assignmentsNotFound.
  ///
  /// In vi, this message translates to:
  /// **'Không tìm thấy bài tập'**
  String get assignmentsNotFound;

  /// No description provided for @assignmentsBackToList.
  ///
  /// In vi, this message translates to:
  /// **'Về danh sách bài tập'**
  String get assignmentsBackToList;

  /// No description provided for @assignmentsWithTutor.
  ///
  /// In vi, this message translates to:
  /// **'{subject} · gia sư {name}'**
  String assignmentsWithTutor(String subject, String name);

  /// No description provided for @assignmentsWithStudent.
  ///
  /// In vi, this message translates to:
  /// **'{subject} · học viên {name}'**
  String assignmentsWithStudent(String subject, String name);

  /// No description provided for @assignmentsOpenBooking.
  ///
  /// In vi, this message translates to:
  /// **'Xem lịch học'**
  String get assignmentsOpenBooking;

  /// No description provided for @assignmentsInstructionsTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đề bài'**
  String get assignmentsInstructionsTitle;

  /// No description provided for @assignmentsAssignedOn.
  ///
  /// In vi, this message translates to:
  /// **'Giao lúc {date}'**
  String assignmentsAssignedOn(String date);

  /// No description provided for @assignmentsDueTitle.
  ///
  /// In vi, this message translates to:
  /// **'Hạn nộp'**
  String get assignmentsDueTitle;

  /// No description provided for @assignmentsDueLeft.
  ///
  /// In vi, this message translates to:
  /// **'Còn {time}'**
  String assignmentsDueLeft(String time);

  /// No description provided for @assignmentsTimeLeftDays.
  ///
  /// In vi, this message translates to:
  /// **'{d} ngày {h} giờ'**
  String assignmentsTimeLeftDays(String d, String h);

  /// No description provided for @assignmentsTimeLeftHours.
  ///
  /// In vi, this message translates to:
  /// **'{h} giờ {m} phút'**
  String assignmentsTimeLeftHours(String h, String m);

  /// No description provided for @assignmentsTimeLeftMinutes.
  ///
  /// In vi, this message translates to:
  /// **'{m} phút'**
  String assignmentsTimeLeftMinutes(String m);

  /// No description provided for @assignmentsOverdueStudent.
  ///
  /// In vi, this message translates to:
  /// **'Đã quá hạn nộp. Bạn không nộp hay sửa bài được nữa.'**
  String get assignmentsOverdueStudent;

  /// No description provided for @assignmentsOverdueTutor.
  ///
  /// In vi, this message translates to:
  /// **'Đã quá hạn nộp.'**
  String get assignmentsOverdueTutor;

  /// No description provided for @assignmentsOverdueSubmittedTutor.
  ///
  /// In vi, this message translates to:
  /// **'Đã quá hạn. Bạn vẫn chấm được bài đã nộp.'**
  String get assignmentsOverdueSubmittedTutor;

  /// No description provided for @assignmentsSubmissionTitle.
  ///
  /// In vi, this message translates to:
  /// **'Bài làm'**
  String get assignmentsSubmissionTitle;

  /// No description provided for @assignmentsSubmittedAt.
  ///
  /// In vi, this message translates to:
  /// **'Nộp lúc {date}'**
  String assignmentsSubmittedAt(String date);

  /// No description provided for @assignmentsNoSubmissionTutor.
  ///
  /// In vi, this message translates to:
  /// **'Học viên chưa nộp bài.'**
  String get assignmentsNoSubmissionTutor;

  /// No description provided for @assignmentsNoSubmissionStudentLate.
  ///
  /// In vi, this message translates to:
  /// **'Bạn chưa nộp bài này.'**
  String get assignmentsNoSubmissionStudentLate;

  /// No description provided for @assignmentsScoreTitle.
  ///
  /// In vi, this message translates to:
  /// **'Điểm cuối'**
  String get assignmentsScoreTitle;

  /// No description provided for @assignmentsScorePendingStudent.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư chưa chấm điểm cuối.'**
  String get assignmentsScorePendingStudent;

  /// No description provided for @assignmentsScorePendingTutor.
  ///
  /// In vi, this message translates to:
  /// **'Bạn chưa chốt điểm cuối.'**
  String get assignmentsScorePendingTutor;

  /// No description provided for @assignmentsGradedAt.
  ///
  /// In vi, this message translates to:
  /// **'Chấm lúc {date}'**
  String assignmentsGradedAt(String date);

  /// No description provided for @assignmentsTutorFeedback.
  ///
  /// In vi, this message translates to:
  /// **'Nhận xét của gia sư'**
  String get assignmentsTutorFeedback;

  /// No description provided for @assignmentsSubmitLabel.
  ///
  /// In vi, this message translates to:
  /// **'Bài làm của bạn'**
  String get assignmentsSubmitLabel;

  /// No description provided for @assignmentsSubmitPlaceholder.
  ///
  /// In vi, this message translates to:
  /// **'Trình bày lời giải, các bước làm và đáp án…'**
  String get assignmentsSubmitPlaceholder;

  /// No description provided for @assignmentsSubmitCounter.
  ///
  /// In vi, this message translates to:
  /// **'{count}/{max} ký tự'**
  String assignmentsSubmitCounter(String count, String max);

  /// No description provided for @assignmentsSubmitButton.
  ///
  /// In vi, this message translates to:
  /// **'Nộp bài'**
  String get assignmentsSubmitButton;

  /// No description provided for @assignmentsResubmitButton.
  ///
  /// In vi, this message translates to:
  /// **'Nộp lại'**
  String get assignmentsResubmitButton;

  /// No description provided for @assignmentsSubmitting.
  ///
  /// In vi, this message translates to:
  /// **'Đang nộp…'**
  String get assignmentsSubmitting;

  /// No description provided for @assignmentsResubmitHint.
  ///
  /// In vi, this message translates to:
  /// **'Nộp lại sẽ thay bài cũ và xoá điểm AI sơ bộ trước đó.'**
  String get assignmentsResubmitHint;

  /// No description provided for @assignmentsSubmitRequired.
  ///
  /// In vi, this message translates to:
  /// **'Bạn chưa viết bài làm.'**
  String get assignmentsSubmitRequired;

  /// No description provided for @assignmentsSubmitTooLong.
  ///
  /// In vi, this message translates to:
  /// **'Bài làm tối đa {max} ký tự.'**
  String assignmentsSubmitTooLong(String max);

  /// No description provided for @assignmentsSubmitSuccess.
  ///
  /// In vi, this message translates to:
  /// **'Đã nộp bài. Gia sư sẽ nhận được thông báo.'**
  String get assignmentsSubmitSuccess;

  /// No description provided for @assignmentsSubmitXpHint.
  ///
  /// In vi, this message translates to:
  /// **'Nộp bài giúp bạn nhận thêm điểm kinh nghiệm.'**
  String get assignmentsSubmitXpHint;

  /// No description provided for @assignmentsAiTitle.
  ///
  /// In vi, this message translates to:
  /// **'AI chấm sơ bộ'**
  String get assignmentsAiTitle;

  /// No description provided for @assignmentsAiReferenceOnly.
  ///
  /// In vi, this message translates to:
  /// **'Chỉ tham khảo'**
  String get assignmentsAiReferenceOnly;

  /// No description provided for @assignmentsAiDisclaimer.
  ///
  /// In vi, this message translates to:
  /// **'Điểm do AI chấm chỉ để tham khảo. Điểm chính thức là điểm cuối của gia sư.'**
  String get assignmentsAiDisclaimer;

  /// No description provided for @assignmentsAiIntro.
  ///
  /// In vi, this message translates to:
  /// **'AI đọc đề và bài làm rồi gợi ý điểm cùng nhận xét ngắn.'**
  String get assignmentsAiIntro;

  /// No description provided for @assignmentsAiNotSubmitted.
  ///
  /// In vi, this message translates to:
  /// **'Cần có bài nộp trước khi AI chấm sơ bộ.'**
  String get assignmentsAiNotSubmitted;

  /// No description provided for @assignmentsAiRun.
  ///
  /// In vi, this message translates to:
  /// **'AI chấm sơ bộ'**
  String get assignmentsAiRun;

  /// No description provided for @assignmentsAiRerun.
  ///
  /// In vi, this message translates to:
  /// **'Chấm lại bằng AI'**
  String get assignmentsAiRerun;

  /// No description provided for @assignmentsAiRunning.
  ///
  /// In vi, this message translates to:
  /// **'AI đang chấm…'**
  String get assignmentsAiRunning;

  /// No description provided for @assignmentsAiRunningHint.
  ///
  /// In vi, this message translates to:
  /// **'Có thể mất khoảng một phút trên máy chạy mô hình.'**
  String get assignmentsAiRunningHint;

  /// No description provided for @assignmentsAiScoreLabel.
  ///
  /// In vi, this message translates to:
  /// **'AI gợi ý'**
  String get assignmentsAiScoreLabel;

  /// No description provided for @assignmentsAiFeedback.
  ///
  /// In vi, this message translates to:
  /// **'Nhận xét của AI'**
  String get assignmentsAiFeedback;

  /// No description provided for @assignmentsAiGradedAt.
  ///
  /// In vi, this message translates to:
  /// **'AI chấm lúc {date}'**
  String assignmentsAiGradedAt(String date);

  /// No description provided for @assignmentsAiOfflineTitle.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng AI đang ngoại tuyến'**
  String get assignmentsAiOfflineTitle;

  /// No description provided for @assignmentsAiOfflineBody.
  ///
  /// In vi, this message translates to:
  /// **'Máy chạy mô hình chưa bật nên chưa chấm sơ bộ được. Nộp bài và chấm điểm cuối vẫn dùng bình thường.'**
  String get assignmentsAiOfflineBody;

  /// No description provided for @assignmentsAiDisabledBody.
  ///
  /// In vi, this message translates to:
  /// **'AI đang tắt trên máy chủ này. Nộp bài và chấm điểm cuối vẫn dùng bình thường.'**
  String get assignmentsAiDisabledBody;

  /// No description provided for @assignmentsAiQuotaBody.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã dùng hết lượt AI hôm nay, lượt mới lúc 00:00.'**
  String get assignmentsAiQuotaBody;

  /// No description provided for @assignmentsAiInvalidOutput.
  ///
  /// In vi, this message translates to:
  /// **'AI trả kết quả chưa đúng định dạng. Bạn thử chấm lại nhé.'**
  String get assignmentsAiInvalidOutput;

  /// No description provided for @assignmentsAiSuccess.
  ///
  /// In vi, this message translates to:
  /// **'AI đã chấm sơ bộ. Điểm này chỉ để tham khảo.'**
  String get assignmentsAiSuccess;

  /// No description provided for @assignmentsGradeTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chấm điểm cuối'**
  String get assignmentsGradeTitle;

  /// No description provided for @assignmentsGradeDescription.
  ///
  /// In vi, this message translates to:
  /// **'Điểm từ 0 đến {max}, bước 0,5. Sau khi chốt, học viên không nộp lại được nữa.'**
  String assignmentsGradeDescription(String max);

  /// No description provided for @assignmentsGradeScore.
  ///
  /// In vi, this message translates to:
  /// **'Điểm'**
  String get assignmentsGradeScore;

  /// No description provided for @assignmentsGradeScoreHint.
  ///
  /// In vi, this message translates to:
  /// **'Ví dụ 8 hoặc 8,5'**
  String get assignmentsGradeScoreHint;

  /// No description provided for @assignmentsGradeUseAi.
  ///
  /// In vi, this message translates to:
  /// **'Dùng điểm AI gợi ý ({score})'**
  String assignmentsGradeUseAi(String score);

  /// No description provided for @assignmentsGradeFeedback.
  ///
  /// In vi, this message translates to:
  /// **'Nhận xét (không bắt buộc)'**
  String get assignmentsGradeFeedback;

  /// No description provided for @assignmentsGradeFeedbackHint.
  ///
  /// In vi, this message translates to:
  /// **'Điểm mạnh, chỗ cần sửa, gợi ý luyện thêm…'**
  String get assignmentsGradeFeedbackHint;

  /// No description provided for @assignmentsGradeSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Chốt điểm'**
  String get assignmentsGradeSubmit;

  /// No description provided for @assignmentsGradeSubmitting.
  ///
  /// In vi, this message translates to:
  /// **'Đang lưu…'**
  String get assignmentsGradeSubmitting;

  /// No description provided for @assignmentsGradeScoreRequired.
  ///
  /// In vi, this message translates to:
  /// **'Nhập điểm.'**
  String get assignmentsGradeScoreRequired;

  /// No description provided for @assignmentsGradeScoreInvalid.
  ///
  /// In vi, this message translates to:
  /// **'Điểm phải từ 0 đến {max}, bước 0,5.'**
  String assignmentsGradeScoreInvalid(String max);

  /// No description provided for @assignmentsGradeFeedbackTooLong.
  ///
  /// In vi, this message translates to:
  /// **'Nhận xét tối đa {max} ký tự.'**
  String assignmentsGradeFeedbackTooLong(String max);

  /// No description provided for @assignmentsGradeSuccess.
  ///
  /// In vi, this message translates to:
  /// **'Đã chốt điểm và gửi nhận xét cho học viên.'**
  String get assignmentsGradeSuccess;

  /// No description provided for @assignmentsGradeNeedSubmission.
  ///
  /// In vi, this message translates to:
  /// **'Chấm được khi học viên đã nộp bài.'**
  String get assignmentsGradeNeedSubmission;

  /// No description provided for @assignmentsCreateOpen.
  ///
  /// In vi, this message translates to:
  /// **'Giao bài tập'**
  String get assignmentsCreateOpen;

  /// No description provided for @assignmentsCreateTitle.
  ///
  /// In vi, this message translates to:
  /// **'Giao bài tập'**
  String get assignmentsCreateTitle;

  /// No description provided for @assignmentsCreateDescription.
  ///
  /// In vi, this message translates to:
  /// **'Bài giao cho {name}, môn {subject}. Thang điểm 10.'**
  String assignmentsCreateDescription(String name, String subject);

  /// No description provided for @assignmentsCreateFieldTitle.
  ///
  /// In vi, this message translates to:
  /// **'Tên bài'**
  String get assignmentsCreateFieldTitle;

  /// No description provided for @assignmentsCreateFieldTitleHint.
  ///
  /// In vi, this message translates to:
  /// **'Ví dụ: Luyện tập phương trình bậc hai'**
  String get assignmentsCreateFieldTitleHint;

  /// No description provided for @assignmentsCreateInstructions.
  ///
  /// In vi, this message translates to:
  /// **'Đề bài và yêu cầu'**
  String get assignmentsCreateInstructions;

  /// No description provided for @assignmentsCreateInstructionsHint.
  ///
  /// In vi, this message translates to:
  /// **'Nêu rõ câu hỏi, yêu cầu trình bày, tài liệu cần dùng…'**
  String get assignmentsCreateInstructionsHint;

  /// No description provided for @assignmentsCreateDueDate.
  ///
  /// In vi, this message translates to:
  /// **'Ngày hạn nộp'**
  String get assignmentsCreateDueDate;

  /// No description provided for @assignmentsCreateDueTime.
  ///
  /// In vi, this message translates to:
  /// **'Giờ'**
  String get assignmentsCreateDueTime;

  /// No description provided for @assignmentsCreateDueHint.
  ///
  /// In vi, this message translates to:
  /// **'Theo giờ Việt Nam.'**
  String get assignmentsCreateDueHint;

  /// No description provided for @assignmentsCreatePickDate.
  ///
  /// In vi, this message translates to:
  /// **'Chọn ngày'**
  String get assignmentsCreatePickDate;

  /// No description provided for @assignmentsCreatePickTime.
  ///
  /// In vi, this message translates to:
  /// **'Chọn giờ'**
  String get assignmentsCreatePickTime;

  /// No description provided for @assignmentsCreateSubmit.
  ///
  /// In vi, this message translates to:
  /// **'Giao bài'**
  String get assignmentsCreateSubmit;

  /// No description provided for @assignmentsCreateSubmitting.
  ///
  /// In vi, this message translates to:
  /// **'Đang giao…'**
  String get assignmentsCreateSubmitting;

  /// No description provided for @assignmentsCreateTitleRequired.
  ///
  /// In vi, this message translates to:
  /// **'Nhập tên bài.'**
  String get assignmentsCreateTitleRequired;

  /// No description provided for @assignmentsCreateTitleTooLong.
  ///
  /// In vi, this message translates to:
  /// **'Tên bài tối đa {max} ký tự.'**
  String assignmentsCreateTitleTooLong(String max);

  /// No description provided for @assignmentsCreateInstructionsRequired.
  ///
  /// In vi, this message translates to:
  /// **'Nhập đề bài.'**
  String get assignmentsCreateInstructionsRequired;

  /// No description provided for @assignmentsCreateInstructionsTooLong.
  ///
  /// In vi, this message translates to:
  /// **'Đề bài tối đa {max} ký tự.'**
  String assignmentsCreateInstructionsTooLong(String max);

  /// No description provided for @assignmentsCreateDueRequired.
  ///
  /// In vi, this message translates to:
  /// **'Chọn ngày và giờ hạn nộp.'**
  String get assignmentsCreateDueRequired;

  /// No description provided for @assignmentsCreateDuePast.
  ///
  /// In vi, this message translates to:
  /// **'Hạn nộp phải ở tương lai.'**
  String get assignmentsCreateDuePast;

  /// No description provided for @assignmentsCreateSuccess.
  ///
  /// In vi, this message translates to:
  /// **'Đã giao bài tập. Học viên sẽ nhận được thông báo.'**
  String get assignmentsCreateSuccess;

  /// No description provided for @assignmentsCardTitle.
  ///
  /// In vi, this message translates to:
  /// **'Bài tập'**
  String get assignmentsCardTitle;

  /// No description provided for @assignmentsCardTutorHint.
  ///
  /// In vi, this message translates to:
  /// **'Giao bài sau buổi học để học viên luyện thêm. AI có thể chấm sơ bộ giúp bạn.'**
  String get assignmentsCardTutorHint;

  /// No description provided for @assignmentsCardTutorInactive.
  ///
  /// In vi, this message translates to:
  /// **'Chỉ giao được bài cho lịch đang chờ xác nhận, đã xác nhận hoặc đã hoàn thành.'**
  String get assignmentsCardTutorInactive;

  /// No description provided for @assignmentsCardStudentHint.
  ///
  /// In vi, this message translates to:
  /// **'Bài gia sư giao sẽ có trong mục Bài tập.'**
  String get assignmentsCardStudentHint;

  /// No description provided for @assignmentsCardViewAll.
  ///
  /// In vi, this message translates to:
  /// **'Xem bài tập'**
  String get assignmentsCardViewAll;

  /// No description provided for @assignmentsCardViewAllTutor.
  ///
  /// In vi, this message translates to:
  /// **'Xem bài đã giao'**
  String get assignmentsCardViewAllTutor;

  /// No description provided for @classroomAiOpen.
  ///
  /// In vi, this message translates to:
  /// **'Mở trợ giảng của buổi này'**
  String get classroomAiOpen;

  /// No description provided for @classroomAiTitle.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng · Buổi này'**
  String get classroomAiTitle;

  /// No description provided for @classroomAiClose.
  ///
  /// In vi, this message translates to:
  /// **'Đóng trợ giảng'**
  String get classroomAiClose;

  /// No description provided for @classroomAiPrivate.
  ///
  /// In vi, this message translates to:
  /// **'Chỉ bạn thấy. Câu hỏi không chia sẻ cho người cùng lớp.'**
  String get classroomAiPrivate;

  /// No description provided for @classroomAiEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi nhanh về bài đang học'**
  String get classroomAiEmptyTitle;

  /// No description provided for @classroomAiEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng dùng tài liệu của buổi này để trả lời và ghi nguồn.'**
  String get classroomAiEmptyBody;

  /// No description provided for @classroomAiDocsLabel.
  ///
  /// In vi, this message translates to:
  /// **'Chỉ dùng các tài liệu này (không chọn = tất cả)'**
  String get classroomAiDocsLabel;

  /// No description provided for @classroomAiDocsManage.
  ///
  /// In vi, this message translates to:
  /// **'Tài liệu của buổi'**
  String get classroomAiDocsManage;

  /// No description provided for @aiViewerFallbackTitle.
  ///
  /// In vi, this message translates to:
  /// **'Tài liệu'**
  String get aiViewerFallbackTitle;

  /// No description provided for @aiViewerOpen.
  ///
  /// In vi, this message translates to:
  /// **'Xem tài liệu'**
  String get aiViewerOpen;

  /// No description provided for @aiViewerSearchHint.
  ///
  /// In vi, this message translates to:
  /// **'Tìm trong tài liệu'**
  String get aiViewerSearchHint;

  /// No description provided for @aiViewerSearchClear.
  ///
  /// In vi, this message translates to:
  /// **'Xoá từ khoá'**
  String get aiViewerSearchClear;

  /// No description provided for @aiViewerSearchNone.
  ///
  /// In vi, this message translates to:
  /// **'Không có kết quả'**
  String get aiViewerSearchNone;

  /// No description provided for @aiViewerSearchCount.
  ///
  /// In vi, this message translates to:
  /// **'{current}/{total}'**
  String aiViewerSearchCount(String current, String total);

  /// No description provided for @aiViewerPrev.
  ///
  /// In vi, this message translates to:
  /// **'Kết quả trước'**
  String get aiViewerPrev;

  /// No description provided for @aiViewerNext.
  ///
  /// In vi, this message translates to:
  /// **'Kết quả sau'**
  String get aiViewerNext;

  /// No description provided for @aiViewerCited.
  ///
  /// In vi, this message translates to:
  /// **'Đoạn được trích dẫn'**
  String get aiViewerCited;

  /// No description provided for @aiViewerPartialNote.
  ///
  /// In vi, this message translates to:
  /// **'Ứng dụng chưa mở trọn tệp {kind}. Bạn đang xem các đoạn đã được trích dẫn trong câu trả lời.'**
  String aiViewerPartialNote(String kind);

  /// No description provided for @aiViewerProcessingTitle.
  ///
  /// In vi, this message translates to:
  /// **'Tài liệu đang được xử lý'**
  String get aiViewerProcessingTitle;

  /// No description provided for @aiViewerProcessingBody.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng đang đọc và chia đoạn. Màn hình tự cập nhật khi xong.'**
  String get aiViewerProcessingBody;

  /// No description provided for @aiViewerFailedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không đọc được tài liệu'**
  String get aiViewerFailedTitle;

  /// No description provided for @aiViewerEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có đoạn nào để hiển thị'**
  String get aiViewerEmptyTitle;

  /// No description provided for @aiViewerEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi trợ giảng về tài liệu này. Khi câu trả lời trích dẫn [n], đoạn đó sẽ hiện ở đây.'**
  String get aiViewerEmptyBody;

  /// No description provided for @aiViewerFocusMissing.
  ///
  /// In vi, this message translates to:
  /// **'Không mở được đoạn được trích dẫn. Có thể tài liệu đã đổi hoặc bị xoá.'**
  String get aiViewerFocusMissing;

  /// No description provided for @aiViewerKindPdf.
  ///
  /// In vi, this message translates to:
  /// **'PDF'**
  String get aiViewerKindPdf;

  /// No description provided for @aiViewerKindDocx.
  ///
  /// In vi, this message translates to:
  /// **'DOCX'**
  String get aiViewerKindDocx;

  /// No description provided for @aiViewerKindNote.
  ///
  /// In vi, this message translates to:
  /// **'ghi chú'**
  String get aiViewerKindNote;

  /// No description provided for @blogTitle.
  ///
  /// In vi, this message translates to:
  /// **'Blog'**
  String get blogTitle;

  /// No description provided for @blogDescription.
  ///
  /// In vi, this message translates to:
  /// **'Mẹo học, cách chọn gia sư và dùng trợ giảng AI.'**
  String get blogDescription;

  /// No description provided for @blogSearchHint.
  ///
  /// In vi, this message translates to:
  /// **'Tìm theo tiêu đề hoặc tóm tắt'**
  String get blogSearchHint;

  /// No description provided for @blogSearchClear.
  ///
  /// In vi, this message translates to:
  /// **'Xoá từ khoá'**
  String get blogSearchClear;

  /// No description provided for @blogTagsLabel.
  ///
  /// In vi, this message translates to:
  /// **'Lọc theo chủ đề'**
  String get blogTagsLabel;

  /// No description provided for @blogTagAll.
  ///
  /// In vi, this message translates to:
  /// **'Tất cả'**
  String get blogTagAll;

  /// No description provided for @blogLoading.
  ///
  /// In vi, this message translates to:
  /// **'Đang tải bài viết…'**
  String get blogLoading;

  /// No description provided for @blogEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có bài viết nào'**
  String get blogEmptyTitle;

  /// No description provided for @blogEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Các bài viết mới sẽ xuất hiện ở đây. Bạn quay lại sau nhé.'**
  String get blogEmptyBody;

  /// No description provided for @blogNoMatchTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không có bài khớp tìm kiếm'**
  String get blogNoMatchTitle;

  /// No description provided for @blogNoMatchBody.
  ///
  /// In vi, this message translates to:
  /// **'Thử từ khoá khác hoặc bỏ lọc chủ đề.'**
  String get blogNoMatchBody;

  /// No description provided for @blogClearFilters.
  ///
  /// In vi, this message translates to:
  /// **'Xem tất cả bài viết'**
  String get blogClearFilters;

  /// No description provided for @blogByline.
  ///
  /// In vi, this message translates to:
  /// **'{author} · {date}'**
  String blogByline(String author, String date);

  /// No description provided for @blogPostTitle.
  ///
  /// In vi, this message translates to:
  /// **'Bài viết'**
  String get blogPostTitle;

  /// No description provided for @blogPostLoading.
  ///
  /// In vi, this message translates to:
  /// **'Đang tải bài viết…'**
  String get blogPostLoading;

  /// No description provided for @blogPostNotFoundTitle.
  ///
  /// In vi, this message translates to:
  /// **'Bài viết này không còn hoặc chưa được đăng'**
  String get blogPostNotFoundTitle;

  /// No description provided for @blogPostNotFoundBody.
  ///
  /// In vi, this message translates to:
  /// **'Có thể đường dẫn bị sai, hoặc bài đã được gỡ. Bạn xem các bài khác trong blog nhé.'**
  String get blogPostNotFoundBody;

  /// No description provided for @blogBackToList.
  ///
  /// In vi, this message translates to:
  /// **'Tất cả bài viết'**
  String get blogBackToList;

  /// No description provided for @blogTagsOfPost.
  ///
  /// In vi, this message translates to:
  /// **'Chủ đề'**
  String get blogTagsOfPost;

  /// No description provided for @blogImageBlocked.
  ///
  /// In vi, this message translates to:
  /// **'Ảnh không hiển thị vì không dùng địa chỉ https.'**
  String get blogImageBlocked;

  /// No description provided for @blogImageFailed.
  ///
  /// In vi, this message translates to:
  /// **'Chưa tải được ảnh.'**
  String get blogImageFailed;

  /// No description provided for @blogEntryTitle.
  ///
  /// In vi, this message translates to:
  /// **'Blog'**
  String get blogEntryTitle;

  /// No description provided for @blogEntrySubtitle.
  ///
  /// In vi, this message translates to:
  /// **'Mẹo học và cách chọn gia sư'**
  String get blogEntrySubtitle;

  /// No description provided for @blogLoadMoreRetry.
  ///
  /// In vi, this message translates to:
  /// **'Thử tải thêm'**
  String get blogLoadMoreRetry;

  /// No description provided for @gamificationKindQuizBattlePlayed.
  ///
  /// In vi, this message translates to:
  /// **'Chơi một trận đấu trí'**
  String get gamificationKindQuizBattlePlayed;

  /// No description provided for @gamificationKindQuizBattleWon.
  ///
  /// In vi, this message translates to:
  /// **'Thắng một trận đấu trí'**
  String get gamificationKindQuizBattleWon;

  /// No description provided for @battleTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đấu trí'**
  String get battleTitle;

  /// No description provided for @battleEntryTooltip.
  ///
  /// In vi, this message translates to:
  /// **'Đấu trí 1–1'**
  String get battleEntryTooltip;

  /// No description provided for @battleTabPlay.
  ///
  /// In vi, this message translates to:
  /// **'Chơi'**
  String get battleTabPlay;

  /// No description provided for @battleTabHistory.
  ///
  /// In vi, this message translates to:
  /// **'Lịch sử'**
  String get battleTabHistory;

  /// No description provided for @battleTabLeaderboard.
  ///
  /// In vi, this message translates to:
  /// **'Xếp hạng'**
  String get battleTabLeaderboard;

  /// No description provided for @battleIntro.
  ///
  /// In vi, this message translates to:
  /// **'Đấu 5 câu trắc nghiệm với một học viên khác, mỗi câu 20 giây. Đúng và nhanh thì điểm cao hơn.'**
  String get battleIntro;

  /// No description provided for @battleSubjectLabel.
  ///
  /// In vi, this message translates to:
  /// **'Chọn môn'**
  String get battleSubjectLabel;

  /// No description provided for @battleAnySubject.
  ///
  /// In vi, this message translates to:
  /// **'Mọi môn'**
  String get battleAnySubject;

  /// No description provided for @battleSubjectsError.
  ///
  /// In vi, this message translates to:
  /// **'Chưa tải được danh sách môn. Bạn vẫn đấu được ở mọi môn.'**
  String get battleSubjectsError;

  /// No description provided for @battleQuick.
  ///
  /// In vi, this message translates to:
  /// **'Ghép nhanh'**
  String get battleQuick;

  /// No description provided for @battleCreate.
  ///
  /// In vi, this message translates to:
  /// **'Tạo phòng riêng'**
  String get battleCreate;

  /// No description provided for @battleJoinTitle.
  ///
  /// In vi, this message translates to:
  /// **'Vào bằng mã'**
  String get battleJoinTitle;

  /// No description provided for @battleCodeLabel.
  ///
  /// In vi, this message translates to:
  /// **'Mã phòng'**
  String get battleCodeLabel;

  /// No description provided for @battleCodeHint.
  ///
  /// In vi, this message translates to:
  /// **'6 ký tự'**
  String get battleCodeHint;

  /// No description provided for @battleCodeInvalid.
  ///
  /// In vi, this message translates to:
  /// **'Mã phòng gồm 6 ký tự.'**
  String get battleCodeInvalid;

  /// No description provided for @battleJoin.
  ///
  /// In vi, this message translates to:
  /// **'Vào phòng'**
  String get battleJoin;

  /// No description provided for @battleHistoryEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có trận nào'**
  String get battleHistoryEmptyTitle;

  /// No description provided for @battleHistoryEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Ghép nhanh hoặc tạo phòng để đấu trận đầu tiên.'**
  String get battleHistoryEmptyBody;

  /// No description provided for @battleHistoryVs.
  ///
  /// In vi, this message translates to:
  /// **'Gặp {name}'**
  String battleHistoryVs(String name);

  /// No description provided for @battleHistoryNoOpponent.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có đối thủ'**
  String get battleHistoryNoOpponent;

  /// No description provided for @battleHistoryScore.
  ///
  /// In vi, this message translates to:
  /// **'{mine} – {theirs}'**
  String battleHistoryScore(String mine, String theirs);

  /// No description provided for @battleHistoryRejoin.
  ///
  /// In vi, this message translates to:
  /// **'Vào lại'**
  String get battleHistoryRejoin;

  /// No description provided for @battleStatusWaiting.
  ///
  /// In vi, this message translates to:
  /// **'Đang chờ đối thủ'**
  String get battleStatusWaiting;

  /// No description provided for @battleStatusInProgress.
  ///
  /// In vi, this message translates to:
  /// **'Đang đấu'**
  String get battleStatusInProgress;

  /// No description provided for @battleStatusExpired.
  ///
  /// In vi, this message translates to:
  /// **'Hết hạn'**
  String get battleStatusExpired;

  /// No description provided for @battleStatusAbandoned.
  ///
  /// In vi, this message translates to:
  /// **'Bỏ dở'**
  String get battleStatusAbandoned;

  /// No description provided for @battleOutcomeWin.
  ///
  /// In vi, this message translates to:
  /// **'Thắng'**
  String get battleOutcomeWin;

  /// No description provided for @battleOutcomeLoss.
  ///
  /// In vi, this message translates to:
  /// **'Thua'**
  String get battleOutcomeLoss;

  /// No description provided for @battleOutcomeDraw.
  ///
  /// In vi, this message translates to:
  /// **'Hoà'**
  String get battleOutcomeDraw;

  /// No description provided for @battlePeriodWeek.
  ///
  /// In vi, this message translates to:
  /// **'Tuần này'**
  String get battlePeriodWeek;

  /// No description provided for @battlePeriodAll.
  ///
  /// In vi, this message translates to:
  /// **'Tất cả'**
  String get battlePeriodAll;

  /// No description provided for @battleLeaderboardEmptyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có ai trên bảng'**
  String get battleLeaderboardEmptyTitle;

  /// No description provided for @battleLeaderboardEmptyBody.
  ///
  /// In vi, this message translates to:
  /// **'Thắng một trận để có tên trên bảng xếp hạng.'**
  String get battleLeaderboardEmptyBody;

  /// No description provided for @battleLeaderboardRecord.
  ///
  /// In vi, this message translates to:
  /// **'{wins}/{matches} trận thắng'**
  String battleLeaderboardRecord(String wins, String matches);

  /// No description provided for @battleLeaderboardScore.
  ///
  /// In vi, this message translates to:
  /// **'{score} điểm'**
  String battleLeaderboardScore(String score);

  /// No description provided for @battleLeaderboardRowLabel.
  ///
  /// In vi, this message translates to:
  /// **'Hạng {rank}, {name}, {record}, {score}'**
  String battleLeaderboardRowLabel(
    String rank,
    String name,
    String record,
    String score,
  );

  /// No description provided for @battleYou.
  ///
  /// In vi, this message translates to:
  /// **'Bạn'**
  String get battleYou;

  /// No description provided for @battleJoining.
  ///
  /// In vi, this message translates to:
  /// **'Đang vào phòng…'**
  String get battleJoining;

  /// No description provided for @battleJoinFailedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa vào được phòng'**
  String get battleJoinFailedTitle;

  /// No description provided for @battleUnavailableTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không vào được phòng'**
  String get battleUnavailableTitle;

  /// No description provided for @battleUnavailableBody.
  ///
  /// In vi, this message translates to:
  /// **'Phòng không tồn tại, đã hết hạn hoặc bạn không phải người chơi của trận này.'**
  String get battleUnavailableBody;

  /// No description provided for @battleBackToLobby.
  ///
  /// In vi, this message translates to:
  /// **'Về sảnh'**
  String get battleBackToLobby;

  /// No description provided for @battleRoomCode.
  ///
  /// In vi, this message translates to:
  /// **'Mã phòng'**
  String get battleRoomCode;

  /// No description provided for @battleRoomCodeSemantic.
  ///
  /// In vi, this message translates to:
  /// **'Mã phòng: {code}'**
  String battleRoomCodeSemantic(String code);

  /// No description provided for @battleCopyCode.
  ///
  /// In vi, this message translates to:
  /// **'Sao chép mã'**
  String get battleCopyCode;

  /// No description provided for @battleCodeCopied.
  ///
  /// In vi, this message translates to:
  /// **'Đã sao chép mã {code}'**
  String battleCodeCopied(String code);

  /// No description provided for @battleShareHint.
  ///
  /// In vi, this message translates to:
  /// **'Gửi mã này cho bạn bè để cùng đấu.'**
  String get battleShareHint;

  /// No description provided for @battleWaitingOpponent.
  ///
  /// In vi, this message translates to:
  /// **'Đang chờ đối thủ vào phòng…'**
  String get battleWaitingOpponent;

  /// No description provided for @battleWaitingNote.
  ///
  /// In vi, this message translates to:
  /// **'Cần đủ hai người, và cả hai bấm Sẵn sàng.'**
  String get battleWaitingNote;

  /// No description provided for @battleOpponentJoined.
  ///
  /// In vi, this message translates to:
  /// **'{name} đã vào phòng. Bấm Sẵn sàng khi bạn muốn bắt đầu.'**
  String battleOpponentJoined(String name);

  /// No description provided for @battleReadyWaiting.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã sẵn sàng. Chờ {name}…'**
  String battleReadyWaiting(String name);

  /// No description provided for @battleReadyButton.
  ///
  /// In vi, this message translates to:
  /// **'Sẵn sàng'**
  String get battleReadyButton;

  /// No description provided for @battleReadyDone.
  ///
  /// In vi, this message translates to:
  /// **'Đã sẵn sàng'**
  String get battleReadyDone;

  /// No description provided for @battleReadyLabel.
  ///
  /// In vi, this message translates to:
  /// **'Sẵn sàng'**
  String get battleReadyLabel;

  /// No description provided for @battleNotReadyLabel.
  ///
  /// In vi, this message translates to:
  /// **'Chưa sẵn sàng'**
  String get battleNotReadyLabel;

  /// No description provided for @battleStartingIn.
  ///
  /// In vi, this message translates to:
  /// **'Bắt đầu sau'**
  String get battleStartingIn;

  /// No description provided for @battleCountdownGo.
  ///
  /// In vi, this message translates to:
  /// **'Bắt đầu!'**
  String get battleCountdownGo;

  /// No description provided for @battleCountdownSemantic.
  ///
  /// In vi, this message translates to:
  /// **'Bắt đầu sau {seconds} giây'**
  String battleCountdownSemantic(String seconds);

  /// No description provided for @battleNextQuestion.
  ///
  /// In vi, this message translates to:
  /// **'Chờ câu tiếp theo…'**
  String get battleNextQuestion;

  /// No description provided for @battleQuestionOf.
  ///
  /// In vi, this message translates to:
  /// **'Câu {index}/{total}'**
  String battleQuestionOf(String index, String total);

  /// No description provided for @battleTimeLeftSemantic.
  ///
  /// In vi, this message translates to:
  /// **'Còn {seconds} giây'**
  String battleTimeLeftSemantic(String seconds);

  /// No description provided for @battleOptionLabel.
  ///
  /// In vi, this message translates to:
  /// **'Đáp án {letter}: {text}'**
  String battleOptionLabel(String letter, String text);

  /// No description provided for @battleOptionChosen.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã chọn'**
  String get battleOptionChosen;

  /// No description provided for @battleOptionCorrect.
  ///
  /// In vi, this message translates to:
  /// **'Đáp án đúng'**
  String get battleOptionCorrect;

  /// No description provided for @battleOptionWrong.
  ///
  /// In vi, this message translates to:
  /// **'Bạn chọn sai'**
  String get battleOptionWrong;

  /// No description provided for @battlePickPrompt.
  ///
  /// In vi, this message translates to:
  /// **'Chọn một đáp án.'**
  String get battlePickPrompt;

  /// No description provided for @battleYouAnswered.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã chọn, chờ kết quả.'**
  String get battleYouAnswered;

  /// No description provided for @battleOpponentAnswered.
  ///
  /// In vi, this message translates to:
  /// **'{name} đã trả lời.'**
  String battleOpponentAnswered(String name);

  /// No description provided for @battleOpponentThinking.
  ///
  /// In vi, this message translates to:
  /// **'{name} đang suy nghĩ…'**
  String battleOpponentThinking(String name);

  /// No description provided for @battleCorrect.
  ///
  /// In vi, this message translates to:
  /// **'Chính xác!'**
  String get battleCorrect;

  /// No description provided for @battleWrong.
  ///
  /// In vi, this message translates to:
  /// **'Chưa đúng'**
  String get battleWrong;

  /// No description provided for @battleTimeUp.
  ///
  /// In vi, this message translates to:
  /// **'Hết giờ'**
  String get battleTimeUp;

  /// No description provided for @battlePointsGained.
  ///
  /// In vi, this message translates to:
  /// **'+{points} điểm'**
  String battlePointsGained(String points);

  /// No description provided for @battleExplanation.
  ///
  /// In vi, this message translates to:
  /// **'Giải thích'**
  String get battleExplanation;

  /// No description provided for @battleOpponentNoAnswer.
  ///
  /// In vi, this message translates to:
  /// **'{name} không trả lời kịp.'**
  String battleOpponentNoAnswer(String name);

  /// No description provided for @battleOpponentCorrect.
  ///
  /// In vi, this message translates to:
  /// **'{name} trả lời đúng (+{points} điểm).'**
  String battleOpponentCorrect(String name, String points);

  /// No description provided for @battleOpponentWrongResult.
  ///
  /// In vi, this message translates to:
  /// **'{name} trả lời sai.'**
  String battleOpponentWrongResult(String name);

  /// No description provided for @battleResultWin.
  ///
  /// In vi, this message translates to:
  /// **'Bạn thắng!'**
  String get battleResultWin;

  /// No description provided for @battleResultLoss.
  ///
  /// In vi, this message translates to:
  /// **'Bạn thua rồi'**
  String get battleResultLoss;

  /// No description provided for @battleResultDraw.
  ///
  /// In vi, this message translates to:
  /// **'Hoà nhau'**
  String get battleResultDraw;

  /// No description provided for @battleResultEnded.
  ///
  /// In vi, this message translates to:
  /// **'Trận đã kết thúc'**
  String get battleResultEnded;

  /// No description provided for @battleResultWinByDisconnect.
  ///
  /// In vi, this message translates to:
  /// **'Đối thủ rời trận nên bạn thắng.'**
  String get battleResultWinByDisconnect;

  /// No description provided for @battleResultLossByDisconnect.
  ///
  /// In vi, this message translates to:
  /// **'Bạn mất kết nối quá lâu nên bị xử thua.'**
  String get battleResultLossByDisconnect;

  /// No description provided for @battleNoXpNote.
  ///
  /// In vi, this message translates to:
  /// **'Trận bỏ dở không tính điểm kinh nghiệm hay xếp hạng.'**
  String get battleNoXpNote;

  /// No description provided for @battleCorrectCount.
  ///
  /// In vi, this message translates to:
  /// **'{count}/{total} câu đúng'**
  String battleCorrectCount(String count, String total);

  /// No description provided for @battleWinnerTag.
  ///
  /// In vi, this message translates to:
  /// **'người thắng'**
  String get battleWinnerTag;

  /// No description provided for @battlePlayAgain.
  ///
  /// In vi, this message translates to:
  /// **'Đấu lại'**
  String get battlePlayAgain;

  /// No description provided for @battleReconnecting.
  ///
  /// In vi, this message translates to:
  /// **'Đang kết nối lại… Trận được giữ cho bạn trong 30 giây.'**
  String get battleReconnecting;

  /// No description provided for @battleReconnectingShort.
  ///
  /// In vi, this message translates to:
  /// **'Đang kết nối lại…'**
  String get battleReconnectingShort;

  /// No description provided for @battleOpponentOffline.
  ///
  /// In vi, this message translates to:
  /// **'{name} mất kết nối. Quá 30 giây chưa quay lại thì bạn thắng.'**
  String battleOpponentOffline(String name);

  /// No description provided for @battleLeaveTitle.
  ///
  /// In vi, this message translates to:
  /// **'Rời trận?'**
  String get battleLeaveTitle;

  /// No description provided for @battleLeaveBody.
  ///
  /// In vi, this message translates to:
  /// **'Rời giữa trận, bạn sẽ bị xử thua nếu không quay lại trong 30 giây.'**
  String get battleLeaveBody;

  /// No description provided for @battleLeaveStay.
  ///
  /// In vi, this message translates to:
  /// **'Ở lại'**
  String get battleLeaveStay;

  /// No description provided for @battleLeaveConfirm.
  ///
  /// In vi, this message translates to:
  /// **'Rời trận'**
  String get battleLeaveConfirm;

  /// No description provided for @breakTimerOpen.
  ///
  /// In vi, this message translates to:
  /// **'Đồng hồ giải lao'**
  String get breakTimerOpen;

  /// No description provided for @breakTimerSetupHint.
  ///
  /// In vi, this message translates to:
  /// **'Cả lớp cùng thấy đồng hồ. Hết giờ học, mọi máy reo, rung và hiện bài tập mắt.'**
  String get breakTimerSetupHint;

  /// No description provided for @breakTimerStudy.
  ///
  /// In vi, this message translates to:
  /// **'Học'**
  String get breakTimerStudy;

  /// No description provided for @breakTimerRest.
  ///
  /// In vi, this message translates to:
  /// **'Nghỉ'**
  String get breakTimerRest;

  /// No description provided for @breakTimerMinutes.
  ///
  /// In vi, this message translates to:
  /// **'{minutes} phút'**
  String breakTimerMinutes(int minutes);

  /// No description provided for @breakTimerPresets.
  ///
  /// In vi, this message translates to:
  /// **'Chu kỳ gợi ý'**
  String get breakTimerPresets;

  /// No description provided for @breakTimerPresetQuick.
  ///
  /// In vi, this message translates to:
  /// **'1 / 1 · thử nhanh'**
  String get breakTimerPresetQuick;

  /// No description provided for @breakTimerDecrease.
  ///
  /// In vi, this message translates to:
  /// **'Giảm {label}'**
  String breakTimerDecrease(String label);

  /// No description provided for @breakTimerIncrease.
  ///
  /// In vi, this message translates to:
  /// **'Tăng {label}'**
  String breakTimerIncrease(String label);

  /// No description provided for @breakTimerStart.
  ///
  /// In vi, this message translates to:
  /// **'Bắt đầu'**
  String get breakTimerStart;

  /// No description provided for @breakTimerRestart.
  ///
  /// In vi, this message translates to:
  /// **'Đặt lại từ đầu'**
  String get breakTimerRestart;

  /// No description provided for @breakTimerStop.
  ///
  /// In vi, this message translates to:
  /// **'Dừng đồng hồ'**
  String get breakTimerStop;

  /// No description provided for @breakTimerPhaseStudy.
  ///
  /// In vi, this message translates to:
  /// **'Đang học'**
  String get breakTimerPhaseStudy;

  /// No description provided for @breakTimerPhaseRest.
  ///
  /// In vi, this message translates to:
  /// **'Giải lao'**
  String get breakTimerPhaseRest;

  /// No description provided for @breakTimerChipSemantics.
  ///
  /// In vi, this message translates to:
  /// **'{phase}, còn {time}. Chạm để xem, kéo để di chuyển.'**
  String breakTimerChipSemantics(String phase, String time);

  /// No description provided for @breakTimerStudentInfo.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư đặt {study} phút học, {rest} phút nghỉ. Máy bạn sẽ reo và rung khi đổi giờ, kể cả khi app ở nền.'**
  String breakTimerStudentInfo(int study, int rest);

  /// No description provided for @breakTimerStarted.
  ///
  /// In vi, this message translates to:
  /// **'Đã bật đồng hồ giải lao cho cả lớp'**
  String get breakTimerStarted;

  /// No description provided for @breakTimerStopped.
  ///
  /// In vi, this message translates to:
  /// **'Đã dừng đồng hồ giải lao'**
  String get breakTimerStopped;

  /// No description provided for @breakAlertIssuesTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chuông hết giờ có thể không reo khi bạn rời app'**
  String get breakAlertIssuesTitle;

  /// No description provided for @breakAlertIssuesHide.
  ///
  /// In vi, this message translates to:
  /// **'Ẩn hướng dẫn'**
  String get breakAlertIssuesHide;

  /// No description provided for @breakAlertIssueNotifications.
  ///
  /// In vi, this message translates to:
  /// **'Chưa cho phép thông báo: rời app hoặc tắt màn hình sẽ không có chuông.'**
  String get breakAlertIssueNotifications;

  /// No description provided for @breakAlertIssueExact.
  ///
  /// In vi, this message translates to:
  /// **'Chưa cho phép báo thức chính xác: máy ngủ có thể reo trễ vài phút.'**
  String get breakAlertIssueExact;

  /// No description provided for @breakAlertIssueFullScreen.
  ///
  /// In vi, this message translates to:
  /// **'Chưa cho phép hiện toàn màn hình: tắt màn hình chỉ có chuông, không bật màn nghỉ.'**
  String get breakAlertIssueFullScreen;

  /// No description provided for @breakAlertIssueFix.
  ///
  /// In vi, this message translates to:
  /// **'Cho phép'**
  String get breakAlertIssueFix;

  /// No description provided for @breakNotifChannel.
  ///
  /// In vi, this message translates to:
  /// **'Đồng hồ giải lao'**
  String get breakNotifChannel;

  /// No description provided for @breakNotifChannelDesc.
  ///
  /// In vi, this message translates to:
  /// **'Báo giờ nghỉ và giờ học lại trong phòng học'**
  String get breakNotifChannelDesc;

  /// No description provided for @breakNotifRestTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đến giờ giải lao'**
  String get breakNotifRestTitle;

  /// No description provided for @breakNotifRestBody.
  ///
  /// In vi, this message translates to:
  /// **'Rời mắt khỏi màn hình và làm vài bài tập mắt nhé.'**
  String get breakNotifRestBody;

  /// No description provided for @breakNotifStudyTitle.
  ///
  /// In vi, this message translates to:
  /// **'Hết giờ nghỉ'**
  String get breakNotifStudyTitle;

  /// No description provided for @breakNotifStudyBody.
  ///
  /// In vi, this message translates to:
  /// **'Quay lại lớp học tiếp nào.'**
  String get breakNotifStudyBody;

  /// No description provided for @breakScreenTitle.
  ///
  /// In vi, this message translates to:
  /// **'Giải lao'**
  String get breakScreenTitle;

  /// No description provided for @breakScreenRemaining.
  ///
  /// In vi, this message translates to:
  /// **'Còn {time} rồi học tiếp'**
  String breakScreenRemaining(String time);

  /// No description provided for @breakScreenStep.
  ///
  /// In vi, this message translates to:
  /// **'Bài {current}/{total}'**
  String breakScreenStep(int current, int total);

  /// No description provided for @breakScreenBack.
  ///
  /// In vi, this message translates to:
  /// **'Quay lại lớp'**
  String get breakScreenBack;

  /// No description provided for @breakScreenNext.
  ///
  /// In vi, this message translates to:
  /// **'Bài tiếp'**
  String get breakScreenNext;

  /// No description provided for @eyeFarTitle.
  ///
  /// In vi, this message translates to:
  /// **'Nhìn xa'**
  String get eyeFarTitle;

  /// No description provided for @eyeFarBody.
  ///
  /// In vi, this message translates to:
  /// **'Nhìn một vật cách bạn khoảng 6 mét trong 20 giây.'**
  String get eyeFarBody;

  /// No description provided for @eyeBlinkTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chớp mắt chậm'**
  String get eyeBlinkTitle;

  /// No description provided for @eyeBlinkBody.
  ///
  /// In vi, this message translates to:
  /// **'Chớp mắt thật chậm 10 lần cho mắt đỡ khô.'**
  String get eyeBlinkBody;

  /// No description provided for @eyeFollowTitle.
  ///
  /// In vi, this message translates to:
  /// **'Dõi theo chấm'**
  String get eyeFollowTitle;

  /// No description provided for @eyeFollowBody.
  ///
  /// In vi, this message translates to:
  /// **'Giữ đầu yên, chỉ đưa mắt theo chấm tròn.'**
  String get eyeFollowBody;

  /// No description provided for @eyePalmTitle.
  ///
  /// In vi, this message translates to:
  /// **'Ủ ấm mắt'**
  String get eyePalmTitle;

  /// No description provided for @eyePalmBody.
  ///
  /// In vi, this message translates to:
  /// **'Xoa hai lòng bàn tay cho ấm rồi áp nhẹ lên mắt đang nhắm.'**
  String get eyePalmBody;

  /// No description provided for @reactUnderstood.
  ///
  /// In vi, this message translates to:
  /// **'Đã hiểu'**
  String get reactUnderstood;

  /// No description provided for @reactSlowDown.
  ///
  /// In vi, this message translates to:
  /// **'Chậm lại'**
  String get reactSlowDown;

  /// No description provided for @reactRaiseHand.
  ///
  /// In vi, this message translates to:
  /// **'Giơ tay'**
  String get reactRaiseHand;

  /// No description provided for @reactLowerHand.
  ///
  /// In vi, this message translates to:
  /// **'Hạ tay'**
  String get reactLowerHand;

  /// No description provided for @reactBarLabel.
  ///
  /// In vi, this message translates to:
  /// **'Phản hồi nhanh cho gia sư'**
  String get reactBarLabel;

  /// No description provided for @meterTitle.
  ///
  /// In vi, this message translates to:
  /// **'Mức hiểu bài'**
  String get meterTitle;

  /// No description provided for @meterNoSignal.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có tín hiệu'**
  String get meterNoSignal;

  /// No description provided for @meterValue.
  ///
  /// In vi, this message translates to:
  /// **'{percent}%'**
  String meterValue(int percent);

  /// No description provided for @meterCounts.
  ///
  /// In vi, this message translates to:
  /// **'{understood} đã hiểu · {slow} chậm lại (5 phút gần nhất)'**
  String meterCounts(int understood, int slow);

  /// No description provided for @handRaisedBanner.
  ///
  /// In vi, this message translates to:
  /// **'{name} đang giơ tay'**
  String handRaisedBanner(String name);

  /// No description provided for @handRaisedMine.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đang giơ tay — gia sư đã thấy.'**
  String get handRaisedMine;

  /// No description provided for @accountThemeTitle.
  ///
  /// In vi, this message translates to:
  /// **'Giao diện'**
  String get accountThemeTitle;

  /// No description provided for @accountThemeSystem.
  ///
  /// In vi, this message translates to:
  /// **'Theo máy'**
  String get accountThemeSystem;

  /// No description provided for @accountThemeLight.
  ///
  /// In vi, this message translates to:
  /// **'Sáng'**
  String get accountThemeLight;

  /// No description provided for @accountThemeDark.
  ///
  /// In vi, this message translates to:
  /// **'Tối'**
  String get accountThemeDark;

  /// No description provided for @classToolsMenu.
  ///
  /// In vi, this message translates to:
  /// **'Công cụ lớp'**
  String get classToolsMenu;

  /// No description provided for @lectureConsentTitle.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư đang ghi lời giảng'**
  String get lectureConsentTitle;

  /// No description provided for @lectureConsentBody.
  ///
  /// In vi, this message translates to:
  /// **'Giọng của gia sư được chép thành chữ trên máy chủ của lớp để bạn bấm \"Em chưa hiểu\" và nhận tóm tắt buổi học. Giọng của bạn không được ghi, âm thanh không được lưu; phần chữ được giữ 30 ngày rồi tự xoá.'**
  String get lectureConsentBody;

  /// No description provided for @lectureConsentAccept.
  ///
  /// In vi, this message translates to:
  /// **'Đã hiểu, vào học'**
  String get lectureConsentAccept;

  /// No description provided for @lectureConsentLeave.
  ///
  /// In vi, this message translates to:
  /// **'Rời lớp'**
  String get lectureConsentLeave;

  /// No description provided for @lectureRecordStart.
  ///
  /// In vi, this message translates to:
  /// **'Ghi lời giảng'**
  String get lectureRecordStart;

  /// No description provided for @lectureRecordStop.
  ///
  /// In vi, this message translates to:
  /// **'Dừng ghi lời giảng'**
  String get lectureRecordStop;

  /// No description provided for @liveTranscriptTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đang ghi lời giảng'**
  String get liveTranscriptTitle;

  /// No description provided for @liveTranscriptWaiting.
  ///
  /// In vi, this message translates to:
  /// **'Chờ câu đầu tiên… (máy chủ chép mỗi khúc ~15 giây)'**
  String get liveTranscriptWaiting;

  /// No description provided for @liveTranscriptExpand.
  ///
  /// In vi, this message translates to:
  /// **'Mở lời giảng trực tiếp'**
  String get liveTranscriptExpand;

  /// No description provided for @liveTranscriptCollapse.
  ///
  /// In vi, this message translates to:
  /// **'Thu gọn lời giảng'**
  String get liveTranscriptCollapse;

  /// No description provided for @lectureRecordingBanner.
  ///
  /// In vi, this message translates to:
  /// **'Đang ghi lời giảng — chỉ giọng gia sư, chép thành chữ trên máy chủ của lớp, không lưu âm thanh.'**
  String get lectureRecordingBanner;

  /// No description provided for @lectureRetrying.
  ///
  /// In vi, this message translates to:
  /// **'Mạng chập chờn, đang gửi lại đoạn lời giảng…'**
  String get lectureRetrying;

  /// No description provided for @lectureMicFailed.
  ///
  /// In vi, this message translates to:
  /// **'Máy này không mở được micro để ghi lời giảng trong lúc gọi video.'**
  String get lectureMicFailed;

  /// No description provided for @lectureStopped.
  ///
  /// In vi, this message translates to:
  /// **'Đã dừng ghi lời giảng.'**
  String get lectureStopped;

  /// No description provided for @notUnderstoodButton.
  ///
  /// In vi, this message translates to:
  /// **'Em chưa hiểu — nhờ trợ giảng giảng lại'**
  String get notUnderstoodButton;

  /// No description provided for @notUnderstoodQuestion.
  ///
  /// In vi, this message translates to:
  /// **'Em chưa hiểu phần thầy/cô vừa giảng. Giải thích lại giúp em từng bước nhé.'**
  String get notUnderstoodQuestion;

  /// No description provided for @notUnderstoodNoLecture.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư chưa bật \"Ghi lời giảng\" nên trợ giảng chưa biết thầy/cô vừa giảng gì. Gia sư đã nhận tín hiệu \"Chậm lại\".'**
  String get notUnderstoodNoLecture;

  /// No description provided for @notUnderstoodWaitingLecture.
  ///
  /// In vi, this message translates to:
  /// **'Lời giảng đang được chép (đoạn đầu cần khoảng 15–30 giây). Gia sư đã nhận tín hiệu \"Chậm lại\" — thử lại sau ít giây nhé.'**
  String get notUnderstoodWaitingLecture;

  /// No description provided for @notUnderstoodAskAnyway.
  ///
  /// In vi, this message translates to:
  /// **'Tự hỏi'**
  String get notUnderstoodAskAnyway;

  /// No description provided for @lectureMicSilent.
  ///
  /// In vi, this message translates to:
  /// **'Micro không thu được tiếng. Máy ảo Android: Extended controls › Microphone › bật \"Virtual microphone uses host audio input\".'**
  String get lectureMicSilent;

  /// No description provided for @lectureMicSilentWithSample.
  ///
  /// In vi, this message translates to:
  /// **'Micro không thu được tiếng (máy ảo?). Dùng lời giảng ghi sẵn để demo.'**
  String get lectureMicSilentWithSample;

  /// No description provided for @lectureUseSample.
  ///
  /// In vi, this message translates to:
  /// **'Dùng lời giảng mẫu'**
  String get lectureUseSample;

  /// No description provided for @lectureSampleOn.
  ///
  /// In vi, this message translates to:
  /// **'Đang phát lời giảng mẫu thay micro — vẫn chép bằng Whisper như thật.'**
  String get lectureSampleOn;

  /// No description provided for @lectureSampleBanner.
  ///
  /// In vi, this message translates to:
  /// **'Đang dùng lời giảng mẫu (bản ghi sẵn) thay micro.'**
  String get lectureSampleBanner;

  /// No description provided for @groupMemberUnknown.
  ///
  /// In vi, this message translates to:
  /// **'Thành viên lớp'**
  String get groupMemberUnknown;

  /// No description provided for @groupRoomPeople.
  ///
  /// In vi, this message translates to:
  /// **'{count} người'**
  String groupRoomPeople(int count);

  /// No description provided for @groupTileCameraOff.
  ///
  /// In vi, this message translates to:
  /// **'Chưa bật camera'**
  String get groupTileCameraOff;

  /// No description provided for @groupTileAbsent.
  ///
  /// In vi, this message translates to:
  /// **'Chưa vào lớp'**
  String get groupTileAbsent;

  /// No description provided for @groupTileTutor.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư'**
  String get groupTileTutor;

  /// No description provided for @groupTileHand.
  ///
  /// In vi, this message translates to:
  /// **'đang giơ tay'**
  String get groupTileHand;

  /// No description provided for @groupClassesTitle.
  ///
  /// In vi, this message translates to:
  /// **'Lớp học nhóm'**
  String get groupClassesTitle;

  /// No description provided for @groupClassesIntroStudent.
  ///
  /// In vi, this message translates to:
  /// **'Học cùng 2–4 bạn với một gia sư. Đặt chỗ trước giờ học, đến giờ vào phòng như buổi 1-1.'**
  String get groupClassesIntroStudent;

  /// No description provided for @groupClassesIntroTutor.
  ///
  /// In vi, this message translates to:
  /// **'Mở lớp cho 2–4 học viên cùng lúc. Học viên đặt chỗ, bạn dạy tất cả trong một phòng chung.'**
  String get groupClassesIntroTutor;

  /// No description provided for @groupClassesTabOpen.
  ///
  /// In vi, this message translates to:
  /// **'Đang mở'**
  String get groupClassesTabOpen;

  /// No description provided for @groupClassesTabMine.
  ///
  /// In vi, this message translates to:
  /// **'Lớp của tôi'**
  String get groupClassesTabMine;

  /// No description provided for @groupClassesEmptyOpen.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có lớp nhóm nào sắp diễn ra.'**
  String get groupClassesEmptyOpen;

  /// No description provided for @groupClassesEmptyMine.
  ///
  /// In vi, this message translates to:
  /// **'Bạn chưa có lớp nhóm nào.'**
  String get groupClassesEmptyMine;

  /// No description provided for @groupClassSeats.
  ///
  /// In vi, this message translates to:
  /// **'Còn {left}/{capacity} chỗ'**
  String groupClassSeats(int left, int capacity);

  /// No description provided for @groupClassFull.
  ///
  /// In vi, this message translates to:
  /// **'Đã đủ chỗ'**
  String get groupClassFull;

  /// No description provided for @groupClassPrice.
  ///
  /// In vi, this message translates to:
  /// **'{price} / học viên'**
  String groupClassPrice(String price);

  /// No description provided for @groupClassFree.
  ///
  /// In vi, this message translates to:
  /// **'Miễn phí'**
  String get groupClassFree;

  /// No description provided for @groupClassBy.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư {name}'**
  String groupClassBy(String name);

  /// No description provided for @groupClassEnroll.
  ///
  /// In vi, this message translates to:
  /// **'Đặt chỗ'**
  String get groupClassEnroll;

  /// No description provided for @groupClassLeave.
  ///
  /// In vi, this message translates to:
  /// **'Huỷ chỗ'**
  String get groupClassLeave;

  /// No description provided for @groupClassJoin.
  ///
  /// In vi, this message translates to:
  /// **'Vào lớp'**
  String get groupClassJoin;

  /// No description provided for @groupClassCancel.
  ///
  /// In vi, this message translates to:
  /// **'Huỷ lớp'**
  String get groupClassCancel;

  /// No description provided for @groupClassCancelled.
  ///
  /// In vi, this message translates to:
  /// **'Đã huỷ'**
  String get groupClassCancelled;

  /// No description provided for @groupClassEnrolled.
  ///
  /// In vi, this message translates to:
  /// **'Đã đặt chỗ. Bạn vào lớp được từ 15 phút trước giờ học.'**
  String get groupClassEnrolled;

  /// No description provided for @groupClassLeft.
  ///
  /// In vi, this message translates to:
  /// **'Đã huỷ chỗ.'**
  String get groupClassLeft;

  /// No description provided for @groupClassCancelTitle.
  ///
  /// In vi, this message translates to:
  /// **'Huỷ lớp nhóm?'**
  String get groupClassCancelTitle;

  /// No description provided for @groupClassCancelBody.
  ///
  /// In vi, this message translates to:
  /// **'Học viên đã đặt chỗ sẽ nhận thông báo lớp bị huỷ.'**
  String get groupClassCancelBody;

  /// No description provided for @groupClassKeep.
  ///
  /// In vi, this message translates to:
  /// **'Giữ lớp'**
  String get groupClassKeep;

  /// No description provided for @groupClassStudents.
  ///
  /// In vi, this message translates to:
  /// **'Học viên: {names}'**
  String groupClassStudents(String names);

  /// No description provided for @groupClassNoStudents.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có học viên đặt chỗ.'**
  String get groupClassNoStudents;

  /// No description provided for @groupClassCreate.
  ///
  /// In vi, this message translates to:
  /// **'Mở lớp'**
  String get groupClassCreate;

  /// No description provided for @groupClassCreateTitle.
  ///
  /// In vi, this message translates to:
  /// **'Mở lớp học nhóm'**
  String get groupClassCreateTitle;

  /// No description provided for @groupClassFieldTitle.
  ///
  /// In vi, this message translates to:
  /// **'Tên lớp'**
  String get groupClassFieldTitle;

  /// No description provided for @groupClassFieldDescription.
  ///
  /// In vi, this message translates to:
  /// **'Mô tả (không bắt buộc)'**
  String get groupClassFieldDescription;

  /// No description provided for @groupClassFieldSubject.
  ///
  /// In vi, this message translates to:
  /// **'Môn học'**
  String get groupClassFieldSubject;

  /// No description provided for @groupClassFieldDate.
  ///
  /// In vi, this message translates to:
  /// **'Ngày học'**
  String get groupClassFieldDate;

  /// No description provided for @groupClassFieldTime.
  ///
  /// In vi, this message translates to:
  /// **'Giờ bắt đầu'**
  String get groupClassFieldTime;

  /// No description provided for @groupClassFieldDuration.
  ///
  /// In vi, this message translates to:
  /// **'Thời lượng'**
  String get groupClassFieldDuration;

  /// No description provided for @groupClassMinutes.
  ///
  /// In vi, this message translates to:
  /// **'{minutes} phút'**
  String groupClassMinutes(int minutes);

  /// No description provided for @groupClassFieldCapacity.
  ///
  /// In vi, this message translates to:
  /// **'Số học viên tối đa'**
  String get groupClassFieldCapacity;

  /// No description provided for @groupClassFieldPrice.
  ///
  /// In vi, this message translates to:
  /// **'Học phí mỗi học viên (đồng)'**
  String get groupClassFieldPrice;

  /// No description provided for @groupClassPriceNote.
  ///
  /// In vi, this message translates to:
  /// **'Đợt này ứng dụng chỉ hiển thị học phí, chưa thu tiền lớp nhóm.'**
  String get groupClassPriceNote;

  /// No description provided for @groupClassTitleRequired.
  ///
  /// In vi, this message translates to:
  /// **'Nhập tên lớp (tối đa 120 ký tự).'**
  String get groupClassTitleRequired;

  /// No description provided for @groupClassPriceInvalid.
  ///
  /// In vi, this message translates to:
  /// **'Học phí là số nguyên từ 0 đến 5.000.000 đồng.'**
  String get groupClassPriceInvalid;

  /// No description provided for @groupClassCreated.
  ///
  /// In vi, this message translates to:
  /// **'Đã mở lớp.'**
  String get groupClassCreated;

  /// No description provided for @groupAssistantTitle.
  ///
  /// In vi, this message translates to:
  /// **'Lớp nhóm: {title}'**
  String groupAssistantTitle(String title);

  /// No description provided for @liveQuizMenu.
  ///
  /// In vi, this message translates to:
  /// **'Kiểm tra nhanh'**
  String get liveQuizMenu;

  /// No description provided for @liveQuizTitle.
  ///
  /// In vi, this message translates to:
  /// **'Kiểm tra nhanh'**
  String get liveQuizTitle;

  /// No description provided for @liveQuizGenerating.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng đang soạn 3 câu hỏi…'**
  String get liveQuizGenerating;

  /// No description provided for @liveQuizGeneratingHint.
  ///
  /// In vi, this message translates to:
  /// **'Lấy từ khoảng 10 phút lời giảng gần nhất (chưa ghi thì từ tài liệu buổi học). Thường mất 20–60 giây.'**
  String get liveQuizGeneratingHint;

  /// No description provided for @liveQuizGetReady.
  ///
  /// In vi, this message translates to:
  /// **'Chuẩn bị!'**
  String get liveQuizGetReady;

  /// No description provided for @liveQuizGetReadyHint.
  ///
  /// In vi, this message translates to:
  /// **'3 câu, mỗi câu 20 giây. Trả lời nhanh được thêm điểm.'**
  String get liveQuizGetReadyHint;

  /// No description provided for @liveQuizQuestionOf.
  ///
  /// In vi, this message translates to:
  /// **'Câu {current}/{total}'**
  String liveQuizQuestionOf(int current, int total);

  /// No description provided for @liveQuizSourceLecture.
  ///
  /// In vi, this message translates to:
  /// **'Từ lời giảng vừa rồi'**
  String get liveQuizSourceLecture;

  /// No description provided for @liveQuizSourceMaterials.
  ///
  /// In vi, this message translates to:
  /// **'Từ tài liệu buổi học'**
  String get liveQuizSourceMaterials;

  /// No description provided for @liveQuizAnswered.
  ///
  /// In vi, this message translates to:
  /// **'{count}/{total} bạn đã trả lời'**
  String liveQuizAnswered(int count, int total);

  /// No description provided for @liveQuizWaiting.
  ///
  /// In vi, this message translates to:
  /// **'Đã chọn. Chờ hết giờ để xem đáp án…'**
  String get liveQuizWaiting;

  /// No description provided for @liveQuizCorrect.
  ///
  /// In vi, this message translates to:
  /// **'Chính xác! +{points} điểm'**
  String liveQuizCorrect(int points);

  /// No description provided for @liveQuizWrong.
  ///
  /// In vi, this message translates to:
  /// **'Chưa đúng — xem giải thích nhé'**
  String get liveQuizWrong;

  /// No description provided for @liveQuizMissed.
  ///
  /// In vi, this message translates to:
  /// **'Bạn chưa kịp trả lời câu này'**
  String get liveQuizMissed;

  /// No description provided for @liveQuizNextIn.
  ///
  /// In vi, this message translates to:
  /// **'Câu tiếp theo sau {seconds} giây'**
  String liveQuizNextIn(int seconds);

  /// No description provided for @liveQuizResultIn.
  ///
  /// In vi, this message translates to:
  /// **'Xem kết quả sau {seconds} giây'**
  String liveQuizResultIn(int seconds);

  /// No description provided for @liveQuizSecondsLeft.
  ///
  /// In vi, this message translates to:
  /// **'{seconds} giây'**
  String liveQuizSecondsLeft(int seconds);

  /// No description provided for @liveQuizLeaderboard.
  ///
  /// In vi, this message translates to:
  /// **'Bảng xếp hạng'**
  String get liveQuizLeaderboard;

  /// No description provided for @liveQuizFinished.
  ///
  /// In vi, this message translates to:
  /// **'Kết quả kiểm tra nhanh'**
  String get liveQuizFinished;

  /// No description provided for @liveQuizWinnerYou.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đứng đầu lớp!'**
  String get liveQuizWinnerYou;

  /// No description provided for @liveQuizWinner.
  ///
  /// In vi, this message translates to:
  /// **'{name} đứng đầu lớp!'**
  String liveQuizWinner(String name);

  /// No description provided for @liveQuizNoWinner.
  ///
  /// In vi, this message translates to:
  /// **'Chưa ai ghi điểm lần này.'**
  String get liveQuizNoWinner;

  /// No description provided for @liveQuizPoints.
  ///
  /// In vi, this message translates to:
  /// **'{points} điểm'**
  String liveQuizPoints(int points);

  /// No description provided for @liveQuizCorrectCount.
  ///
  /// In vi, this message translates to:
  /// **'{count} câu đúng'**
  String liveQuizCorrectCount(int count);

  /// No description provided for @liveQuizYou.
  ///
  /// In vi, this message translates to:
  /// **'Bạn'**
  String get liveQuizYou;

  /// No description provided for @liveQuizClose.
  ///
  /// In vi, this message translates to:
  /// **'Quay lại lớp'**
  String get liveQuizClose;

  /// No description provided for @liveQuizStop.
  ///
  /// In vi, this message translates to:
  /// **'Dừng'**
  String get liveQuizStop;

  /// No description provided for @liveQuizStopped.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư đã dừng bài kiểm tra.'**
  String get liveQuizStopped;

  /// No description provided for @liveQuizAnswerKey.
  ///
  /// In vi, this message translates to:
  /// **'Đáp án đúng'**
  String get liveQuizAnswerKey;

  /// No description provided for @liveQuizErrorTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa soạn được câu hỏi'**
  String get liveQuizErrorTitle;

  /// No description provided for @liveQuizRetry.
  ///
  /// In vi, this message translates to:
  /// **'Thử lại'**
  String get liveQuizRetry;

  /// No description provided for @liveQuizOptionLabel.
  ///
  /// In vi, this message translates to:
  /// **'Đáp án {letter}: {text}'**
  String liveQuizOptionLabel(String letter, String text);

  /// No description provided for @aiEntryHomework.
  ///
  /// In vi, this message translates to:
  /// **'Chụp bài tập'**
  String get aiEntryHomework;

  /// No description provided for @aiEntryHomeworkHint.
  ///
  /// In vi, this message translates to:
  /// **'Chụp đề bài, nhận gợi ý từng bước — không đưa đáp án ngay'**
  String get aiEntryHomeworkHint;

  /// No description provided for @hwTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chụp bài tập'**
  String get hwTitle;

  /// No description provided for @hwHeadline.
  ///
  /// In vi, this message translates to:
  /// **'Bí bài nào, chụp lên đây'**
  String get hwHeadline;

  /// No description provided for @hwIntro.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng đọc đề trong ảnh rồi gợi ý từng bước để bạn tự giải. Đáp án chỉ hiện khi bạn đã xem hết gợi ý.'**
  String get hwIntro;

  /// No description provided for @hwHow1.
  ///
  /// In vi, this message translates to:
  /// **'Chụp rõ đề bài, đủ sáng, không bị nghiêng nhiều.'**
  String get hwHow1;

  /// No description provided for @hwHow2.
  ///
  /// In vi, this message translates to:
  /// **'Kiểm tra lại đề máy đọc được, sửa chỗ sai.'**
  String get hwHow2;

  /// No description provided for @hwHow3.
  ///
  /// In vi, this message translates to:
  /// **'Mở từng gợi ý, thử làm trước khi xem bước tiếp.'**
  String get hwHow3;

  /// No description provided for @hwCamera.
  ///
  /// In vi, this message translates to:
  /// **'Chụp ảnh đề bài'**
  String get hwCamera;

  /// No description provided for @hwGallery.
  ///
  /// In vi, this message translates to:
  /// **'Chọn ảnh có sẵn'**
  String get hwGallery;

  /// No description provided for @hwTypeInstead.
  ///
  /// In vi, this message translates to:
  /// **'Hoặc gõ đề bài'**
  String get hwTypeInstead;

  /// No description provided for @hwPhotoLabel.
  ///
  /// In vi, this message translates to:
  /// **'Ảnh đề bài vừa chụp'**
  String get hwPhotoLabel;

  /// No description provided for @hwReading.
  ///
  /// In vi, this message translates to:
  /// **'Đang đọc đề trong ảnh…'**
  String get hwReading;

  /// No description provided for @hwReadingHint.
  ///
  /// In vi, this message translates to:
  /// **'Đọc ảnh chạy trên máy chủ của lớp, không gửi ra ngoài. Lần đầu có thể mất 20–30 giây.'**
  String get hwReadingHint;

  /// No description provided for @hwVisionUnavailable.
  ///
  /// In vi, this message translates to:
  /// **'Máy chủ chưa đọc được ảnh. Bạn gõ đề bài vào ô dưới đây để nhận gợi ý nhé.'**
  String get hwVisionUnavailable;

  /// No description provided for @hwProblemLabel.
  ///
  /// In vi, this message translates to:
  /// **'Đề bài'**
  String get hwProblemLabel;

  /// No description provided for @hwProblemCheck.
  ///
  /// In vi, this message translates to:
  /// **'Máy đọc trong {seconds} giây. Kiểm tra lại và sửa chỗ sai trước khi xin gợi ý.'**
  String hwProblemCheck(String seconds);

  /// No description provided for @hwProblemTypeHint.
  ///
  /// In vi, this message translates to:
  /// **'Gõ đề bài, công thức có thể viết thường (x^2) hoặc trong dấu \$…\$.'**
  String get hwProblemTypeHint;

  /// No description provided for @hwProblemPlaceholder.
  ///
  /// In vi, this message translates to:
  /// **'Ví dụ: Giải phương trình 2x^2 - 7x + 3 = 0'**
  String get hwProblemPlaceholder;

  /// No description provided for @hwPreview.
  ///
  /// In vi, this message translates to:
  /// **'Xem trước công thức'**
  String get hwPreview;

  /// No description provided for @hwSolve.
  ///
  /// In vi, this message translates to:
  /// **'Xin gợi ý từng bước'**
  String get hwSolve;

  /// No description provided for @hwRetake.
  ///
  /// In vi, this message translates to:
  /// **'Chụp lại'**
  String get hwRetake;

  /// No description provided for @hwPhotoInstead.
  ///
  /// In vi, this message translates to:
  /// **'Chụp ảnh đề thay vì gõ'**
  String get hwPhotoInstead;

  /// No description provided for @hwSolving.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng đang nghĩ các bước…'**
  String get hwSolving;

  /// No description provided for @hwSolvingHint.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng lập phương trình, máy giải và thế lại kiểm tra, rồi mới viết gợi ý.'**
  String get hwSolvingHint;

  /// No description provided for @hwSolvingHintFast.
  ///
  /// In vi, this message translates to:
  /// **'Chế độ nhanh (model 3B): thường 10–30 giây.'**
  String get hwSolvingHintFast;

  /// No description provided for @hwSolvingHintFull.
  ///
  /// In vi, this message translates to:
  /// **'Model 7B giải kỹ: thường 60–120 giây trên máy chủ của lớp.'**
  String get hwSolvingHintFull;

  /// No description provided for @hwSolvingSlow.
  ///
  /// In vi, this message translates to:
  /// **'Lâu hơn thường lệ — máy chủ AI có thể đang bận. Bạn cứ chờ, hoặc quay lại thử sau.'**
  String get hwSolvingSlow;

  /// No description provided for @hwPhaseQueued.
  ///
  /// In vi, this message translates to:
  /// **'Đang chờ tới lượt máy AI…'**
  String get hwPhaseQueued;

  /// No description provided for @hwPhasePlanning.
  ///
  /// In vi, this message translates to:
  /// **'Lập phương trình, máy giải và thế lại'**
  String get hwPhasePlanning;

  /// No description provided for @hwPhaseVerifying.
  ///
  /// In vi, this message translates to:
  /// **'Đối chiếu với từng câu của đề'**
  String get hwPhaseVerifying;

  /// No description provided for @hwPhaseWriting.
  ///
  /// In vi, this message translates to:
  /// **'Viết các bước gợi ý'**
  String get hwPhaseWriting;

  /// No description provided for @hwPhaseDone.
  ///
  /// In vi, this message translates to:
  /// **'đã xong'**
  String get hwPhaseDone;

  /// No description provided for @hwPhaseActive.
  ///
  /// In vi, this message translates to:
  /// **'đang làm'**
  String get hwPhaseActive;

  /// No description provided for @hwPhasePending.
  ///
  /// In vi, this message translates to:
  /// **'chưa tới'**
  String get hwPhasePending;

  /// No description provided for @hwPhaseSeconds.
  ///
  /// In vi, this message translates to:
  /// **'{seconds} giây'**
  String hwPhaseSeconds(int seconds);

  /// No description provided for @hwSolvingElapsed.
  ///
  /// In vi, this message translates to:
  /// **'Đã chờ {seconds} giây'**
  String hwSolvingElapsed(int seconds);

  /// No description provided for @hwRequirements.
  ///
  /// In vi, this message translates to:
  /// **'Đề yêu cầu'**
  String get hwRequirements;

  /// No description provided for @hwLocked.
  ///
  /// In vi, this message translates to:
  /// **'Bước {number} · mở khi bạn cần'**
  String hwLocked(int number);

  /// No description provided for @hwNextHint.
  ///
  /// In vi, this message translates to:
  /// **'Gợi ý tiếp ({current}/{total})'**
  String hwNextHint(int current, int total);

  /// No description provided for @hwTryFirst.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã xem hết gợi ý. Thử tự làm ra kết quả rồi hãy đối chiếu nhé.'**
  String get hwTryFirst;

  /// No description provided for @hwShowAnswer.
  ///
  /// In vi, this message translates to:
  /// **'Xem đáp án'**
  String get hwShowAnswer;

  /// No description provided for @hwAnswer.
  ///
  /// In vi, this message translates to:
  /// **'Đáp án'**
  String get hwAnswer;

  /// No description provided for @hwAnswerChecked.
  ///
  /// In vi, this message translates to:
  /// **'Máy đã giải lại, thế số vào từng câu của đề và kiểm tra đáp số này.'**
  String get hwAnswerChecked;

  /// No description provided for @hwAnswerUnchecked.
  ///
  /// In vi, this message translates to:
  /// **'Em hãy tự kiểm tra lại: thế đáp số vào từng câu của đề xem có khớp không. Máy chưa chắc cách lập này đúng đề.'**
  String get hwAnswerUnchecked;

  /// No description provided for @hwTook.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng soạn trong {seconds} giây · chạy trên máy'**
  String hwTook(String seconds);

  /// No description provided for @hwEdit.
  ///
  /// In vi, this message translates to:
  /// **'Sửa đề'**
  String get hwEdit;

  /// No description provided for @hwAnother.
  ///
  /// In vi, this message translates to:
  /// **'Bài khác'**
  String get hwAnother;

  /// No description provided for @aiEntryVoice.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi bằng giọng nói'**
  String get aiEntryVoice;

  /// No description provided for @aiEntryVoiceHint.
  ///
  /// In vi, this message translates to:
  /// **'Giữ nút, nói câu hỏi; trợ giảng trả lời và đọc to'**
  String get aiEntryVoiceHint;

  /// No description provided for @voiceTitle.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi bằng giọng nói'**
  String get voiceTitle;

  /// No description provided for @voiceHeadline.
  ///
  /// In vi, this message translates to:
  /// **'Cứ nói, trợ giảng nghe'**
  String get voiceHeadline;

  /// No description provided for @voiceIntro.
  ///
  /// In vi, this message translates to:
  /// **'Giữ nút micro và nói câu hỏi bằng tiếng Việt, thả tay để gửi. Trợ giảng trả lời bằng chữ và đọc to từng câu. Lời nói được chép trên máy chủ của lớp, không gửi ra ngoài.'**
  String get voiceIntro;

  /// No description provided for @voiceModeLabel.
  ///
  /// In vi, this message translates to:
  /// **'Cách trả lời'**
  String get voiceModeLabel;

  /// No description provided for @voiceModeExplain.
  ///
  /// In vi, this message translates to:
  /// **'Giải thích'**
  String get voiceModeExplain;

  /// No description provided for @voiceModeHint.
  ///
  /// In vi, this message translates to:
  /// **'Chỉ gợi ý'**
  String get voiceModeHint;

  /// No description provided for @voiceTryLabel.
  ///
  /// In vi, this message translates to:
  /// **'Thử hỏi'**
  String get voiceTryLabel;

  /// No description provided for @voiceExample1.
  ///
  /// In vi, this message translates to:
  /// **'Đạo hàm của x bình phương là gì, giải thích giúp em'**
  String get voiceExample1;

  /// No description provided for @voiceExample2.
  ///
  /// In vi, this message translates to:
  /// **'Khi nào dùng thì hiện tại hoàn thành'**
  String get voiceExample2;

  /// No description provided for @voiceMissing.
  ///
  /// In vi, this message translates to:
  /// **'Máy chưa có giọng đọc tiếng Việt nên chỉ hiện chữ. Cài thêm trong Cài đặt › Chuyển văn bản thành giọng nói.'**
  String get voiceMissing;

  /// No description provided for @voiceMute.
  ///
  /// In vi, this message translates to:
  /// **'Tắt đọc to'**
  String get voiceMute;

  /// No description provided for @voiceUnmute.
  ///
  /// In vi, this message translates to:
  /// **'Bật đọc to'**
  String get voiceUnmute;

  /// No description provided for @voiceYouAsked.
  ///
  /// In vi, this message translates to:
  /// **'Bạn hỏi'**
  String get voiceYouAsked;

  /// No description provided for @voiceThinking.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng đang nghĩ…'**
  String get voiceThinking;

  /// No description provided for @voiceAnswering.
  ///
  /// In vi, this message translates to:
  /// **'Đang trả lời · giữ nút để hỏi chen'**
  String get voiceAnswering;

  /// No description provided for @voiceTranscribing.
  ///
  /// In vi, this message translates to:
  /// **'Đang chép lời bạn nói…'**
  String get voiceTranscribing;

  /// No description provided for @voiceListening.
  ///
  /// In vi, this message translates to:
  /// **'Đang nghe {time} · thả tay để gửi'**
  String voiceListening(String time);

  /// No description provided for @voiceReleaseToCancel.
  ///
  /// In vi, this message translates to:
  /// **'Thả tay để huỷ'**
  String get voiceReleaseToCancel;

  /// No description provided for @voiceHold.
  ///
  /// In vi, this message translates to:
  /// **'Giữ nút để nói'**
  String get voiceHold;

  /// No description provided for @voiceHoldButton.
  ///
  /// In vi, this message translates to:
  /// **'Giữ để nói câu hỏi'**
  String get voiceHoldButton;

  /// No description provided for @voiceTooShort.
  ///
  /// In vi, this message translates to:
  /// **'Giữ nút trong lúc nói nhé, thả tay khi nói xong.'**
  String get voiceTooShort;

  /// No description provided for @voiceNotHeard.
  ///
  /// In vi, this message translates to:
  /// **'Chưa nghe rõ. Bạn nói gần micro hơn rồi thử lại nhé.'**
  String get voiceNotHeard;

  /// No description provided for @voiceStop.
  ///
  /// In vi, this message translates to:
  /// **'Dừng'**
  String get voiceStop;

  /// No description provided for @voiceStopped.
  ///
  /// In vi, this message translates to:
  /// **'Đã dừng.'**
  String get voiceStopped;

  /// No description provided for @voiceStopReading.
  ///
  /// In vi, this message translates to:
  /// **'Dừng đọc'**
  String get voiceStopReading;

  /// No description provided for @voiceReadAgain.
  ///
  /// In vi, this message translates to:
  /// **'Đọc lại'**
  String get voiceReadAgain;

  /// No description provided for @voiceHeard.
  ///
  /// In vi, this message translates to:
  /// **'Nói {seconds} giây'**
  String voiceHeard(String seconds);

  /// No description provided for @voiceTranscribed.
  ///
  /// In vi, this message translates to:
  /// **'chép {seconds} giây'**
  String voiceTranscribed(String seconds);

  /// No description provided for @voiceFirstWord.
  ///
  /// In vi, this message translates to:
  /// **'chữ đầu sau {seconds} giây'**
  String voiceFirstWord(String seconds);

  /// No description provided for @voiceMicWhy.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng cần micro để nghe câu hỏi. Lời nói chỉ được chép thành chữ trên máy chủ của lớp và không lưu lại.'**
  String get voiceMicWhy;

  /// No description provided for @voiceMicBlocked.
  ///
  /// In vi, this message translates to:
  /// **'Micro đang bị chặn. Bật lại trong cài đặt của ứng dụng để hỏi bằng giọng nói.'**
  String get voiceMicBlocked;

  /// No description provided for @voiceAllowMic.
  ///
  /// In vi, this message translates to:
  /// **'Cho phép micro'**
  String get voiceAllowMic;

  /// No description provided for @voiceOpenSettings.
  ///
  /// In vi, this message translates to:
  /// **'Mở cài đặt'**
  String get voiceOpenSettings;

  /// No description provided for @voiceLater.
  ///
  /// In vi, this message translates to:
  /// **'Để sau'**
  String get voiceLater;

  /// No description provided for @voiceConversationTitle.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi bằng giọng nói'**
  String get voiceConversationTitle;

  /// Cách đọc ký hiệu toán cho giọng đọc (khoá=cách đọc;...). %a %b %n %e là chỗ điền.
  ///
  /// In vi, this message translates to:
  /// **'Delta=đen ta;delta=đen ta;alpha=an pha;beta=bê ta;gamma=gam ma;lambda=lam đa;theta=tê ta;pi=pi;pm=cộng trừ;mp=trừ cộng;cdot=nhân;times=nhân;mul=nhân;div=chia;leq=nhỏ hơn hoặc bằng;le=nhỏ hơn hoặc bằng;geq=lớn hơn hoặc bằng;ge=lớn hơn hoặc bằng;neq=khác;ne=khác;approx=xấp xỉ;infty=vô cùng;Rightarrow=suy ra;rightarrow=tiến tới;to=tiến tới;Leftrightarrow=tương đương;in=thuộc;sin=sin;cos=cos;tan=tang;cot=cotang;log=lốc;ln=lốc nê pe;lim=giới hạn;int=tích phân;sum=tổng;circ=độ;angle=góc;perp=vuông góc;parallel=song song;eq=bằng;plus=cộng;minus=trừ;lt=nhỏ hơn;gt=lớn hơn;frac=%a phần %b;sqrt=căn của %a;root=căn bậc %n của %a;pow=mũ %e;pow2=bình phương;pow3=lập phương'**
  String get speechLexicon;

  /// No description provided for @aiEntryFocus.
  ///
  /// In vi, this message translates to:
  /// **'Học tập trung'**
  String get aiEntryFocus;

  /// No description provided for @aiEntryFocusHint.
  ///
  /// In vi, this message translates to:
  /// **'Học là cây lớn dần — rời ứng dụng là cây héo'**
  String get aiEntryFocusHint;

  /// No description provided for @gamificationKindFocusCompleted.
  ///
  /// In vi, this message translates to:
  /// **'Hoàn thành phiên tập trung'**
  String get gamificationKindFocusCompleted;

  /// No description provided for @focusTitle.
  ///
  /// In vi, this message translates to:
  /// **'Học tập trung'**
  String get focusTitle;

  /// Số phút lấy từ máy chủ (25; 1 khi stack demo bật --short-focus).
  ///
  /// In vi, this message translates to:
  /// **'Trồng một cây trong {minutes} phút'**
  String focusHeadline(int minutes);

  /// No description provided for @focusIntro.
  ///
  /// In vi, this message translates to:
  /// **'Bấm bắt đầu rồi học. Cây lớn dần theo thời gian. Rời ứng dụng quá 10 giây thì cây sẽ héo; màn hình được giữ sáng suốt phiên.'**
  String get focusIntro;

  /// No description provided for @focusStatToday.
  ///
  /// In vi, this message translates to:
  /// **'phiên hôm nay'**
  String get focusStatToday;

  /// No description provided for @focusStatMinutes.
  ///
  /// In vi, this message translates to:
  /// **'phút tập trung'**
  String get focusStatMinutes;

  /// No description provided for @focusStatXp.
  ///
  /// In vi, this message translates to:
  /// **'XP từ tập trung'**
  String get focusStatXp;

  /// No description provided for @focusStatXpToday.
  ///
  /// In vi, this message translates to:
  /// **'XP hôm nay'**
  String get focusStatXpToday;

  /// No description provided for @focusStatStreak.
  ///
  /// In vi, this message translates to:
  /// **'ngày liên tiếp'**
  String get focusStatStreak;

  /// No description provided for @focusTotals.
  ///
  /// In vi, this message translates to:
  /// **'Tổng cộng {minutes} phút · {xp} XP'**
  String focusTotals(int minutes, int xp);

  /// No description provided for @focusGardenCount.
  ///
  /// In vi, this message translates to:
  /// **'{count} cây đã trồng'**
  String focusGardenCount(int count);

  /// No description provided for @focusStageSprout.
  ///
  /// In vi, this message translates to:
  /// **'Mầm vừa nhú…'**
  String get focusStageSprout;

  /// No description provided for @focusStageYoung.
  ///
  /// In vi, this message translates to:
  /// **'Cây non đang lớn!'**
  String get focusStageYoung;

  /// No description provided for @focusStageAlmost.
  ///
  /// In vi, this message translates to:
  /// **'Sắp thành cây rồi!'**
  String get focusStageAlmost;

  /// No description provided for @focusTodayLine.
  ///
  /// In vi, this message translates to:
  /// **'{xp} XP hôm nay · chuỗi {days} ngày'**
  String focusTodayLine(int xp, int days);

  /// No description provided for @focusXpLeft.
  ///
  /// In vi, this message translates to:
  /// **'Hôm nay còn {count} phiên được cộng XP.'**
  String focusXpLeft(int count);

  /// No description provided for @focusXpNone.
  ///
  /// In vi, this message translates to:
  /// **'Hôm nay đã đủ phiên tính XP; bạn vẫn trồng cây được.'**
  String get focusXpNone;

  /// No description provided for @focusStart.
  ///
  /// In vi, this message translates to:
  /// **'Bắt đầu {minutes} phút'**
  String focusStart(int minutes);

  /// No description provided for @focusGarden.
  ///
  /// In vi, this message translates to:
  /// **'Khu vườn của bạn'**
  String get focusGarden;

  /// No description provided for @focusGardenEmpty.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có cây nào. Phiên đầu tiên sẽ ở đây.'**
  String get focusGardenEmpty;

  /// No description provided for @focusTreeCompleted.
  ///
  /// In vi, this message translates to:
  /// **'Cây đã lớn, {time}'**
  String focusTreeCompleted(String time);

  /// No description provided for @focusTreeWilted.
  ///
  /// In vi, this message translates to:
  /// **'Cây héo, {time}'**
  String focusTreeWilted(String time);

  /// No description provided for @focusTimeLeft.
  ///
  /// In vi, this message translates to:
  /// **'Còn {time}'**
  String focusTimeLeft(String time);

  /// No description provided for @focusGrowing.
  ///
  /// In vi, this message translates to:
  /// **'Cây đang lớn · đừng rời ứng dụng nhé'**
  String get focusGrowing;

  /// No description provided for @focusSaving.
  ///
  /// In vi, this message translates to:
  /// **'Đang ghi nhận…'**
  String get focusSaving;

  /// No description provided for @focusGiveUp.
  ///
  /// In vi, this message translates to:
  /// **'Bỏ cuộc'**
  String get focusGiveUp;

  /// No description provided for @focusGiveUpTitle.
  ///
  /// In vi, this message translates to:
  /// **'Bỏ cuộc?'**
  String get focusGiveUpTitle;

  /// No description provided for @focusGiveUpBody.
  ///
  /// In vi, this message translates to:
  /// **'Cây đang trồng sẽ héo và không được cộng XP.'**
  String get focusGiveUpBody;

  /// No description provided for @focusGiveUpConfirm.
  ///
  /// In vi, this message translates to:
  /// **'Bỏ cuộc'**
  String get focusGiveUpConfirm;

  /// No description provided for @focusKeepGoing.
  ///
  /// In vi, this message translates to:
  /// **'Học tiếp'**
  String get focusKeepGoing;

  /// No description provided for @focusWiltedTitle.
  ///
  /// In vi, this message translates to:
  /// **'Cây đã héo'**
  String get focusWiltedTitle;

  /// No description provided for @focusWiltedLeft.
  ///
  /// In vi, this message translates to:
  /// **'Bạn rời ứng dụng {seconds} giây nên cây không chịu nổi.'**
  String focusWiltedLeft(int seconds);

  /// No description provided for @focusWiltedGaveUp.
  ///
  /// In vi, this message translates to:
  /// **'Bạn đã dừng giữa chừng. Lần sau cố thêm chút nữa nhé.'**
  String get focusWiltedGaveUp;

  /// No description provided for @focusWiltedInterrupted.
  ///
  /// In vi, this message translates to:
  /// **'Phiên bị gián đoạn nên cây không lớn tiếp được.'**
  String get focusWiltedInterrupted;

  /// No description provided for @focusDoneTitle.
  ///
  /// In vi, this message translates to:
  /// **'Một cây mới trong vườn'**
  String get focusDoneTitle;

  /// No description provided for @focusDoneXp.
  ///
  /// In vi, this message translates to:
  /// **'+{xp} XP'**
  String focusDoneXp(int xp);

  /// No description provided for @focusDoneCapped.
  ///
  /// In vi, this message translates to:
  /// **'Hôm nay đã đủ 4 phiên tính XP, nhưng cây vẫn được trồng.'**
  String get focusDoneCapped;

  /// No description provided for @focusDoneToday.
  ///
  /// In vi, this message translates to:
  /// **'Phiên thứ {count} hôm nay. Nghỉ 5 phút rồi học tiếp nhé.'**
  String focusDoneToday(int count);

  /// No description provided for @focusAgain.
  ///
  /// In vi, this message translates to:
  /// **'Trồng cây mới'**
  String get focusAgain;

  /// No description provided for @focusLoadFailed.
  ///
  /// In vi, this message translates to:
  /// **'Không tải được khu vườn.'**
  String get focusLoadFailed;

  /// No description provided for @focusRetry.
  ///
  /// In vi, this message translates to:
  /// **'Thử lại'**
  String get focusRetry;

  /// No description provided for @aiCardSwipeHint.
  ///
  /// In vi, this message translates to:
  /// **'Vuốt phải: nhớ · trái: chưa'**
  String get aiCardSwipeHint;

  /// No description provided for @aiCardStampKnown.
  ///
  /// In vi, this message translates to:
  /// **'Nhớ rồi'**
  String get aiCardStampKnown;

  /// No description provided for @aiCardStampAgain.
  ///
  /// In vi, this message translates to:
  /// **'Ôn lại'**
  String get aiCardStampAgain;

  /// No description provided for @aiCardLevel.
  ///
  /// In vi, this message translates to:
  /// **'Mức nhớ {level}/{max}'**
  String aiCardLevel(int level, int max);

  /// No description provided for @aiCardLevelNew.
  ///
  /// In vi, this message translates to:
  /// **'Thẻ mới'**
  String get aiCardLevelNew;

  /// No description provided for @aiCardNothingDue.
  ///
  /// In vi, this message translates to:
  /// **'Bộ thẻ này chưa đến hạn ôn'**
  String get aiCardNothingDue;

  /// No description provided for @aiCardNextToday.
  ///
  /// In vi, this message translates to:
  /// **'Các thẻ chưa nhớ sẽ chờ bạn ở lần mở sau.'**
  String get aiCardNextToday;

  /// No description provided for @aiCardNextTomorrow.
  ///
  /// In vi, this message translates to:
  /// **'Lần ôn tới: ngày mai.'**
  String get aiCardNextTomorrow;

  /// No description provided for @aiCardNextIn.
  ///
  /// In vi, this message translates to:
  /// **'Lần ôn tới: sau {days} ngày ({date}).'**
  String aiCardNextIn(int days, String date);

  /// No description provided for @aiCardReviewAll.
  ///
  /// In vi, this message translates to:
  /// **'Ôn tất cả {count} thẻ'**
  String aiCardReviewAll(int count);

  /// No description provided for @aiCardRetryMissed.
  ///
  /// In vi, this message translates to:
  /// **'Ôn lại {count} thẻ chưa nhớ'**
  String aiCardRetryMissed(int count);

  /// No description provided for @widgetHeading.
  ///
  /// In vi, this message translates to:
  /// **'Buổi học tới'**
  String get widgetHeading;

  /// No description provided for @widgetTitle.
  ///
  /// In vi, this message translates to:
  /// **'{subject} · {counterpart}'**
  String widgetTitle(String subject, String counterpart);

  /// No description provided for @widgetLiveUntil.
  ///
  /// In vi, this message translates to:
  /// **'Đang diễn ra · đến {time}'**
  String widgetLiveUntil(String time);

  /// No description provided for @widgetToday.
  ///
  /// In vi, this message translates to:
  /// **'Hôm nay · {time}'**
  String widgetToday(String time);

  /// No description provided for @widgetTomorrow.
  ///
  /// In vi, this message translates to:
  /// **'Ngày mai · {time}'**
  String widgetTomorrow(String time);

  /// No description provided for @widgetOnDay.
  ///
  /// In vi, this message translates to:
  /// **'{day} · {time}'**
  String widgetOnDay(String day, String time);

  /// No description provided for @widgetNoneTitle.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có buổi nào sắp tới'**
  String get widgetNoneTitle;

  /// No description provided for @widgetNoneDetail.
  ///
  /// In vi, this message translates to:
  /// **'Chạm để xem lịch học'**
  String get widgetNoneDetail;

  /// No description provided for @widgetSignedOutTitle.
  ///
  /// In vi, this message translates to:
  /// **'Đăng nhập để xem lịch học'**
  String get widgetSignedOutTitle;

  /// No description provided for @widgetSignedOutDetail.
  ///
  /// In vi, this message translates to:
  /// **'Gia Sư Việt'**
  String get widgetSignedOutDetail;

  /// No description provided for @lessonReviewTitle.
  ///
  /// In vi, this message translates to:
  /// **'Ôn lại buổi học'**
  String get lessonReviewTitle;

  /// No description provided for @lessonReviewHeadline.
  ///
  /// In vi, this message translates to:
  /// **'Ôn lại buổi học này'**
  String get lessonReviewHeadline;

  /// No description provided for @lessonReviewIntro.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng đọc lời giảng đã ghi trong buổi (chép bằng Whisper) và bản tóm tắt, rồi soạn thẻ ghi nhớ và vài câu trắc nghiệm để bạn ôn trong năm phút.'**
  String get lessonReviewIntro;

  /// No description provided for @lessonReviewGetCards.
  ///
  /// In vi, this message translates to:
  /// **'5–10 thẻ ghi nhớ'**
  String get lessonReviewGetCards;

  /// No description provided for @lessonReviewGetQuiz.
  ///
  /// In vi, this message translates to:
  /// **'3–5 câu trắc nghiệm'**
  String get lessonReviewGetQuiz;

  /// No description provided for @lessonReviewPrivacy.
  ///
  /// In vi, this message translates to:
  /// **'Chỉ dùng nội dung của buổi học này, chạy trên máy chủ của lớp, không gửi ra ngoài.'**
  String get lessonReviewPrivacy;

  /// No description provided for @lessonReviewCreate.
  ///
  /// In vi, this message translates to:
  /// **'Tạo bài ôn từ buổi này'**
  String get lessonReviewCreate;

  /// No description provided for @lessonReviewGenerating.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng đang soạn bài ôn…'**
  String get lessonReviewGenerating;

  /// No description provided for @lessonReviewGeneratingHint.
  ///
  /// In vi, this message translates to:
  /// **'Thường mất 1–3 phút. Bạn có thể rời màn này — trợ giảng vẫn soạn và sẽ báo khi xong.'**
  String get lessonReviewGeneratingHint;

  /// No description provided for @lessonReviewGeneratingHintFast.
  ///
  /// In vi, this message translates to:
  /// **'Chế độ nhanh (model 3B): thường 10–40 giây. Bạn có thể rời màn này — trợ giảng vẫn soạn và sẽ báo khi xong.'**
  String get lessonReviewGeneratingHintFast;

  /// No description provided for @lessonReviewQueued.
  ///
  /// In vi, this message translates to:
  /// **'Đang chờ lượt: còn {count} bài ôn trước bạn'**
  String lessonReviewQueued(int count);

  /// No description provided for @lessonReviewStepRead.
  ///
  /// In vi, this message translates to:
  /// **'Đọc lời giảng và tóm tắt buổi học'**
  String get lessonReviewStepRead;

  /// No description provided for @lessonReviewStepCards.
  ///
  /// In vi, this message translates to:
  /// **'Soạn thẻ ghi nhớ'**
  String get lessonReviewStepCards;

  /// No description provided for @lessonReviewStepQuiz.
  ///
  /// In vi, this message translates to:
  /// **'Soạn câu hỏi trắc nghiệm'**
  String get lessonReviewStepQuiz;

  /// No description provided for @lessonReviewReady.
  ///
  /// In vi, this message translates to:
  /// **'Bài ôn đã sẵn sàng'**
  String get lessonReviewReady;

  /// No description provided for @lessonReviewReadyBody.
  ///
  /// In vi, this message translates to:
  /// **'Soạn trong {seconds} giây từ chính buổi học của bạn.'**
  String lessonReviewReadyBody(int seconds);

  /// No description provided for @lessonReviewCards.
  ///
  /// In vi, this message translates to:
  /// **'{count} thẻ ghi nhớ'**
  String lessonReviewCards(int count);

  /// No description provided for @lessonReviewCardsAction.
  ///
  /// In vi, this message translates to:
  /// **'Lật thẻ ôn ngay'**
  String get lessonReviewCardsAction;

  /// No description provided for @lessonReviewQuiz.
  ///
  /// In vi, this message translates to:
  /// **'{count} câu trắc nghiệm'**
  String lessonReviewQuiz(int count);

  /// No description provided for @lessonReviewQuizAction.
  ///
  /// In vi, this message translates to:
  /// **'Làm bài'**
  String get lessonReviewQuizAction;

  /// No description provided for @lessonReviewQuizMissing.
  ///
  /// In vi, this message translates to:
  /// **'Lần này trợ giảng chưa soạn được câu hỏi đạt yêu cầu. Bạn vẫn ôn được bằng thẻ ghi nhớ.'**
  String get lessonReviewQuizMissing;

  /// No description provided for @lessonReviewSaved.
  ///
  /// In vi, this message translates to:
  /// **'Cả hai đã lưu trong Nội dung ôn tập.'**
  String get lessonReviewSaved;

  /// No description provided for @lessonReviewOpenStudy.
  ///
  /// In vi, this message translates to:
  /// **'Xem nội dung ôn tập'**
  String get lessonReviewOpenStudy;

  /// No description provided for @lessonReviewEntry.
  ///
  /// In vi, this message translates to:
  /// **'Tạo bài ôn từ buổi này'**
  String get lessonReviewEntry;

  /// No description provided for @errorWidgetFallback.
  ///
  /// In vi, this message translates to:
  /// **'Phần này tạm không hiển thị được. Hãy quay lại rồi mở lại màn hình.'**
  String get errorWidgetFallback;

  /// No description provided for @breakScreenHandNote.
  ///
  /// In vi, this message translates to:
  /// **'Nghỉ một chút rồi học tiếp nhé!'**
  String get breakScreenHandNote;

  /// No description provided for @liveQuizStampWin.
  ///
  /// In vi, this message translates to:
  /// **'Giỏi lắm!'**
  String get liveQuizStampWin;

  /// No description provided for @liveQuizStampTop3.
  ///
  /// In vi, this message translates to:
  /// **'Top 3!'**
  String get liveQuizStampTop3;

  /// No description provided for @liveQuizTop3You.
  ///
  /// In vi, this message translates to:
  /// **'Bạn vào top 3! {name} đứng đầu.'**
  String liveQuizTop3You(String name);

  /// No description provided for @gamificationLevelUp.
  ///
  /// In vi, this message translates to:
  /// **'Lên cấp {level}! Giỏi lắm.'**
  String gamificationLevelUp(String level);

  /// No description provided for @guestInviteMenu.
  ///
  /// In vi, this message translates to:
  /// **'Mời khách (mã QR)'**
  String get guestInviteMenu;

  /// No description provided for @guestInviteTitle.
  ///
  /// In vi, this message translates to:
  /// **'Mời khách xem lớp'**
  String get guestInviteTitle;

  /// No description provided for @guestInviteLead.
  ///
  /// In vi, this message translates to:
  /// **'Khách quét mã bằng điện thoại, ghi tên là vào xem lớp, thả cảm xúc và trả lời kiểm tra nhanh. Không cần tài khoản, không có camera hay micro.'**
  String get guestInviteLead;

  /// No description provided for @guestInviteCodeLabel.
  ///
  /// In vi, this message translates to:
  /// **'Mã vào lớp'**
  String get guestInviteCodeLabel;

  /// No description provided for @guestInviteQrLabel.
  ///
  /// In vi, this message translates to:
  /// **'Mã QR vào lớp học thử, mã {code}'**
  String guestInviteQrLabel(String code);

  /// No description provided for @guestInviteExpires.
  ///
  /// In vi, this message translates to:
  /// **'Hết hạn lúc {time}'**
  String guestInviteExpires(String time);

  /// No description provided for @guestInviteCount.
  ///
  /// In vi, this message translates to:
  /// **'{count}/{max} khách đã vào'**
  String guestInviteCount(int count, int max);

  /// No description provided for @guestInviteNone.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có khách nào. Danh sách tự cập nhật.'**
  String get guestInviteNone;

  /// No description provided for @guestInviteRenew.
  ///
  /// In vi, this message translates to:
  /// **'Đổi mã'**
  String get guestInviteRenew;

  /// No description provided for @guestInviteRevoke.
  ///
  /// In vi, this message translates to:
  /// **'Kết thúc mời'**
  String get guestInviteRevoke;

  /// No description provided for @guestInviteRevoked.
  ///
  /// In vi, this message translates to:
  /// **'Đã kết thúc mời khách.'**
  String get guestInviteRevoked;

  /// No description provided for @guestInviteHandNote.
  ///
  /// In vi, this message translates to:
  /// **'quét là vào!'**
  String get guestInviteHandNote;

  /// No description provided for @guestReactionUnderstood.
  ///
  /// In vi, this message translates to:
  /// **'{name} (khách): Đã hiểu'**
  String guestReactionUnderstood(String name);

  /// No description provided for @guestReactionSlowDown.
  ///
  /// In vi, this message translates to:
  /// **'{name} (khách): Chậm lại'**
  String guestReactionSlowDown(String name);

  /// No description provided for @onboardingSkip.
  ///
  /// In vi, this message translates to:
  /// **'Bỏ qua'**
  String get onboardingSkip;

  /// No description provided for @onboardingNext.
  ///
  /// In vi, this message translates to:
  /// **'Tiếp'**
  String get onboardingNext;

  /// No description provided for @onboardingDone.
  ///
  /// In vi, this message translates to:
  /// **'Bắt đầu học'**
  String get onboardingDone;

  /// No description provided for @onboardingStep.
  ///
  /// In vi, this message translates to:
  /// **'Bước {current}/{total}'**
  String onboardingStep(int current, int total);

  /// No description provided for @onboarding1Title.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư hợp với em'**
  String get onboarding1Title;

  /// No description provided for @onboarding1Note.
  ///
  /// In vi, this message translates to:
  /// **'Kể nhu cầu, AI gợi ý!'**
  String get onboarding1Note;

  /// No description provided for @onboarding1Body.
  ///
  /// In vi, this message translates to:
  /// **'Lọc theo môn, cấp học, học phí và lịch rảnh — hoặc kể bằng lời, trợ giảng AI gợi ý gia sư phù hợp.'**
  String get onboarding1Body;

  /// No description provided for @onboarding2Title.
  ///
  /// In vi, this message translates to:
  /// **'Học trực tuyến như ngồi cạnh nhau'**
  String get onboarding2Title;

  /// No description provided for @onboarding2Note.
  ///
  /// In vi, this message translates to:
  /// **'Có bảng trắng, có kiểm tra nhanh'**
  String get onboarding2Note;

  /// No description provided for @onboarding2Body.
  ///
  /// In vi, this message translates to:
  /// **'Phòng học video 1-1 hoặc nhóm tới 4 bạn, bảng trắng chung, lời giảng tự chép thành chữ, bấm \"Em chưa hiểu\" là được giải thích lại.'**
  String get onboarding2Body;

  /// No description provided for @onboarding3Title.
  ///
  /// In vi, this message translates to:
  /// **'Trợ giảng AI ngay trên máy của lớp'**
  String get onboarding3Title;

  /// No description provided for @onboarding3Note.
  ///
  /// In vi, this message translates to:
  /// **'Không gửi dữ liệu ra ngoài'**
  String get onboarding3Note;

  /// No description provided for @onboarding3Body.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi bài theo từng bước, chụp bài tập để nhận gợi ý, ôn bằng thẻ ghi nhớ — AI chạy cục bộ, bài làm của em ở lại trong lớp.'**
  String get onboarding3Body;

  /// No description provided for @qnaOpen.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi đáp'**
  String get qnaOpen;

  /// No description provided for @qnaTitle.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi đáp ẩn danh'**
  String get qnaTitle;

  /// No description provided for @qnaLead.
  ///
  /// In vi, this message translates to:
  /// **'Không ai thấy tên em, kể cả gia sư. Thả tim câu em cũng muốn hỏi để đẩy lên đầu.'**
  String get qnaLead;

  /// No description provided for @qnaLeadTutor.
  ///
  /// In vi, this message translates to:
  /// **'Câu hỏi ẩn danh của học viên và khách. Nhiều tim nằm trên; trả lời xong thì đánh dấu để câu xuống cuối.'**
  String get qnaLeadTutor;

  /// No description provided for @qnaLabel.
  ///
  /// In vi, this message translates to:
  /// **'Câu hỏi của em'**
  String get qnaLabel;

  /// No description provided for @qnaHint.
  ///
  /// In vi, this message translates to:
  /// **'VD: Vì sao Δ < 0 thì vô nghiệm?'**
  String get qnaHint;

  /// No description provided for @qnaSend.
  ///
  /// In vi, this message translates to:
  /// **'Gửi câu hỏi'**
  String get qnaSend;

  /// No description provided for @qnaSent.
  ///
  /// In vi, this message translates to:
  /// **'Đã gửi câu hỏi ẩn danh'**
  String get qnaSent;

  /// No description provided for @qnaInvalid.
  ///
  /// In vi, this message translates to:
  /// **'Câu hỏi cần từ 3 đến 200 ký tự.'**
  String get qnaInvalid;

  /// No description provided for @qnaEmpty.
  ///
  /// In vi, this message translates to:
  /// **'Chưa có câu nào. Em hỏi trước nhé!'**
  String get qnaEmpty;

  /// No description provided for @qnaEmptyTutor.
  ///
  /// In vi, this message translates to:
  /// **'Câu hỏi của lớp sẽ hiện ở đây'**
  String get qnaEmptyTutor;

  /// No description provided for @qnaAnswered.
  ///
  /// In vi, this message translates to:
  /// **'Đã trả lời'**
  String get qnaAnswered;

  /// No description provided for @qnaFromGuest.
  ///
  /// In vi, this message translates to:
  /// **'khách'**
  String get qnaFromGuest;

  /// No description provided for @qnaCount.
  ///
  /// In vi, this message translates to:
  /// **'{count} câu'**
  String qnaCount(int count);

  /// No description provided for @qnaLike.
  ///
  /// In vi, this message translates to:
  /// **'Thả tim, đang có {count} tim'**
  String qnaLike(int count);

  /// No description provided for @qnaUnlike.
  ///
  /// In vi, this message translates to:
  /// **'Bỏ tim, đang có {count} tim'**
  String qnaUnlike(int count);

  /// No description provided for @qnaLikes.
  ///
  /// In vi, this message translates to:
  /// **'{count} tim'**
  String qnaLikes(int count);

  /// No description provided for @qnaMarkAnswered.
  ///
  /// In vi, this message translates to:
  /// **'Đánh dấu đã trả lời'**
  String get qnaMarkAnswered;

  /// No description provided for @qnaMarkOpen.
  ///
  /// In vi, this message translates to:
  /// **'Bỏ đánh dấu đã trả lời'**
  String get qnaMarkOpen;

  /// No description provided for @qnaHide.
  ///
  /// In vi, this message translates to:
  /// **'Ẩn câu hỏi'**
  String get qnaHide;

  /// No description provided for @qnaBadge.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi đáp, {count} câu chưa trả lời'**
  String qnaBadge(int count);

  /// No description provided for @pollOpen.
  ///
  /// In vi, this message translates to:
  /// **'Bình chọn'**
  String get pollOpen;

  /// No description provided for @pollTitle.
  ///
  /// In vi, this message translates to:
  /// **'Bình chọn nhanh'**
  String get pollTitle;

  /// No description provided for @pollBadge.
  ///
  /// In vi, this message translates to:
  /// **'Bình chọn, có câu chờ em chọn'**
  String get pollBadge;

  /// No description provided for @pollLeadStudent.
  ///
  /// In vi, this message translates to:
  /// **'Chọn một đáp án. Em đổi được tới khi gia sư đóng bình chọn. Không ai biết em chọn gì.'**
  String get pollLeadStudent;

  /// No description provided for @pollLeadTutor.
  ///
  /// In vi, this message translates to:
  /// **'Hỏi nhanh cả lớp và khách (trang web). Kết quả hiện ngay trên máy chiếu.'**
  String get pollLeadTutor;

  /// No description provided for @pollQuestion.
  ///
  /// In vi, this message translates to:
  /// **'Câu hỏi'**
  String get pollQuestion;

  /// No description provided for @pollQuestionHint.
  ///
  /// In vi, this message translates to:
  /// **'VD: Phương trình x² + 1 = 0 có mấy nghiệm?'**
  String get pollQuestionHint;

  /// No description provided for @pollOption.
  ///
  /// In vi, this message translates to:
  /// **'Lựa chọn {n}'**
  String pollOption(int n);

  /// No description provided for @pollAddOption.
  ///
  /// In vi, this message translates to:
  /// **'Thêm lựa chọn'**
  String get pollAddOption;

  /// No description provided for @pollRemoveOption.
  ///
  /// In vi, this message translates to:
  /// **'Bỏ lựa chọn {n}'**
  String pollRemoveOption(int n);

  /// No description provided for @pollStart.
  ///
  /// In vi, this message translates to:
  /// **'Mở bình chọn'**
  String get pollStart;

  /// No description provided for @pollStartNew.
  ///
  /// In vi, this message translates to:
  /// **'Bình chọn mới'**
  String get pollStartNew;

  /// No description provided for @pollClose.
  ///
  /// In vi, this message translates to:
  /// **'Đóng bình chọn'**
  String get pollClose;

  /// No description provided for @pollClosed.
  ///
  /// In vi, this message translates to:
  /// **'Đã đóng'**
  String get pollClosed;

  /// No description provided for @pollInvalid.
  ///
  /// In vi, this message translates to:
  /// **'Cần câu hỏi 3–120 ký tự và 2–4 lựa chọn khác nhau.'**
  String get pollInvalid;

  /// No description provided for @pollVotes.
  ///
  /// In vi, this message translates to:
  /// **'{count} lượt chọn'**
  String pollVotes(int count);

  /// No description provided for @pollChoose.
  ///
  /// In vi, this message translates to:
  /// **'Chọn {text}'**
  String pollChoose(String text);

  /// No description provided for @pollResult.
  ///
  /// In vi, this message translates to:
  /// **'{text}: {percent}%, {votes} lượt chọn'**
  String pollResult(String text, int percent, int votes);

  /// No description provided for @pollMine.
  ///
  /// In vi, this message translates to:
  /// **'Em chọn'**
  String get pollMine;

  /// No description provided for @pollEmpty.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư chưa mở bình chọn nào'**
  String get pollEmpty;

  /// No description provided for @attendanceTitle.
  ///
  /// In vi, this message translates to:
  /// **'Nhắc treo máy'**
  String get attendanceTitle;

  /// No description provided for @attendanceLead.
  ///
  /// In vi, this message translates to:
  /// **'App báo cho bạn khi học viên vắng mặt quá lâu. Học viên được nhắc trước và biết bạn đang bật.'**
  String get attendanceLead;

  /// No description provided for @attendanceCameraItem.
  ///
  /// In vi, this message translates to:
  /// **'Không có mặt trước camera'**
  String get attendanceCameraItem;

  /// No description provided for @attendanceIdleItem.
  ///
  /// In vi, this message translates to:
  /// **'Không chạm vào màn hình'**
  String get attendanceIdleItem;

  /// No description provided for @attendanceCameraHint.
  ///
  /// In vi, this message translates to:
  /// **'Tính cả khi học viên tắt camera'**
  String get attendanceCameraHint;

  /// No description provided for @attendanceIdleHint.
  ///
  /// In vi, this message translates to:
  /// **'Học viên chỉ ngồi nghe giảng cũng có thể bị nhắc'**
  String get attendanceIdleHint;

  /// No description provided for @attendanceExitItem.
  ///
  /// In vi, this message translates to:
  /// **'Rời khỏi app'**
  String get attendanceExitItem;

  /// No description provided for @attendanceExitHint.
  ///
  /// In vi, this message translates to:
  /// **'Mở app khác hoặc tắt màn hình quá 10 giây'**
  String get attendanceExitHint;

  /// No description provided for @attendanceMinutes.
  ///
  /// In vi, this message translates to:
  /// **'{minutes} phút'**
  String attendanceMinutes(int minutes);

  /// No description provided for @attendanceDecrease.
  ///
  /// In vi, this message translates to:
  /// **'Giảm số phút: {item}'**
  String attendanceDecrease(String item);

  /// No description provided for @attendanceIncrease.
  ///
  /// In vi, this message translates to:
  /// **'Tăng số phút: {item}'**
  String attendanceIncrease(String item);

  /// No description provided for @attendanceStart.
  ///
  /// In vi, this message translates to:
  /// **'Bật nhắc'**
  String get attendanceStart;

  /// No description provided for @attendanceUpdate.
  ///
  /// In vi, this message translates to:
  /// **'Lưu thay đổi'**
  String get attendanceUpdate;

  /// No description provided for @attendanceStop.
  ///
  /// In vi, this message translates to:
  /// **'Tắt nhắc'**
  String get attendanceStop;

  /// No description provided for @attendanceStudents.
  ///
  /// In vi, this message translates to:
  /// **'Học viên lúc này'**
  String get attendanceStudents;

  /// No description provided for @attendanceStatusOk.
  ///
  /// In vi, this message translates to:
  /// **'Đang học'**
  String get attendanceStatusOk;

  /// No description provided for @attendanceStatusAway.
  ///
  /// In vi, this message translates to:
  /// **'Không thấy trước camera {minutes} phút'**
  String attendanceStatusAway(int minutes);

  /// No description provided for @attendanceStatusCamOff.
  ///
  /// In vi, this message translates to:
  /// **'Đang tắt camera, không thấy {minutes} phút'**
  String attendanceStatusCamOff(int minutes);

  /// No description provided for @attendanceStatusIdle.
  ///
  /// In vi, this message translates to:
  /// **'Không chạm màn hình {minutes} phút'**
  String attendanceStatusIdle(int minutes);

  /// No description provided for @attendanceStatusLeftNow.
  ///
  /// In vi, this message translates to:
  /// **'Vừa rời khỏi app'**
  String get attendanceStatusLeftNow;

  /// No description provided for @attendanceStatusLeft.
  ///
  /// In vi, this message translates to:
  /// **'Rời khỏi app {minutes} phút'**
  String attendanceStatusLeft(int minutes);

  /// No description provided for @attendanceStatusUnavailable.
  ///
  /// In vi, this message translates to:
  /// **'Máy học viên không nhận diện được khuôn mặt'**
  String get attendanceStatusUnavailable;

  /// No description provided for @attendanceStatusWaiting.
  ///
  /// In vi, this message translates to:
  /// **'Chưa nhận được tín hiệu'**
  String get attendanceStatusWaiting;

  /// No description provided for @attendanceStatusStale.
  ///
  /// In vi, this message translates to:
  /// **'Mất tín hiệu từ máy học viên'**
  String get attendanceStatusStale;

  /// No description provided for @attendanceStatusAbsent.
  ///
  /// In vi, this message translates to:
  /// **'Không có trong lớp'**
  String get attendanceStatusAbsent;

  /// No description provided for @attendanceWebNote.
  ///
  /// In vi, this message translates to:
  /// **'Học viên học trên trang web chưa gửi được tín hiệu này.'**
  String get attendanceWebNote;

  /// No description provided for @attendanceAlertOne.
  ///
  /// In vi, this message translates to:
  /// **'{name} có thể đang treo máy'**
  String attendanceAlertOne(String name);

  /// No description provided for @attendanceAlertMany.
  ///
  /// In vi, this message translates to:
  /// **'{count} học viên có thể đang treo máy'**
  String attendanceAlertMany(int count);

  /// No description provided for @attendanceAlertView.
  ///
  /// In vi, this message translates to:
  /// **'Xem'**
  String get attendanceAlertView;

  /// No description provided for @attendanceAlertHide.
  ///
  /// In vi, this message translates to:
  /// **'Ẩn cảnh báo treo máy'**
  String get attendanceAlertHide;

  /// No description provided for @attendanceNoticeTitle.
  ///
  /// In vi, this message translates to:
  /// **'Gia sư đã bật nhắc treo máy'**
  String get attendanceNoticeTitle;

  /// No description provided for @attendanceNoticeBoth.
  ///
  /// In vi, this message translates to:
  /// **'Vắng mặt trước camera {camera} phút hoặc không chạm màn hình {idle} phút thì gia sư được báo.'**
  String attendanceNoticeBoth(int camera, int idle);

  /// No description provided for @attendanceNoticeCamera.
  ///
  /// In vi, this message translates to:
  /// **'Vắng mặt trước camera {camera} phút thì gia sư được báo.'**
  String attendanceNoticeCamera(int camera);

  /// No description provided for @attendanceNoticeIdle.
  ///
  /// In vi, this message translates to:
  /// **'Không chạm màn hình {idle} phút thì gia sư được báo.'**
  String attendanceNoticeIdle(int idle);

  /// No description provided for @attendanceNoticeExit.
  ///
  /// In vi, this message translates to:
  /// **'Rời khỏi app quá 10 giây thì gia sư cũng được báo.'**
  String get attendanceNoticeExit;

  /// No description provided for @attendanceNoticePrivacy.
  ///
  /// In vi, this message translates to:
  /// **'App nhận diện khuôn mặt ngay trên máy em, không gửi hay lưu ảnh.'**
  String get attendanceNoticePrivacy;

  /// No description provided for @attendanceNoticeOk.
  ///
  /// In vi, this message translates to:
  /// **'Em biết rồi'**
  String get attendanceNoticeOk;

  /// No description provided for @attendancePromptIdleTitle.
  ///
  /// In vi, this message translates to:
  /// **'Em còn ở đó không?'**
  String get attendancePromptIdleTitle;

  /// No description provided for @attendancePromptIdleBody.
  ///
  /// In vi, this message translates to:
  /// **'Chạm vào màn hình để gia sư biết em vẫn đang học.'**
  String get attendancePromptIdleBody;

  /// No description provided for @attendancePromptIdleAction.
  ///
  /// In vi, this message translates to:
  /// **'Em vẫn đang học'**
  String get attendancePromptIdleAction;

  /// No description provided for @attendancePromptAwayTitle.
  ///
  /// In vi, this message translates to:
  /// **'Không thấy em trong khung hình'**
  String get attendancePromptAwayTitle;

  /// No description provided for @attendancePromptAwayBody.
  ///
  /// In vi, this message translates to:
  /// **'Ngồi lại trước camera nhé, lời nhắc sẽ tự tắt.'**
  String get attendancePromptAwayBody;

  /// No description provided for @attendancePromptCamOffTitle.
  ///
  /// In vi, this message translates to:
  /// **'Camera của em đang tắt'**
  String get attendancePromptCamOffTitle;

  /// No description provided for @attendancePromptCamOffBody.
  ///
  /// In vi, this message translates to:
  /// **'Bật camera để gia sư biết em vẫn đang học.'**
  String get attendancePromptCamOffBody;

  /// No description provided for @attendancePromptCamOffAction.
  ///
  /// In vi, this message translates to:
  /// **'Bật camera'**
  String get attendancePromptCamOffAction;

  /// No description provided for @guestInvitePresent.
  ///
  /// In vi, this message translates to:
  /// **'Màn trình chiếu (mở trên máy tính nối máy chiếu):'**
  String get guestInvitePresent;

  /// No description provided for @badgeUnlockTitle.
  ///
  /// In vi, this message translates to:
  /// **'Mở khoá huy hiệu mới!'**
  String get badgeUnlockTitle;

  /// No description provided for @badgeUnlockMore.
  ///
  /// In vi, this message translates to:
  /// **'và {count} huy hiệu khác — xem trong lưới bên dưới.'**
  String badgeUnlockMore(int count);

  /// No description provided for @badgeUnlockOk.
  ///
  /// In vi, this message translates to:
  /// **'Tuyệt!'**
  String get badgeUnlockOk;

  /// No description provided for @badgeUnlockSemantics.
  ///
  /// In vi, this message translates to:
  /// **'Mở khoá huy hiệu {name}'**
  String badgeUnlockSemantics(String name);

  /// No description provided for @focusStreakUp.
  ///
  /// In vi, this message translates to:
  /// **'Chuỗi {days} ngày học!'**
  String focusStreakUp(int days);

  /// No description provided for @focusStreakMilestone.
  ///
  /// In vi, this message translates to:
  /// **'Mốc mới!'**
  String get focusStreakMilestone;

  /// No description provided for @focusStreakStart.
  ///
  /// In vi, this message translates to:
  /// **'Ngày đầu của chuỗi mới'**
  String get focusStreakStart;

  /// No description provided for @focusStreakNext.
  ///
  /// In vi, this message translates to:
  /// **'Mai học tiếp để giữ lửa nhé.'**
  String get focusStreakNext;

  /// No description provided for @classroomMathSymbols.
  ///
  /// In vi, this message translates to:
  /// **'Ký hiệu toán'**
  String get classroomMathSymbols;

  /// No description provided for @classroomMathInsert.
  ///
  /// In vi, this message translates to:
  /// **'Chèn {symbol}'**
  String classroomMathInsert(String symbol);

  /// No description provided for @classroomMathHint.
  ///
  /// In vi, this message translates to:
  /// **'Gõ x^2 thành x², x1 thành x₁'**
  String get classroomMathHint;

  /// No description provided for @classroomMathPreview.
  ///
  /// In vi, this message translates to:
  /// **'Lên bảng: {text}'**
  String classroomMathPreview(String text);
}

class _AppStringsDelegate extends LocalizationsDelegate<AppStrings> {
  const _AppStringsDelegate();

  @override
  Future<AppStrings> load(Locale locale) {
    return SynchronousFuture<AppStrings>(lookupAppStrings(locale));
  }

  @override
  bool isSupported(Locale locale) =>
      <String>['vi'].contains(locale.languageCode);

  @override
  bool shouldReload(_AppStringsDelegate old) => false;
}

AppStrings lookupAppStrings(Locale locale) {
  // Lookup logic when only language code is specified.
  switch (locale.languageCode) {
    case 'vi':
      return AppStringsVi();
  }

  throw FlutterError(
    'AppStrings.delegate failed to load unsupported locale "$locale". This is likely '
    'an issue with the localizations generation tool. Please file an issue '
    'on GitHub with a reproducible sample app and the gen-l10n configuration '
    'that was used.',
  );
}
