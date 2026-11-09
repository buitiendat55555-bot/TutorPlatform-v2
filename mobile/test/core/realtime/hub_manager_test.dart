import 'dart:async';

import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_manager.dart';

import '../../support/fake_hub.dart';

Future<void> _settle(WidgetTester tester, [Duration d = Duration.zero]) async {
  await tester.pump(d);
  await tester.pump();
}

void main() {
  late FakeHubFactory hubs;
  late int tokenCalls;
  late HubManager manager;

  setUp(() {
    hubs = FakeHubFactory();
    tokenCalls = 0;
    manager = HubManager(
      factory: hubs.call,
      accessToken: () async => 'token-${++tokenCalls}',
    );
  });

  tearDown(() => manager.stopAll());

  testWidgets('acquire mở kết nối lười, hỏi token mới mỗi lần bắt tay', (
    tester,
  ) async {
    expect(hubs.created, 0);
    final release = manager.acquire(HubName.notifications);
    await _settle(tester);
    final hub = hubs.of(HubName.notifications);
    expect(hub.startCount, 1);
    expect(hub.tokensUsed, ['token-1']);
    expect(manager.statusOf(HubName.notifications), HubStatus.connected);
    expect(manager.isConnected(HubName.notifications), isTrue);
    release();
    await _settle(tester, const Duration(seconds: 2));
  });

  testWidgets('hai người dùng chung một kết nối; nhả hết ⇒ ngắt sau 1 giây', (
    tester,
  ) async {
    final a = manager.acquire(HubName.chat);
    final b = manager.acquire(HubName.chat);
    await _settle(tester);
    expect(hubs.created, 1);
    a();
    await _settle(tester, const Duration(seconds: 2));
    expect(hubs.of(HubName.chat).stopCount, 0);
    b();
    await _settle(tester, const Duration(milliseconds: 500));
    expect(hubs.of(HubName.chat).stopCount, 0);
    await _settle(tester, const Duration(seconds: 1));
    expect(hubs.of(HubName.chat).stopCount, 1);
    expect(manager.statusOf(HubName.chat), HubStatus.idle);
  });

  testWidgets('pauseAll giữa lúc bắt tay ⇒ kết nối vừa mở bị đóng lại', (
    tester,
  ) async {
    final gate = Completer<String>();
    final hubs2 = FakeHubFactory();
    final m = HubManager(factory: hubs2.call, accessToken: () => gate.future);
    final release = m.acquire(HubName.chat);
    await _settle(tester);
    m.pauseAll();
    gate.complete('t');
    await _settle(tester);
    expect(hubs2.of(HubName.chat).state, HubLinkState.disconnected);
    release();
    await _settle(tester, const Duration(seconds: 2));
    m.stopAll();
  });

  testWidgets('bắt tay lần đầu lỗi ⇒ tự thử lại', (tester) async {
    final hub = (hubs.call(HubName.chat, () async => 'x') as FakeHub)
      ..failNextStart = Exception('mạng');
    final m = HubManager(
      factory: (name, token) => hub,
      accessToken: () async => 't',
    );
    final release = m.acquire(HubName.chat);
    await _settle(tester);
    expect(hub.startCount, 2);
    expect(m.statusOf(HubName.chat), HubStatus.connected);
    release();
    m.stopAll();
  });

  testWidgets('server đóng vì token hết hạn ⇒ start() lại bằng token mới', (
    tester,
  ) async {
    final reconnects = <HubName>[];
    final sub = manager.reconnects.listen(reconnects.add);
    final release = manager.acquire(HubName.notifications);
    await _settle(tester);
    final hub = hubs.of(HubName.notifications);
    // Đã nối đủ lâu để không bị coi là rớt nhanh.
    await tester.pump(const Duration(seconds: 5));
    hub.serverClosed();
    await _settle(tester);
    expect(hub.startCount, 2);
    expect(hub.tokensUsed, ['token-1', 'token-2']);
    expect(reconnects, [HubName.notifications]);
    unawaited(sub.cancel());
    release();
    await _settle(tester, const Duration(seconds: 2));
  });

  testWidgets('thư viện tự nối lại thành công ⇒ phát reconnects', (
    tester,
  ) async {
    final reconnects = <HubName>[];
    final sub = manager.reconnects.listen(reconnects.add);
    final release = manager.acquire(HubName.chat);
    await _settle(tester);
    final hub = hubs.of(HubName.chat);
    await tester.pump(const Duration(seconds: 5));
    hub.dropToReconnecting();
    expect(manager.statusOf(HubName.chat), HubStatus.reconnecting);
    hub.reconnectSucceeded();
    await tester.pump();
    expect(manager.statusOf(HubName.chat), HubStatus.connected);
    expect(reconnects, [HubName.chat]);
    unawaited(sub.cancel());
    release();
    await _settle(tester, const Duration(seconds: 2));
  });

  testWidgets('server huỷ ngay sau bắt tay hai lần ⇒ limited, dừng thử', (
    tester,
  ) async {
    final release = manager.acquire(HubName.chat);
    await _settle(tester);
    final hub = hubs.of(HubName.chat)..serverClosed(); // rớt nhanh lần 1
    await _settle(tester);
    expect(hub.startCount, 2);
    hub.serverClosed(); // rớt nhanh lần 2
    await _settle(tester, const Duration(seconds: 60));
    expect(manager.statusOf(HubName.chat), HubStatus.limited);
    expect(hub.startCount, 2);
    release();
    await _settle(tester, const Duration(seconds: 2));
  });

  testWidgets('pauseAll ngắt hub, resumeAll nối lại và báo reconnects', (
    tester,
  ) async {
    final reconnects = <HubName>[];
    final sub = manager.reconnects.listen(reconnects.add);
    final release = manager.acquire(HubName.notifications);
    await _settle(tester);
    final hub = hubs.of(HubName.notifications);

    manager.pauseAll();
    await _settle(tester);
    expect(hub.stopCount, 1);
    expect(hub.state, HubLinkState.disconnected);
    expect(manager.statusOf(HubName.notifications), HubStatus.idle);

    manager.resumeAll();
    await _settle(tester);
    expect(hub.startCount, 2);
    expect(manager.isConnected(HubName.notifications), isTrue);
    expect(reconnects, [HubName.notifications]);
    unawaited(sub.cancel());
    release();
    await _settle(tester, const Duration(seconds: 2));
  });

  testWidgets('invoke khi chưa kết nối ⇒ HubNotConnectedException', (
    tester,
  ) async {
    expect(
      () => manager.invoke(HubName.chat, 'Typing', ['c', true]),
      throwsA(isA<HubNotConnectedException>()),
    );
    final release = manager.acquire(HubName.chat);
    await _settle(tester);
    hubs.of(HubName.chat).onInvoke = (method, args) => 'ok:$method';
    expect(
      await manager.invoke(HubName.chat, 'Typing', ['c', true]),
      'ok:Typing',
    );
    release();
    await _settle(tester, const Duration(seconds: 2));
  });

  testWidgets('stopAll ngắt mọi hub; phiên sau dựng kết nối mới', (
    tester,
  ) async {
    manager
      ..acquire(HubName.chat)
      ..acquire(HubName.notifications);
    await _settle(tester);
    manager.stopAll();
    await _settle(tester);
    expect(hubs.of(HubName.chat).stopCount, 1);
    expect(hubs.of(HubName.notifications).stopCount, 1);
    expect(hubs.created, 2);
    manager.acquire(HubName.chat);
    await _settle(tester);
    expect(hubs.created, 3);
    manager.stopAll();
  });

  testWidgets('on() giữ handler và off() gỡ được', (tester) async {
    final got = <List<Object?>?>[];
    final off = manager.on(HubName.chat, 'MessageReceived', got.add);
    final release = manager.acquire(HubName.chat);
    await _settle(tester);
    final hub = hubs.of(HubName.chat)..emit('MessageReceived', ['a']);
    off();
    hub.emit('MessageReceived', ['b']);
    expect(got, [
      ['a'],
    ]);
    release();
    await _settle(tester, const Duration(seconds: 2));
  });
}
