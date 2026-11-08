import 'package:flutter/widgets.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

export 'package:tutorplatform/l10n/generated/app_strings.dart';

/// `context.l10n.loginTitle` thay cho `AppStrings.of(context)`.
extension AppStringsContext on BuildContext {
  AppStrings get l10n => AppStrings.of(this);
}
