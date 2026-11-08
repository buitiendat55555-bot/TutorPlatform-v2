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
  /// **'TutorPlatform'**
  String get appName;

  /// No description provided for @homeTagline.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư phù hợp, đặt lịch và học cùng trợ giảng AI chạy ngay trên máy của bạn.'**
  String get homeTagline;

  /// No description provided for @homeFindTutor.
  ///
  /// In vi, this message translates to:
  /// **'Tìm gia sư'**
  String get homeFindTutor;

  /// No description provided for @homeComingSoon.
  ///
  /// In vi, this message translates to:
  /// **'Tính năng tìm gia sư đang được xây dựng.'**
  String get homeComingSoon;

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
  /// **'Các thao tác quản trị chưa có trên ứng dụng di động. Hãy mở trang web TutorPlatform trên máy tính.'**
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
  /// **'Miễn phí. Bạn cần xác nhận email trước khi đăng nhập.'**
  String get registerDescription;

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
