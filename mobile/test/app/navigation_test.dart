import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/navigation.dart';
import 'package:tutorplatform/app/router.dart';

import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

TestBackend _backend() => TestBackend(refreshToken: 'rt')
  ..refreshHandler = ((o) => jsonBody(authJson()))
  ..on('GET /api/notifications', (o) => jsonBody(paged(const [])))
  ..on('GET /api/notifications/unread-count', (_) => jsonBody({'count': 0}))
  ..on('GET /api/bookings', (_) => jsonBody(paged(const [])))
  ..on(
    'GET /api/wallet',
    (_) => jsonBody({'available': 1000, 'escrow': 0, 'withdrawalHold': 0}),
  )
  ..on('GET /api/wallet/transactions', (_) => jsonBody(paged(const [])));

void main() {
  test('isShellLocation: chỉ đúng với gốc các tab', () {
    expect(isShellLocation('/vi'), isTrue);
    expect(isShellLocation('/tin-nhan'), isTrue);
    expect(isShellLocation('/hoc-vien/lich-hoc?x=1'), isTrue);
    expect(isShellLocation('/vi/rut-tien'), isFalse);
    expect(isShellLocation('/tin-nhan/c-1'), isFalse);
    expect(isShellLocation('/thong-bao'), isFalse);
  });

  testApp('openLocation tới tab từ màn thông báo ⇒ chuyển tab, không crash', (
    tester,
  ) async {
    final c = await pumpApp(tester, backend: _backend(), location: '/');
    final router = c.read(routerProvider);
    openLocation<void>(router, '/thong-bao').ignore();
    await pumpFrames(tester);
    openLocation<void>(router, '/vi').ignore();
    await pumpFrames(tester);
    expect(tester.takeException(), isNull);
    expect(currentLocation(c), '/vi');
  });

  testApp('openLocation trùng màn đang mở ⇒ không chồng thêm bản sao', (
    tester,
  ) async {
    final c = await pumpApp(tester, backend: _backend(), location: '/');
    final router = c.read(routerProvider);
    openLocation<void>(router, '/thong-bao').ignore();
    await pumpFrames(tester);
    openLocation<void>(router, '/thong-bao').ignore();
    await pumpFrames(tester);
    expect(tester.takeException(), isNull);
    router.pop();
    await pumpFrames(tester);
    expect(currentLocation(c), '/');
  });
}
