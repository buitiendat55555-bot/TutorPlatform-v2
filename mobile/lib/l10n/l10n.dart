import 'package:flutter/widgets.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

export 'package:tutorplatform/l10n/generated/app_strings.dart';

/// `context.l10n.loginTitle` thay cho `AppStrings.of(context)`.
extension AppStringsContext on BuildContext {
  AppStrings get l10n => AppStrings.of(this);
}

/// Tra chuỗi theo chỉ số/mã (ARB không có khoá động).
extension AppStringsLookup on AppStrings {
  /// 0 = Chủ nhật … 6 = Thứ bảy.
  String dayLong(int weekday) => switch (weekday) {
    0 => dayLong0,
    1 => dayLong1,
    2 => dayLong2,
    3 => dayLong3,
    4 => dayLong4,
    5 => dayLong5,
    _ => dayLong6,
  };

  String dayShort(int weekday) => switch (weekday) {
    0 => dayShort0,
    1 => dayShort1,
    2 => dayShort2,
    3 => dayShort3,
    4 => dayShort4,
    5 => dayShort5,
    _ => dayShort6,
  };

  /// Lý do thất bại theo mã phản hồi VNPay; `null` nếu không có bản dịch.
  String? paymentResponse(String? code) => switch (code) {
    '24' => paymentResponse24,
    '11' => paymentResponse11,
    '51' => paymentResponse51,
    '65' => paymentResponse65,
    '75' => paymentResponse75,
    '79' => paymentResponse79,
    _ => null,
  };
}
