import 'dart:async';

/// Khớp `Chat:TypingIntervalSeconds` của server: tối đa 1 sự kiện "đang gõ"
/// mỗi 2 giây.
const Duration typingInterval = Duration(seconds: 2);

/// Ngừng gõ quá lâu ⇒ gửi "ngừng gõ".
const Duration typingIdle = Duration(seconds: 3);

/// Throttle sự kiện gõ phím (hợp đồng §1 `Typing`): "đang gõ" tối đa 1
/// lần/2 giây; ngừng gõ 3 giây hoặc gửi tin/rời ô nhập ⇒ "ngừng gõ" ngay
/// (server luôn cho qua "ngừng gõ" sau "đang gõ").
class TypingNotifier {
  new(this._send, {DateTime Function()? clock})
    : _clock = clock ?? DateTime.now;

  final void Function({required bool isTyping}) _send;
  final DateTime Function() _clock;

  DateTime? _lastSentAt;
  bool _typing = false;
  Timer? _idleTimer;

  /// Gọi mỗi lần nội dung ô nhập đổi.
  void input() {
    final now = _clock();
    final last = _lastSentAt;
    if (!_typing || last == null || now.difference(last) >= typingInterval) {
      _typing = true;
      _lastSentAt = now;
      _send(isTyping: true);
    }
    _idleTimer?.cancel();
    _idleTimer = Timer(typingIdle, stop);
  }

  void stop() {
    _idleTimer?.cancel();
    _idleTimer = null;
    if (!_typing) return;
    _typing = false;
    _lastSentAt = null;
    _send(isTyping: false);
  }

  void dispose() {
    _idleTimer?.cancel();
    _idleTimer = null;
  }
}
