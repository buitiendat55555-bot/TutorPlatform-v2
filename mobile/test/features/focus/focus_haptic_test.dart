import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/device/native_alarm.dart';
import 'package:tutorplatform/features/focus/data/focus_api.dart';
import 'package:tutorplatform/features/focus/domain/focus.dart';

/// Đợt 10: hết phiên tập trung / cây héo rung theo luồng báo thức (vẫn rung
/// khi máy để im lặng); bắt đầu phiên chỉ rung nhẹ.
void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  const channel = MethodChannel('test/focus-alarm');
  final calls = <MethodCall>[];

  setUp(
    () => TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(channel, (call) async {
          calls.add(call);
          return true;
        }),
  );

  tearDown(() {
    calls.clear();
    TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(channel, null);
  });

  test('xong phiên và cây héo ⇒ rung qua kênh báo thức', () async {
    await focusHaptic(FocusHaptic.done, native: const NativeAlarm(channel));
    await focusHaptic(FocusHaptic.wilt, native: const NativeAlarm(channel));
    expect(calls.map((c) => c.method), ['vibrate', 'vibrate']);
    expect((calls.first.arguments as Map)['pattern'], [
      0,
      400,
      200,
      400,
      200,
      800,
    ]);
  });

  test('bắt đầu phiên không dùng rung báo thức', () async {
    await focusHaptic(FocusHaptic.start, native: const NativeAlarm(channel));
    expect(calls, isEmpty);
  });

  test('không có kênh native ⇒ không ném (dùng HapticFeedback)', () async {
    await focusHaptic(
      FocusHaptic.done,
      native: const NativeAlarm(MethodChannel('test/none')),
    );
  });
}
