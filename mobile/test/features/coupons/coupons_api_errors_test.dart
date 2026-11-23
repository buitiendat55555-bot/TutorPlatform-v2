import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/coupons/data/coupons_api.dart';

import '../../support/fake_http.dart';

CouponsApi _api(FakeAdapter adapter) => CouponsApi(
  Dio(BaseOptions(baseUrl: 'http://api.test'))..httpClientAdapter = adapter,
);

void main() {
  group('CouponsApi.validate: biên và lỗi', () {
    test('không truyền amount => body chỉ có code', () async {
      final adapter = FakeAdapter(
        (_) => jsonBody({
          'valid': true,
          'code': 'ABC',
          'kind': 'Fixed',
          'value': 5000,
          'discountAmount': 5000,
          'finalAmount': 0,
          'reason': null,
          'message': null,
        }),
      );
      await _api(adapter).validate('ABC');
      expect(adapter.requests.single.data, {'code': 'ABC'});
    });

    test('200 valid=false => trả lý do, không ném lỗi', () async {
      final adapter = FakeAdapter(
        (_) => jsonBody({
          'valid': false,
          'code': 'ABC',
          'kind': null,
          'value': null,
          'discountAmount': 0,
          'finalAmount': 100000,
          'reason': 'Expired',
          'message': 'Mã đã hết hạn.',
        }),
      );
      final r = await _api(adapter).validate('ABC', amount: 100000);
      expect(r.valid, isFalse);
      expect(r.discountAmount, 0);
      expect(r.finalAmount, 100000);
    });

    test('429 => AppException status 429 và thông điệp quá nhanh', () async {
      final adapter = FakeAdapter((_) => problemBody(429));
      await expectLater(
        _api(adapter).validate('ABC'),
        throwsA(
          isA<AppException>()
              .having((e) => e.status, 'status', 429)
              .having(errorMessage, 'message', ErrorMessages.tooManyRequests),
        ),
      );
    });

    test('mất mạng => isNetworkError', () async {
      final adapter = FakeAdapter((o) => throw connectionError(o));
      await expectLater(
        _api(adapter).validate('ABC'),
        throwsA(
          isA<AppException>().having((e) => e.isNetworkError, 'net', true),
        ),
      );
    });

    test('403 (gia sư gọi) => AppException status 403', () async {
      final adapter = FakeAdapter((_) => problemBody(403));
      await expectLater(
        _api(adapter).validate('ABC'),
        throwsA(isA<AppException>().having((e) => e.status, 'status', 403)),
      );
    });
  });
}
