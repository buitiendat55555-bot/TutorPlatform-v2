import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/config/env.dart';

void main() {
  // Test chạy không có --dart-define=API_BASE_URL nên nhận giá trị mặc định:
  // máy host nhìn từ Android emulator, cổng API 5080.
  test('apiBaseUrl mặc định là http://10.0.2.2:5080', () {
    expect(apiBaseUrl, 'http://10.0.2.2:5080');
  });
}
