import 'package:tutorplatform/core/error/error_messages.dart';

/// Câu tiếng Việt cho lỗi của trợ giảng: hoặc `AppException` (trước khi mở
/// luồng) hoặc mã `ai.*` dạng chuỗi (sự kiện `error` giữa chừng).
String aiErrorMessage(Object error) {
  if (error is String) return errorCodeMessages[error] ?? ErrorMessages.generic;
  return errorMessage(error);
}
