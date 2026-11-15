import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/config/data/config_providers.dart';
import 'package:tutorplatform/features/config/data/public_config.dart';

import '../../support/fake_http.dart';
import '../../support/test_backend.dart';

const Map<String, Object> _json = {
  'paymentTimeoutMinutes': 30,
  'freeCancellationHours': 12,
  'disputeWindowHours': 48,
  'classroomJoinBeforeMinutes': 5,
  'classroomJoinAfterMinutes': 60,
  'timeZone': 'Asia/Ho_Chi_Minh',
};

ProviderContainer _container(TestBackend b) {
  final c = ProviderContainer(overrides: b.overrides);
  addTearDown(c.dispose);
  return c;
}

void main() {
  test('đọc PublicConfigDto và suy ra cửa sổ vào lớp', () {
    final cfg = PublicConfig.fromJson(_json);
    expect(cfg.paymentTimeoutMinutes, 30);
    expect(cfg.joinBefore, const Duration(minutes: 5));
    expect(cfg.joinAfter, const Duration(minutes: 60));
  });

  test('GET /api/config công khai: dùng giá trị của server', () async {
    final b = TestBackend()..on('GET /api/config', (_) => jsonBody(_json));
    final c = _container(b);
    final cfg = await c.read(publicConfigProvider.future);
    expect(cfg.freeCancellationHours, 12);
    expect(c.read(policyProvider).disputeWindowHours, 48);
    // Không gửi Authorization (endpoint công khai).
    expect(b.api.requests.single.headers['Authorization'], isNull);
  });

  test('lỗi server/offline ⇒ rơi về giá trị mặc định, không ném', () async {
    final b = TestBackend()
      ..on('GET /api/config', (_) => problemBody(500, title: 'boom'));
    final c = _container(b);
    expect(await c.read(publicConfigProvider.future), PublicConfig.fallback);
    // Chưa tải xong cũng dùng được ngay.
    expect(_container(TestBackend()).read(policyProvider), isNotNull);
  });
}
