import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

/// Loại lỗi AI chấm sơ bộ. AI ngoại tuyến/hết lượt không phải lỗi hỏng: UI
/// hiện dải cảnh báo nhẹ và phần còn lại của màn vẫn dùng bình thường.
enum AiFailureKind { offline, quota, error }

class AiFailure {
  const new(this.kind, this.message);

  final AiFailureKind kind;
  final String message;
}

AiFailure aiFailure(Object error, AppStrings l10n) {
  final e = AppException.from(error);
  switch (e.code) {
    case 'ai.disabled':
      return AiFailure(AiFailureKind.offline, l10n.assignmentsAiDisabledBody);
    case 'ai.unavailable':
      return AiFailure(AiFailureKind.offline, l10n.assignmentsAiOfflineBody);
    case 'ai.quota_exceeded':
      return AiFailure(AiFailureKind.quota, l10n.assignmentsAiQuotaBody);
    case 'ai.invalid_output':
      return AiFailure(AiFailureKind.error, l10n.assignmentsAiInvalidOutput);
  }
  if (e.status == 503 && e.code == null) {
    return AiFailure(AiFailureKind.offline, l10n.assignmentsAiOfflineBody);
  }
  return AiFailure(AiFailureKind.error, errorMessage(error));
}
