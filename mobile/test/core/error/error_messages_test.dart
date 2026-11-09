import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';

void main() {
  test('mã nghiệp vụ có trong bảng => câu tiếng Việt', () {
    expect(
      errorMessage(
        const AppException(status: 401, code: 'auth.invalid_credentials'),
      ),
      'Email hoặc mật khẩu không đúng.',
    );
    expect(
      errorMessage(const AppException(status: 409, code: 'booking.slot_taken')),
      contains('vừa có người đặt'),
    );
  });

  test('lỗi mạng', () {
    expect(errorMessage(const AppException.network()), ErrorMessages.network);
    expect(
      errorMessage(
        DioException(
          requestOptions: RequestOptions(path: '/x'),
          type: DioExceptionType.receiveTimeout,
        ),
      ),
      ErrorMessages.network,
    );
  });

  test('5xx dùng câu chung, không lộ chi tiết server', () {
    expect(
      errorMessage(
        const AppException(status: 500, detail: 'NullReference at ...'),
      ),
      ErrorMessages.server,
    );
  });

  test('429 => thao tác quá nhanh', () {
    expect(
      errorMessage(const AppException(status: 429)),
      ErrorMessages.tooManyRequests,
    );
  });

  test('4xx chưa có trong bảng dùng detail của server', () {
    expect(
      errorMessage(
        const AppException(status: 400, code: 'x.unknown', detail: 'Chi tiết'),
      ),
      'Chi tiết',
    );
  });

  test('theo mã HTTP khi không có gì khác', () {
    expect(
      errorMessage(const AppException(status: 403)),
      ErrorMessages.forbidden,
    );
    expect(
      errorMessage(const AppException(status: 404)),
      ErrorMessages.notFound,
    );
    expect(
      errorMessage(const AppException(status: 400)),
      ErrorMessages.validation,
    );
    expect(errorMessage(StateError('x')), ErrorMessages.generic);
  });

  test('bảng mã bao phủ các mã backend dùng cho xác thực', () {
    for (final code in const [
      'auth.email_taken',
      'auth.email_not_confirmed',
      'auth.locked_out',
      'auth.invalid_refresh_token',
      'wallet.insufficient_funds',
      'payment.booking_expired',
    ]) {
      expect(errorCodeMessages, contains(code));
    }
  });
}
