import 'package:dio/dio.dart';

/// Lỗi thống nhất cho mọi lời gọi API, dựng từ ProblemDetails (RFC 9457) của
/// backend. `code` là extension mã nghiệp vụ (vd. `booking.slot_taken`),
/// `errors` là lỗi theo trường của ValidationProblemDetails.
/// `status == 0` nghĩa là lỗi mạng/timeout (không tới được máy chủ).
class AppException implements Exception {
  const new({
    required this.status,
    this.code,
    this.title,
    this.detail,
    this.errors,
    this.traceId,
    this.retryAfter,
    this.cause,
  });

  /// Lỗi mạng: không có phản hồi từ máy chủ.
  const new network([this.cause])
    : status = 0,
      code = null,
      title = null,
      detail = null,
      errors = null,
      traceId = null,
      retryAfter = null;

  /// Đổi bất kỳ lỗi nào (DioException, AppException, lỗi khác) thành
  /// [AppException]. Không bao giờ ném.
  factory from(Object error) {
    if (error is AppException) return error;
    if (error is DioException) {
      final inner = error.error;
      if (inner is AppException) return inner;
      final response = error.response;
      if (response == null) return AppException.network(error);
      return AppException.fromResponse(response);
    }
    return AppException(status: -1, cause: error);
  }

  /// Đọc phản hồi lỗi; body không phải JSON thì vẫn trả về status.
  factory fromResponse(Response<dynamic> response) {
    final data = response.data;
    final problem = data is Map
        ? data.cast<String, Object?>()
        : const <String, Object?>{};
    return AppException(
      status: response.statusCode ?? -1,
      code: _asString(problem['code']),
      title: _asString(problem['title']),
      detail: _asString(problem['detail']),
      errors: _asErrors(problem['errors']),
      traceId: _asString(problem['traceId']),
      retryAfter: parseRetryAfter(response.headers.value('retry-after')),
    );
  }

  final int status;
  final String? code;
  final String? title;
  final String? detail;
  final Map<String, List<String>>? errors;
  final String? traceId;

  /// Thời gian server yêu cầu chờ (header `Retry-After`).
  final Duration? retryAfter;
  final Object? cause;

  bool get isNetworkError => status == 0;

  /// `Retry-After`: số giây hoặc ngày HTTP; không hợp lệ ⇒ null.
  static Duration? parseRetryAfter(String? value, {DateTime? now}) {
    final text = value?.trim();
    if (text == null || text.isEmpty) return null;
    final seconds = int.tryParse(text);
    if (seconds != null) return Duration(seconds: seconds);
    try {
      final at = HttpDateParser.parse(text);
      final diff = at.difference(now ?? DateTime.now().toUtc());
      return diff.isNegative ? Duration.zero : diff;
    } on FormatException {
      return null;
    }
  }

  static String? _asString(Object? v) => v is String && v.isNotEmpty ? v : null;

  static Map<String, List<String>>? _asErrors(Object? v) {
    if (v is! Map) return null;
    final out = <String, List<String>>{};
    v.forEach((key, value) {
      if (key is String && value is List) {
        out[key] = value.whereType<String>().toList();
      }
    });
    return out.isEmpty ? null : out;
  }

  /// Lỗi của một trường form. Khoá ASP.NET là PascalCase (`Email`), so khớp
  /// không phân biệt hoa/thường.
  String? fieldError(String field) {
    final map = errors;
    if (map == null) return null;
    for (final entry in map.entries) {
      if (entry.key.toLowerCase() == field.toLowerCase() &&
          entry.value.isNotEmpty) {
        return entry.value.first;
      }
    }
    return null;
  }

  @override
  String toString() => 'AppException($status, $code, $title)';
}

/// Parser ngày HTTP (RFC 7231 IMF-fixdate) tối thiểu cho `Retry-After`.
abstract final class HttpDateParser {
  static DateTime parse(String input) {
    // Ví dụ: "Wed, 21 Oct 2015 07:28:00 GMT".
    final m = RegExp(
      r'^\w{3}, (\d{2}) (\w{3}) (\d{4}) (\d{2}):(\d{2}):(\d{2}) GMT$',
    ).firstMatch(input);
    if (m == null) throw FormatException('Ngày HTTP không hợp lệ', input);
    const months = [
      'Jan',
      'Feb',
      'Mar',
      'Apr',
      'May',
      'Jun',
      'Jul',
      'Aug',
      'Sep',
      'Oct',
      'Nov',
      'Dec',
    ];
    final month = months.indexOf(m.group(2)!) + 1;
    if (month == 0) throw FormatException('Tháng không hợp lệ', input);
    return DateTime.utc(
      int.parse(m.group(3)!),
      month,
      int.parse(m.group(1)!),
      int.parse(m.group(4)!),
      int.parse(m.group(5)!),
      int.parse(m.group(6)!),
    );
  }
}
