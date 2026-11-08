import 'package:signalr_netcore/signalr_client.dart';
import 'package:tutorplatform/core/config/env.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';

/// Thời gian chờ negotiate. Mặc định của thư viện (2 s) dễ hụt trên mạng di
/// động.
const Duration hubRequestTimeout = Duration(seconds: 15);

/// Các khoảng chờ nối lại tự động (ms), khớp web.
const List<int> hubRetryDelaysMs = [0, 2000, 5000, 10000, 30000];

/// Bản [HubConnectionFacade] dùng `signalr_netcore` (JSON, WebSocket ưu tiên).
class SignalRHubConnection implements HubConnectionFacade {
  new(HubName name, Future<String> Function() accessToken)
    : _hub = HubConnectionBuilder()
          .withUrl(
            '$apiBaseUrl${name.path}',
            options: HttpConnectionOptions(
              accessTokenFactory: accessToken,
              requestTimeout: hubRequestTimeout.inMilliseconds,
            ),
          )
          // Thư viện tự thêm `null` (bỏ cuộc) vào cuối danh sách.
          .withAutomaticReconnect(retryDelays: hubRetryDelaysMs)
          .build();

  final HubConnection _hub;

  @override
  HubLinkState get state => switch (_hub.state) {
    HubConnectionState.Connected => HubLinkState.connected,
    HubConnectionState.Connecting => HubLinkState.connecting,
    HubConnectionState.Reconnecting => HubLinkState.reconnecting,
    _ => HubLinkState.disconnected,
  };

  @override
  Future<void> start() => _hub.start()!;

  @override
  Future<void> stop() => _hub.stop();

  @override
  void on(String event, HubEventHandler handler) => _hub.on(event, handler);

  @override
  void off(String event, HubEventHandler handler) =>
      _hub.off(event, method: handler);

  @override
  Future<Object?> invoke(String method, [List<Object> args = const []]) =>
      _hub.invoke(method, args: args);

  @override
  void onReconnecting(void Function() callback) =>
      _hub.onreconnecting(({error}) => callback());

  @override
  void onReconnected(void Function() callback) =>
      _hub.onreconnected(({connectionId}) => callback());

  @override
  void onClose(void Function() callback) =>
      _hub.onclose(({error}) => callback());
}

HubConnectionFacade createSignalRHub(
  HubName name,
  Future<String> Function() accessToken,
) => SignalRHubConnection(name, accessToken);
