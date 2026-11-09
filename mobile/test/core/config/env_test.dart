import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/config/env.dart';

void main() {
  // Test chạy không có --dart-define=API_BASE_URL nên nhận giá trị mặc định:
  // máy host nhìn từ Android emulator, cổng API 5080.
  test('apiBaseUrl mặc định là http://10.0.2.2:5080', () {
    expect(apiBaseUrl, 'http://10.0.2.2:5080');
  });

  group('validateApiBaseUrl', () {
    test('release + http => dừng sớm với lỗi rõ', () {
      expect(
        () => validateApiBaseUrl('http://api.vidu.vn', release: true),
        throwsA(
          isA<StateError>().having(
            (e) => e.message,
            'message',
            contains('https'),
          ),
        ),
      );
    });

    test('release + https => chấp nhận', () {
      expect(
        validateApiBaseUrl('https://api.vidu.vn', release: true),
        'https://api.vidu.vn',
      );
    });

    test('debug cho phép http (emulator)', () {
      expect(
        validateApiBaseUrl('http://10.0.2.2:5080', release: false),
        'http://10.0.2.2:5080',
      );
    });

    test('URL rác bị từ chối', () {
      expect(
        () => validateApiBaseUrl('api', release: false),
        throwsA(isA<StateError>()),
      );
    });
  });
}
