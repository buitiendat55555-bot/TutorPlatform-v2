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

    group('bản release thử LAN (Đợt 13)', () {
      test('http tới IP nội bộ được chấp nhận', () {
        for (final ok in [
          'http://192.168.1.7:5081',
          'http://10.12.95.67:5081',
          'http://172.20.0.5:5081',
          'http://10.0.2.2:5081',
        ]) {
          expect(
            validateApiBaseUrl(ok, release: true, lanTest: true),
            ok,
            reason: ok,
          );
        }
      });

      test('http tới host công khai vẫn bị chặn dù bật LAN_TEST', () {
        for (final bad in [
          'http://api.vidu.vn',
          'http://8.8.8.8:5081',
          'http://172.32.0.1',
          'http://192.169.1.1',
          'http://192.168.1.7.evil.vn',
        ]) {
          expect(
            () => validateApiBaseUrl(bad, release: true, lanTest: true),
            throwsA(isA<StateError>()),
            reason: bad,
          );
        }
      });

      test('không bật LAN_TEST thì release vẫn bắt buộc https', () {
        expect(
          () => validateApiBaseUrl('http://192.168.1.7:5081', release: true),
          throwsA(isA<StateError>()),
        );
      });
    });
  });
}
