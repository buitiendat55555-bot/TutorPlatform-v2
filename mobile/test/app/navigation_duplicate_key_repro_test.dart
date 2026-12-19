import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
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
  // Tệp riêng: cây Navigator sập để lại trạng thái hỏng cho test sau.
  testApp('TÁI HIỆN: push một tab của khung khi khung đã mở ⇒ Navigator sập', (
    tester,
  ) async {
    final c = await pumpApp(tester, backend: _backend(), location: '/');
    final router = c.read(routerProvider);
    router.push('/thong-bao').ignore();
    await pumpFrames(tester);
    // Trên máy thật: `!keyReservation.contains(key)`; trong test có thể là
    // assert dây chuyền khác của cùng cây Navigator bị trùng khoá.
    final errors = <FlutterErrorDetails>[];
    final previous = FlutterError.onError;
    FlutterError.onError = errors.add;
    try {
      router.push('/vi').ignore();
      await pumpFrames(tester);
      // Tháo cây trong lúc vẫn bắt lỗi: lỗi dây chuyền nổ khi huỷ Navigator.
      await tester.pumpWidget(const SizedBox());
    } finally {
      FlutterError.onError = previous;
    }
    expect(errors, isNotEmpty);
  });
}
