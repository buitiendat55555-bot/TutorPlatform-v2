import 'package:tutorplatform/l10n/l10n.dart';

/// Quy tắc kiểm tra phía client, khớp backend (AuthValidationRules + Identity):
/// email ≤ 256, mật khẩu 8–128 có chữ số. Server vẫn là nguồn sự thật.
class AuthValidators {
  const new(this.l10n);

  final AppStrings l10n;

  static final _email = RegExp(r'^[^\s@]+@[^\s@]+\.[^\s@]+$');

  String? email(String? value) {
    final v = value?.trim() ?? '';
    if (v.isEmpty) return l10n.validationEmailRequired;
    if (v.length > 256 || !_email.hasMatch(v)) {
      return l10n.validationEmailInvalid;
    }
    return null;
  }

  /// Mật khẩu khi đăng nhập: chỉ cần có nhập.
  String? requiredPassword(String? value) {
    final v = value ?? '';
    if (v.isEmpty) return l10n.validationPasswordRequired;
    if (v.length > 128) return l10n.validationPasswordMax;
    return null;
  }

  /// Mật khẩu mới khi đăng ký.
  String? newPassword(String? value) {
    final v = value ?? '';
    if (v.isEmpty) return l10n.validationPasswordRequired;
    if (v.length < 8) return l10n.validationPasswordMin;
    if (v.length > 128) return l10n.validationPasswordMax;
    if (!RegExp(r'\d').hasMatch(v)) return l10n.validationPasswordDigit;
    return null;
  }

  String? fullName(String? value) {
    final length = value?.trim().length ?? 0;
    if (length < 2 || length > 100) return l10n.validationFullNameLength;
    return null;
  }
}
