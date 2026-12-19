import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/haptics.dart';

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  test(
    'important = rung vừa, light = rung nhẹ (kênh HapticFeedback)',
    () async {
      final calls = <Object?>[];
      TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
          .setMockMethodCallHandler(SystemChannels.platform, (call) async {
            if (call.method == 'HapticFeedback.vibrate') {
              calls.add(call.arguments);
            }
            return null;
          });
      addTearDown(
        () => TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
            .setMockMethodCallHandler(SystemChannels.platform, null),
      );

      final before = AppHaptics.debugCount;
      AppHaptics.important();
      AppHaptics.light();
      await Future<void>.delayed(Duration.zero);

      expect(AppHaptics.debugCount - before, 2);
      expect(calls, [
        'HapticFeedbackType.mediumImpact',
        'HapticFeedbackType.lightImpact',
      ]);
    },
  );
}
