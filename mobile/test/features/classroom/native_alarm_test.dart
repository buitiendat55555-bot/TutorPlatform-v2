import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/device/native_alarm.dart';
import 'package:tutorplatform/features/classroom/data/break_alerts_plugin.dart';

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  const channel = MethodChannel('test/alarm');
  final calls = <MethodCall>[];

  void handle(Object? Function(MethodCall) reply) =>
      TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
          .setMockMethodCallHandler(channel, (call) async {
            calls.add(call);
            return reply(call);
          });

  tearDown(() {
    calls.clear();
    TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(channel, null);
  });

  test('đổi pha: rung mẫu dài + chuông báo thức qua kênh native', () async {
    handle((_) => true);
    await breakHapticPulse(native: const NativeAlarm(channel));
    expect(calls.map((c) => c.method), ['vibrate', 'playAlarm']);
    expect(calls.first.arguments, {'pattern': NativeAlarm.longPattern});
    expect((calls.last.arguments as Map)['seconds'], 6);
  });

  test('không có kênh native (iOS/test) ⇒ không ném, quyền toàn màn hình coi như có', () async {
    const missing = NativeAlarm(MethodChannel('test/none'));
    expect(await missing.vibrate(), isFalse);
    expect(await missing.canUseFullScreenIntent(), isTrue);
    await breakHapticPulse(native: missing);
  });

  test('Android 14 thu hồi quyền toàn màn hình ⇒ false', () async {
    handle((c) => c.method == 'canUseFullScreenIntent' ? false : null);
    expect(await const NativeAlarm(channel).canUseFullScreenIntent(), isFalse);
  });

  test('lỗi nền tảng (máy thiếu bộ rung, quyền bị chặn) ⇒ nuốt lỗi', () async {
    handle((c) => throw PlatformException(code: 'no_vibrator'));
    const alarm = NativeAlarm(channel);
    expect(await alarm.vibrate(), isFalse);
    expect(await alarm.playAlarm(), isFalse);
    await alarm.stopAlarm();
    await alarm.showOverLockScreen(enabled: true);
    expect(await alarm.canUseFullScreenIntent(), isTrue);
    expect(calls.map((c) => c.method), [
      'vibrate',
      'playAlarm',
      'stopAlarm',
      'showOverLockScreen',
      'canUseFullScreenIntent',
    ]);
    expect(calls[3].arguments, {'enabled': true});
  });

  test('kênh trả null ⇒ coi như không rung được', () async {
    handle((_) => null);
    expect(await const NativeAlarm(channel).vibrate(), isFalse);
  });
}
