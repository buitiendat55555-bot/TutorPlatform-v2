import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';

final RegExp _hubException = RegExp(r'HubException:\s*([A-Za-z0-9_.]+)');
final RegExp _closed = RegExp(
  'connection (being )?closed|connection was stopped|not in the .?Connected',
  caseSensitive: false,
);

const String realtimeNotConnected =
    'Đang mất kết nối. Tin sẽ được gửi qua đường dự phòng, bạn thử lại nhé.';
const String realtimeInterrupted =
    'Kết nối bị gián đoạn khi đang gửi. Bạn thử lại nhé.';

/// Mã lỗi của `HubException` (thông điệp chỉ chứa mã), hoặc mã nghiệp vụ của
/// lỗi REST. `null` nếu không nhận dạng được.
String? realtimeErrorCode(Object error) {
  if (error is AppException) return error.code;
  final match = _hubException.firstMatch(error.toString());
  if (match != null) return match.group(1);
  // Dự phòng: thông điệp có chứa mã đã biết.
  for (final code in errorCodeMessages.keys) {
    if (error.toString().contains(code)) return code;
  }
  return null;
}

/// Hội thoại không tồn tại hoặc không phải thành viên (hub hoặc REST 404).
bool isConversationNotFound(Object error) {
  if (error is AppException && error.status == 404) return true;
  return realtimeErrorCode(error) == 'chat.conversation_not_found';
}

/// Câu tiếng Việt cho lỗi realtime (hub hoặc REST dự phòng).
String realtimeErrorMessage(Object error) {
  if (error is HubNotConnectedException) return realtimeNotConnected;
  if (error is AppException) return errorMessage(error);
  final code = realtimeErrorCode(error);
  if (code == 'validation_failed') return ErrorMessages.validation;
  if (code != null) {
    final byCode = errorCodeMessages[code];
    if (byCode != null) return byCode;
  }
  if (_closed.hasMatch(error.toString())) return realtimeInterrupted;
  return ErrorMessages.generic;
}
