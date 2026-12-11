import 'package:flutter/services.dart';

/// Kênh native `vn.edu.tutorplatform/alarm` (MainActivity.kt): rung và reo
/// theo luồng BÁO THỨC — vẫn kêu/rung khi máy để im lặng. Mọi lời gọi nuốt
/// lỗi (iOS, test, máy thiếu bộ rung) và trả `false`.
class NativeAlarm {
  const new([
    this._channel = const MethodChannel('vn.edu.tutorplatform/alarm'),
  ]);

  final MethodChannel _channel;

  /// Mẫu rung dài mặc định: nghỉ 0, rung 0,8 s, nghỉ 0,4 s, rung 0,8 s, nghỉ
  /// 0,4 s, rung 1,2 s.
  static const List<int> longPattern = [0, 800, 400, 800, 400, 1200];

  Future<bool> _call(String method, [Map<String, Object?>? args]) async {
    try {
      return await _channel.invokeMethod<bool>(method, args) ?? false;
    } on MissingPluginException {
      return false;
    } on PlatformException {
      return false;
    }
  }

  Future<bool> vibrate([List<int> pattern = longPattern]) =>
      _call('vibrate', {'pattern': pattern});

  Future<bool> playAlarm({int seconds = 6}) =>
      _call('playAlarm', {'seconds': seconds});

  Future<void> stopAlarm() => _call('stopAlarm');

  /// Cho màn phòng học hiện trên màn khoá (chỉ khi đồng hồ giải lao chạy).
  Future<void> showOverLockScreen({required bool enabled}) =>
      _call('showOverLockScreen', {'enabled': enabled});

  /// Android 14+ có thể thu hồi quyền toàn màn hình; máy cũ luôn `true`.
  /// Không có kênh (iOS, test) ⇒ `true` (không báo thiếu quyền giả).
  Future<bool> canUseFullScreenIntent() async {
    try {
      return await _channel.invokeMethod<bool>('canUseFullScreenIntent') ??
          true;
    } on MissingPluginException {
      return true;
    } on PlatformException {
      return true;
    }
  }
}
