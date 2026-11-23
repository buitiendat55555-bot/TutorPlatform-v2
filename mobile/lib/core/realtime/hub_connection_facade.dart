/// Tên hub (đường dẫn `/hubs/<tên>` ở backend, xem `docs/realtime-contract.md`).
enum HubName {
  chat,
  notifications,
  classroom,
  quizBattle;

  String get path => switch (this) {
    HubName.chat => '/hubs/chat',
    HubName.notifications => '/hubs/notifications',
    HubName.classroom => '/hubs/classroom',
    HubName.quizBattle => '/hubs/quiz-battle',
  };
}

/// Trạng thái mức thấp của một kết nối.
enum HubLinkState { disconnected, connecting, connected, reconnecting }

/// Trạng thái hiển thị cho người dùng:
/// - `idle`: chưa ai dùng hub (hoặc đang tạm ngắt khi app ở nền);
/// - `connecting`: bắt tay lần đầu; `connected`;
/// - `reconnecting`: rớt kết nối, đang thử lại; `disconnected`: hết lượt thử;
/// - `limited`: server huỷ ngay sau bắt tay (vượt trần 5 kết nối/người/hub).
enum HubStatus {
  idle,
  connecting,
  connected,
  reconnecting,
  disconnected,
  limited,
}

/// Trình xử lý sự kiện server đẩy (tham số giữ nguyên dạng JSON đã giải mã).
typedef HubEventHandler = void Function(List<Object?>? args);

/// Phần của `HubConnection` mà ứng dụng dùng, để test thay bằng `FakeHub`.
abstract class HubConnectionFacade {
  HubLinkState get state;

  /// Bắt tay; ném lỗi nếu thất bại (thư viện không tự thử lại lần đầu).
  Future<void> start();
  Future<void> stop();

  void on(String event, HubEventHandler handler);
  void off(String event, HubEventHandler handler);

  /// Gọi phương thức hub. Lỗi `HubException` chứa mã lỗi trong thông điệp.
  Future<Object?> invoke(String method, [List<Object> args = const []]);

  void onReconnecting(void Function() callback);
  void onReconnected(void Function() callback);
  void onClose(void Function() callback);
}

/// Dựng một kết nối; `accessToken` được gọi trước MỖI lần bắt tay (kể cả nối
/// lại) để luôn dùng token còn hạn.
typedef HubFactory = HubConnectionFacade Function(
  HubName name,
  Future<String> Function() accessToken,
);

/// Gọi hub khi chưa kết nối (màn hình chọn REST thay thế).
class HubNotConnectedException implements Exception {
  const new(this.hub);

  final HubName hub;

  @override
  String toString() => 'HubNotConnectedException(${hub.name})';
}
