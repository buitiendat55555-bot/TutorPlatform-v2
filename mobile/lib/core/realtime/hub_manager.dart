import 'dart:async';

import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';

/// Khoảng chờ nối lại khi bắt tay lần đầu thất bại hoặc server đóng vì token
/// hết hạn (khớp web `RETRY_DELAYS_MS`).
const List<Duration> hubRestartDelays = [
  Duration.zero,
  Duration(seconds: 2),
  Duration(seconds: 5),
  Duration(seconds: 10),
  Duration(seconds: 30),
];

class _Entry {
  new(this.conn);

  final HubConnectionFacade conn;
  HubStatus status = HubStatus.idle;
  int refs = 0;
  DateTime? connectedAt;
  int quickDrops = 0;
  int restartAttempt = 0;
  bool stopping = false;
  bool paused = false;
  Timer? releaseTimer;
  Timer? restartTimer;
}

/// Quản lý kết nối SignalR dùng chung (M8, `docs/realtime-contract.md`).
///
/// - Kết nối **lười** theo hub, tối đa 1 kết nối/hub/ứng dụng; đếm tham chiếu
///   ([acquire]) để ngắt khi không còn màn hình nào dùng (trễ [releaseDelay]
///   để chuyển màn không ngắt-nối lại thừa).
/// - `accessToken` được hỏi trước mỗi lần bắt tay ⇒ nối lại dùng token mới.
/// - Server đóng vì token hết hạn (thư viện hết lượt tự nối lại) ⇒ tự `start()`
///   lại theo [hubRestartDelays].
/// - Server huỷ kết nối ngay sau bắt tay hai lần liên tiếp ⇒ coi là vượt trần
///   kết nối/người/hub, dừng thử (`limited`).
/// - Sau mỗi lần nối lại thành công ⇒ phát [reconnects] để màn hình tải lại dữ
///   liệu (lấp khoảng hở).
/// - [pauseAll]/[resumeAll] cho vòng đời app (nền Android giết socket).
class HubManager {
  new({
    required this._factory,
    required this._accessToken,
    this.releaseDelay = const Duration(seconds: 1),
    this.quickDropWindow = const Duration(seconds: 2),
    DateTime Function()? clock,
  }) : _clock = clock ?? DateTime.now;

  final HubFactory _factory;
  final Future<String?> Function() _accessToken;
  final Duration releaseDelay;
  final Duration quickDropWindow;
  final DateTime Function() _clock;

  final Map<HubName, _Entry> _entries = {};
  final _status = StreamController<(HubName, HubStatus)>.broadcast();
  final _reconnects = StreamController<HubName>.broadcast();

  /// Mọi thay đổi trạng thái.
  Stream<(HubName, HubStatus)> get statusChanges => _status.stream;

  /// Hub vừa được lập lại sau khi rớt/ngắt (kể cả `resumeAll`).
  Stream<HubName> get reconnects => _reconnects.stream;

  HubStatus statusOf(HubName name) => _entries[name]?.status ?? HubStatus.idle;

  bool isConnected(HubName name) =>
      _entries[name]?.conn.state == HubLinkState.connected;

  void _setStatus(HubName name, _Entry e, HubStatus status) {
    if (e.status == status) return;
    e.status = status;
    if (!_status.isClosed) _status.add((name, status));
  }

  _Entry _entry(HubName name) => _entries[name] ??= _create(name);

  _Entry _create(HubName name) {
    final conn = _factory(name, () async => (await _accessToken()) ?? '');
    final e = _Entry(conn);
    conn
      ..onReconnecting(() {
        if (_noteDrop(name, e)) return;
        _setStatus(name, e, HubStatus.reconnecting);
      })
      ..onReconnected(() => _markConnected(name, e, reconnected: true))
      ..onClose(() {
        if (e.status == HubStatus.limited) return;
        if (e.stopping || e.refs == 0 || e.paused) {
          _setStatus(name, e, HubStatus.idle);
          return;
        }
        if (_noteDrop(name, e)) return;
        _scheduleRestart(name, e, reconnect: true);
      });
    return e;
  }

  bool _noteDrop(HubName name, _Entry e) {
    final at = e.connectedAt;
    final quick = at != null && _clock().difference(at) < quickDropWindow;
    e
      ..connectedAt = null
      ..quickDrops = quick ? e.quickDrops + 1 : 0;
    if (e.quickDrops >= 2) {
      _setStatus(name, e, HubStatus.limited);
      e.stopping = true;
      unawaited(_safeStop(e));
      return true;
    }
    return false;
  }

  void _markConnected(HubName name, _Entry e, {required bool reconnected}) {
    e
      ..connectedAt = _clock()
      ..restartAttempt = 0;
    _setStatus(name, e, HubStatus.connected);
    if (reconnected && !_reconnects.isClosed) _reconnects.add(name);
  }

  void _scheduleRestart(HubName name, _Entry e, {required bool reconnect}) {
    if (e.refs == 0 || e.stopping || e.paused) return;
    if (e.restartAttempt >= hubRestartDelays.length) {
      _setStatus(name, e, HubStatus.disconnected);
      return;
    }
    final delay = hubRestartDelays[e.restartAttempt];
    e.restartAttempt += 1;
    _setStatus(
      name,
      e,
      reconnect
          ? HubStatus.reconnecting
          : (e.status == HubStatus.idle ? HubStatus.connecting : e.status),
    );
    e.restartTimer?.cancel();
    e.restartTimer = Timer(delay, () {
      e.restartTimer = null;
      unawaited(_start(name, e, reconnect: reconnect));
    });
  }

  Future<void> _start(HubName name, _Entry e, {required bool reconnect}) async {
    if (e.refs == 0 || e.stopping || e.paused) return;
    if (e.conn.state != HubLinkState.disconnected) return;
    if (!reconnect) _setStatus(name, e, HubStatus.connecting);
    try {
      await e.conn.start();
      if (e.stopping || e.refs == 0 || e.paused) {
        // Bị nhả/tạm dừng trong lúc bắt tay: đóng kết nối vừa mở, không để rò.
        await _safeStop(e);
        return;
      }
      _markConnected(name, e, reconnected: reconnect);
    } on Object {
      // Thư viện không tự thử lại bắt tay lần đầu ⇒ tự lên lịch.
      _scheduleRestart(name, e, reconnect: true);
    }
  }

  Future<void> _safeStop(_Entry e) async {
    try {
      await e.conn.stop();
    } on Object {
      // Đã đóng.
    }
  }

  /// Dùng hub (mở kết nối nếu chưa có). Trả hàm nhả; hết người dùng ⇒ ngắt sau
  /// [releaseDelay].
  void Function() acquire(HubName name) {
    final e = _entry(name)
      ..refs += 1
      ..releaseTimer?.cancel()
      ..releaseTimer = null;
    if (e.refs == 1 && e.status != HubStatus.limited) {
      e
        ..stopping = false
        ..quickDrops = 0
        ..restartAttempt = 0;
      if (!e.paused && e.conn.state == HubLinkState.disconnected) {
        unawaited(_start(name, e, reconnect: false));
      }
    }
    var released = false;
    return () {
      if (released) return;
      released = true;
      // Entry đã bị stopAll() bỏ (đăng xuất): không còn gì để nhả.
      if (_entries[name] != e) return;
      e.refs = e.refs > 0 ? e.refs - 1 : 0;
      if (e.refs > 0) return;
      e.releaseTimer = Timer(releaseDelay, () {
        e.releaseTimer = null;
        if (e.refs > 0) return;
        e.stopping = true;
        e.restartTimer?.cancel();
        e.restartTimer = null;
        unawaited(_safeStop(e));
        _setStatus(name, e, HubStatus.idle);
      });
    };
  }

  /// Nghe sự kiện server đẩy. Handler giữ qua các lần nối lại.
  void Function() on(HubName name, String event, HubEventHandler handler) {
    final conn = _entry(name).conn..on(event, handler);
    return () => conn.off(event, handler);
  }

  /// Gọi phương thức hub; chưa kết nối ⇒ [HubNotConnectedException].
  Future<Object?> invoke(
    HubName name,
    String method, [
    List<Object> args = const [],
  ]) {
    final e = _entries[name];
    if (e == null || e.conn.state != HubLinkState.connected) {
      throw HubNotConnectedException(name);
    }
    return e.conn.invoke(method, args);
  }

  /// Thử lại thủ công (sau `disconnected`/`limited`).
  void retry(HubName name) {
    final e = _entries[name];
    if (e == null || e.refs == 0 || e.paused) return;
    e
      ..stopping = false
      ..quickDrops = 0
      ..restartAttempt = 0;
    _setStatus(name, e, HubStatus.connecting);
    unawaited(_start(name, e, reconnect: false));
  }

  /// App xuống nền: ngắt mọi hub nhưng giữ số tham chiếu.
  void pauseAll() {
    for (final entry in _entries.entries) {
      final e = entry.value;
      if (e.paused) continue;
      e
        ..paused = true
        ..restartTimer?.cancel()
        ..restartTimer = null;
      unawaited(_safeStop(e));
      _setStatus(entry.key, e, HubStatus.idle);
    }
  }

  /// App trở lại: nối lại các hub đang có người dùng và báo `reconnects` để
  /// tải lại dữ liệu.
  void resumeAll() {
    for (final entry in _entries.entries) {
      final e = entry.value;
      if (!e.paused) continue;
      e
        ..paused = false
        ..stopping = false
        ..quickDrops = 0
        ..restartAttempt = 0;
      if (e.refs > 0 && e.conn.state == HubLinkState.disconnected) {
        unawaited(_start(entry.key, e, reconnect: true));
      }
    }
  }

  /// Đăng xuất: ngắt mọi hub và bỏ kết nối (phiên sau tạo kết nối mới).
  void stopAll() {
    for (final entry in _entries.entries) {
      final e = entry.value..stopping = true;
      e.releaseTimer?.cancel();
      e.restartTimer?.cancel();
      unawaited(_safeStop(e));
      _setStatus(entry.key, e, HubStatus.idle);
    }
    _entries.clear();
  }

  Future<void> dispose() async {
    stopAll();
    await _status.close();
    await _reconnects.close();
  }
}
