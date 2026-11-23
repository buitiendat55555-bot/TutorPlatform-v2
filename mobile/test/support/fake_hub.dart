import 'dart:async';

import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';

/// Kết nối hub giả: ghi lại lời gọi, cho test bắn sự kiện server đẩy và mô
/// phỏng rớt/nối lại.
class FakeHub implements HubConnectionFacade {
  new(this.name, this.accessToken);

  final HubName name;

  /// Hàm lấy token mà `HubManager` truyền vào (gọi mỗi lần bắt tay).
  final Future<String> Function() accessToken;

  @override
  HubLinkState state = HubLinkState.disconnected;

  int startCount = 0;
  int stopCount = 0;
  final List<String> tokensUsed = [];

  /// Lỗi ném ở `start()` kế tiếp (một lần).
  Object? failNextStart;

  /// Trả lời `invoke`; mặc định trả `null`.
  FutureOr<Object?> Function(String method, List<Object> args)? onInvoke;
  final List<({String method, List<Object> args})> invocations = [];

  final Map<String, List<HubEventHandler>> _handlers = {};
  final List<void Function()> _reconnecting = [];
  final List<void Function()> _reconnected = [];
  final List<void Function()> _closed = [];

  @override
  Future<void> start() async {
    startCount++;
    tokensUsed.add(await accessToken());
    final error = failNextStart;
    if (error != null) {
      failNextStart = null;
      // Test chủ động ném đối tượng bất kỳ (Exception hoặc chuỗi mô phỏng).
      // ignore: only_throw_errors
      throw error;
    }
    state = HubLinkState.connected;
  }

  @override
  Future<void> stop() async {
    stopCount++;
    state = HubLinkState.disconnected;
    for (final cb in List.of(_closed)) {
      cb();
    }
  }

  @override
  void on(String event, HubEventHandler handler) =>
      (_handlers[event] ??= []).add(handler);

  @override
  void off(String event, HubEventHandler handler) =>
      _handlers[event]?.remove(handler);

  @override
  Future<Object?> invoke(String method, [List<Object> args = const []]) {
    invocations.add((method: method, args: args));
    return Future<Object?>.sync(() => onInvoke?.call(method, args));
  }

  @override
  void onReconnecting(void Function() callback) => _reconnecting.add(callback);

  @override
  void onReconnected(void Function() callback) => _reconnected.add(callback);

  @override
  void onClose(void Function() callback) => _closed.add(callback);

  int handlerCount(String event) => _handlers[event]?.length ?? 0;

  /// Server đẩy một sự kiện.
  void emit(String event, [List<Object?> args = const []]) {
    for (final h in List.of(_handlers[event] ?? const <HubEventHandler>[])) {
      h(args);
    }
  }

  /// Mất mạng: thư viện chuyển sang "đang nối lại".
  void dropToReconnecting() {
    state = HubLinkState.reconnecting;
    for (final cb in List.of(_reconnecting)) {
      cb();
    }
  }

  /// Thư viện nối lại thành công.
  void reconnectSucceeded() {
    state = HubLinkState.connected;
    for (final cb in List.of(_reconnected)) {
      cb();
    }
  }

  /// Server đóng kết nối (vd. token hết hạn) và thư viện bỏ cuộc.
  void serverClosed() {
    state = HubLinkState.disconnected;
    for (final cb in List.of(_closed)) {
      cb();
    }
  }
}

/// Nhà máy kết nối giả: một [FakeHub] cho mỗi tên hub.
class FakeHubFactory {
  final Map<HubName, FakeHub> hubs = {};
  int created = 0;

  /// Gọi ngay khi tạo hub (trước `start()`) để test cài `onInvoke` kịp lúc.
  void Function(FakeHub hub)? onCreate;

  HubConnectionFacade call(HubName name, Future<String> Function() token) {
    created++;
    final hub = hubs[name] = FakeHub(name, token);
    onCreate?.call(hub);
    return hub;
  }

  FakeHub of(HubName name) => hubs[name]!;
}
